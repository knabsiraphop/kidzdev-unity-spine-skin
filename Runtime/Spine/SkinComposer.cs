using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using global::Spine;
using global::Spine.Unity;
using global::Spine.Unity.AttachmentTools;
using UnityEngine;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Runtime skin mix-and-match over a single <see cref="SkeletonAnimation"/>/<see cref="SkeletonGraphic"/>.
    /// Stage parts with <see cref="SetPart"/>/<see cref="ClearPart"/>, then <see cref="ApplyAsync"/> to build
    /// the combined skin and push it to the skeleton. No facade/interface seam on purpose - there is exactly
    /// one possible implementation (it requires spine-unity to exist at all), and an interface here would
    /// only leak Spine types into a substitutability story nothing actually substitutes.
    /// </summary>
    public sealed class SkinComposer : IDisposable
    {
        // Old game code combined an entire avatar's worth of attachments in a single unyielded loop, which
        // is exactly the kind of frame-spike this throttle exists to avoid on a big loadout.
        private const int PartsPerFrame = 8;
        private const string DefaultBaseSkinName = "default";

        private static int liveComposerCount;
        private static int lastRepackFrame = int.MinValue;

        private readonly ISkeletonTarget target;
        private readonly Dictionary<string, string> stagedParts = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> excludedSlotNames = new HashSet<string>(StringComparer.Ordinal);
        private string baseSkinName = DefaultBaseSkinName;
        private bool disposed;

        public RepackedSkinHandle ActiveRepack { get; private set; }

        private SkinComposer(ISkeletonTarget target)
        {
            this.target = target;
            Interlocked.Increment(ref liveComposerCount);
        }

        public static SkinComposer For(SkeletonAnimation skeletonAnimation) =>
            new SkinComposer(new SkeletonAnimationTarget(skeletonAnimation));

        public static SkinComposer For(SkeletonGraphic skeletonGraphic) =>
            new SkinComposer(new SkeletonGraphicTarget(skeletonGraphic));

        /// <summary>The skin AddSkin'd first as the base every staged part layers on top of. Default "default".</summary>
        public void SetBaseSkin(string skinName) => baseSkinName = skinName;

        public void SetPart(string category, string skinName)
        {
            if (string.IsNullOrEmpty(category))
                throw new ArgumentException("category must not be null or empty", nameof(category));

            if (string.IsNullOrEmpty(skinName))
            {
                ClearPart(category);
                return;
            }

            stagedParts[category] = skinName;
        }

        public void ClearPart(string category) => stagedParts.Remove(category);

        /// <summary>
        /// Slots to drop from every staged part on the next <see cref="ApplyAsync"/> - e.g. face slots for a
        /// no-face "emotion" variant of the same skeleton. Replaces any previously excluded set.
        /// </summary>
        public void ExcludeSlots(params string[] slotNames)
        {
            excludedSlotNames.Clear();
            if (slotNames == null)
                return;

            foreach (string slotName in slotNames)
                excludedSlotNames.Add(slotName);
        }

        public SkinLoadout ToLoadout()
        {
            var loadout = new SkinLoadout();
            foreach (KeyValuePair<string, string> kv in stagedParts)
                loadout.Set(kv.Key, kv.Value);
            return loadout;
        }

        /// <summary>Replaces every staged part with the loadout's entries. Does not Apply.</summary>
        public void ApplyLoadout(SkinLoadout loadout)
        {
            if (loadout == null)
                throw new ArgumentNullException(nameof(loadout));

            stagedParts.Clear();
            foreach ((string category, string skinName) in loadout.Entries)
                stagedParts[category] = skinName;
        }

        /// <summary>
        /// Builds the combined skin from the staged parts and pushes it to the target. Yields a frame every
        /// <see cref="PartsPerFrame"/> parts combined, so a large loadout never costs one unyielded frame.
        /// With <paramref name="repack"/>, additionally repacks into a single atlas texture and disposes the
        /// previously active repack only after the new one is live - a failed repack leaves the skeleton and
        /// the previous repack completely untouched.
        /// </summary>
        public async UniTask<SkinApplyResult> ApplyAsync(bool repack = false, RepackOptions? repackOptions = null, CancellationToken ct = default)
        {
            if (!target.IsValid)
                return SkinApplyResult.TargetInvalid();

            Skeleton skeleton = target.Skeleton;
            SkeletonData skeletonData = skeleton.Data;

            var combined = new Skin("SkinComposer-Combined");
            Skin baseSkin = !string.IsNullOrEmpty(baseSkinName) ? skeletonData.FindSkin(baseSkinName) : null;
            if (baseSkin != null)
                combined.AddSkin(baseSkin);

            int processed = 0;
            foreach (KeyValuePair<string, string> part in stagedParts)
            {
                ct.ThrowIfCancellationRequested();

                string fullSkinName = SkinNameConvention.Compose(part.Key, part.Value);
                Skin partSkin = skeletonData.FindSkin(fullSkinName);
                if (partSkin == null)
                    return SkinApplyResult.SkinNotFound(part.Key, part.Value);

                if (excludedSlotNames.Count == 0)
                    combined.AddSkin(partSkin);
                else
                    AddSkinExcludingSlots(combined, partSkin, skeleton);

                processed++;
                if (processed % PartsPerFrame == 0)
                    await UniTask.NextFrame(ct);
            }

            if (repack)
            {
                // Global across every SkinComposer, not just this one - the pacing gate exists so several
                // skeletons repacking around the same moment (e.g. a lobby of avatars) don't stack multiple
                // unchunkable synchronous bakes into a single frame.
                int pacingFrames = SpineSkinSettings.Instance.minFramesBetweenRepacks;
                while (pacingFrames > 0 && (long)Time.frameCount - lastRepackFrame < pacingFrames)
                    await UniTask.NextFrame(ct);
                lastRepackFrame = Time.frameCount;

                RepackOptions options = repackOptions ?? SpineSkinSettings.Instance.ToRepackOptions();

                RepackedSkinHandle handle;
                try
                {
                    handle = BuildRepack(combined, target.GetSourceMaterial(), options);
                }
                catch (Exception)
                {
                    // Skeleton and any previously active repack are untouched - nothing has been committed yet.
                    return SkinApplyResult.RepackFailed();
                }

                skeleton.SetSkin(handle.RepackedSkeletonSkin);
                target.Refresh();
                target.ApplyRepackedTexture(handle.Texture);

                RepackedSkinHandle previous = ActiveRepack;
                ActiveRepack = handle;
                previous?.Dispose();
            }
            else
            {
                skeleton.SetSkin(combined);
                target.Refresh();

                // The just-replaced skin no longer references any repacked texture that was active.
                RepackedSkinHandle previous = ActiveRepack;
                ActiveRepack = null;
                previous?.Dispose();
            }

            return SkinApplyResult.Success();
        }

        /// <summary>
        /// Swaps a single already-present attachment variant into a slot (e.g. a weapon in a hand) without
        /// rebuilding the whole combined skin. The named attachment must already exist in the skeleton's
        /// current skin - this does not pull attachments in from other skins. Deliberately does NOT call
        /// <see cref="ISkeletonTarget.Refresh"/>: that resets every slot to its setup-pose attachment
        /// (<c>Skeleton.SetSlotsToSetupPose</c> resolves each slot from <c>SlotData.attachmentName</c>, not
        /// from whatever we just set), which would silently undo this exact swap whenever the slot's
        /// setup-pose default isn't the swapped-to name. <c>Skeleton.SetAttachment</c> alone is sufficient -
        /// it assigns the slot's attachment directly and needs no further "refresh" to render.
        /// </summary>
        public SkinApplyResult SwapAttachment(string slotName, string attachmentName)
        {
            if (!target.IsValid)
                return SkinApplyResult.TargetInvalid();

            Skeleton skeleton = target.Skeleton;
            SlotData slotData = skeleton.Data.FindSlot(slotName);
            if (slotData == null)
                return SkinApplyResult.SkinNotFound(slotName, attachmentName);
            int slotIndex = slotData.Index;

            Attachment attachment = skeleton.GetAttachment(slotIndex, attachmentName);
            if (attachment == null)
                return SkinApplyResult.SkinNotFound(slotName, attachmentName);

            skeleton.SetAttachment(slotName, attachmentName);
            return SkinApplyResult.Success();
        }

        private void AddSkinExcludingSlots(Skin destination, Skin source, Skeleton skeleton)
        {
            var skipSlotIndices = new HashSet<int>();
            foreach (string slotName in excludedSlotNames)
            {
                SlotData slotData = skeleton.Data.FindSlot(slotName);
                if (slotData != null)
                    skipSlotIndices.Add(slotData.Index);
            }

            CopyBonesAndConstraints(destination, source);

            foreach (Skin.SkinEntry entry in source.Attachments)
            {
                if (skipSlotIndices.Contains(entry.SlotIndex))
                    continue;
                destination.SetAttachment(entry.SlotIndex, entry.Name, entry.Attachment);
            }
        }

        private static void CopyBonesAndConstraints(Skin destination, Skin source)
        {
            ExposedList<BoneData> bones = source.Bones;
            for (int i = 0; i < bones.Count; i++)
            {
                BoneData bone = bones.Items[i];
                if (!destination.Bones.Contains(bone))
                    destination.Bones.Add(bone);
            }

            ExposedList<ConstraintData> constraints = source.Constraints;
            for (int i = 0; i < constraints.Count; i++)
            {
                ConstraintData constraint = constraints.Items[i];
                if (!destination.Constraints.Contains(constraint))
                    destination.Constraints.Add(constraint);
            }
        }

        private static RepackedSkinHandle BuildRepack(Skin combined, Material sourceMaterial, RepackOptions options)
        {
            Skin repackedSkin = combined.GetRepackedSkin(
                "SkinComposer-Repacked",
                sourceMaterial,
                out Material repackedMaterial,
                out Texture2D repackedTexture,
                maxAtlasSize: options.MaxAtlasSize,
                padding: options.Padding,
                textureFormat: options.Format,
                mipmaps: options.Mipmaps,
                useOriginalNonrenderables: options.UseOriginalNonrenderables,
                clearCache: options.ClearCacheAfterRepack);

            return new RepackedSkinHandle(repackedSkin, repackedTexture, repackedMaterial);
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;

            ActiveRepack?.Dispose();
            ActiveRepack = null;

            if (Interlocked.Decrement(ref liveComposerCount) <= 0)
                AtlasUtilities.ClearCache();
        }
    }
}
