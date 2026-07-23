using global::Spine;
using global::Spine.Unity;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Absorbs the behavioral split between <see cref="SkeletonAnimation"/> and <see cref="SkeletonGraphic"/> -
    /// how to refresh the pose after a skin swap, and how each component picks up a repacked texture.
    /// Internal: this is not a consumer extension point, just a way to keep <see cref="SkinComposer"/> itself
    /// free of per-component branching.
    /// </summary>
    internal interface ISkeletonTarget
    {
        Skeleton Skeleton { get; }
        bool IsValid { get; }

        /// <summary>Re-poses every slot to setup pose then reapplies the current animation state on top.</summary>
        void Refresh();

        /// <summary>No-op unless the concrete target needs an explicit texture override to pick up a repack.</summary>
        void ApplyRepackedTexture(UnityEngine.Texture2D texture);

        /// <summary>
        /// The material <see cref="Spine.Unity.AttachmentTools.AtlasUtilities.GetRepackedSkin"/> should sample
        /// shader/blend settings from - the skeleton's own primary atlas material, same as spine-unity's own
        /// Mix and Match example (<c>skeletonDataAsset.atlasAssets[0].PrimaryMaterial</c>), not a per-attachment
        /// scan (there is no such per-attachment API in real spine-unity).
        /// </summary>
        UnityEngine.Material GetSourceMaterial();
    }

    internal sealed class SkeletonAnimationTarget : ISkeletonTarget
    {
        private readonly SkeletonAnimation animation;

        public SkeletonAnimationTarget(SkeletonAnimation animation)
        {
            this.animation = animation;
        }

        public Skeleton Skeleton => animation != null ? animation.Skeleton : null;
        public bool IsValid => animation != null && animation.Skeleton != null;

        public void Refresh()
        {
            Skeleton skeleton = Skeleton;
            skeleton.SetSlotsToSetupPose();
            animation.AnimationState.Apply(skeleton);
        }

        // SkeletonAnimation reads material straight off the (remapped) attachments in the active skin -
        // no separate texture override needed.
        public void ApplyRepackedTexture(UnityEngine.Texture2D texture) { }

        public UnityEngine.Material GetSourceMaterial() => animation.skeletonDataAsset.atlasAssets[0].PrimaryMaterial;
    }

    internal sealed class SkeletonGraphicTarget : ISkeletonTarget
    {
        private readonly SkeletonGraphic graphic;

        public SkeletonGraphicTarget(SkeletonGraphic graphic)
        {
            this.graphic = graphic;
        }

        public Skeleton Skeleton => graphic != null ? graphic.Skeleton : null;
        public bool IsValid => graphic != null && graphic.Skeleton != null;

        public void Refresh()
        {
            Skeleton skeleton = Skeleton;
            skeleton.SetSlotsToSetupPose();
            graphic.AnimationState.Apply(skeleton);
            graphic.Update(0f);
        }

        public void ApplyRepackedTexture(UnityEngine.Texture2D texture)
        {
            graphic.OverrideTexture = texture;
        }

        public UnityEngine.Material GetSourceMaterial() => graphic.skeletonDataAsset.atlasAssets[0].PrimaryMaterial;
    }
}
