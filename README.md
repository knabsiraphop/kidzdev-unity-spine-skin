# KidzDev Unity Spine Skin

Runtime skin mix-and-match composer for Spine 2D skeletons (`SkeletonAnimation`/`SkeletonGraphic`):
category-based part swapping, save-friendly loadouts, single-slot attachment swap, and optional atlas
repacking with leak-free disposal. Requires a separately-installed, separately-licensed
[spine-unity runtime](http://esotericsoftware.com/spine-unity-main-components) - Esoteric's license forbids
redistributing it, so this package ships **zero Spine code or assets** and compiles to nothing but a data
layer until spine-unity is present.

```csharp
using var composer = SkinComposer.For(skeletonAnimation);
composer.SetPart("hair", "blonde");
composer.SetPart("outfit", "casual");
SkinApplyResult result = await composer.ApplyAsync(ct: ct);
```

## Install

Add to `Packages/manifest.json` (UniTask comes from the OpenUPM scoped registry):

```json
{
  "scopedRegistries": [
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.cysharp.unitask"] }
  ],
  "dependencies": {
    "com.kidzdev.unity.spine-skin": "https://github.com/knabsiraphop/kidzdev-unity-spine-skin.git#v0.1.0"
  }
}
```

Requires Unity `6000.0`+ and `com.cysharp.unitask`. spine-unity is **never** a dependency - see
[Requires spine-unity](#requires-spine-unity-not-bundled) below.

## Skin naming convention

A Spine skin is part of the catalog only if its name follows `category/name` (e.g. a skin literally named
`hair/blonde`, `outfit/casual`). A bare base skin like `default` isn't split by `SkinNameConvention.TryParse`
and stays out of the catalog - `SkinComposer.SetBaseSkin` still finds it by name directly. Only the first `/`
is a separator, so `hair/long/blonde` is category `hair`, name `long/blonde`.

## Core model

| Type | Role |
| --- | --- |
| `SkinComposer` | The product. `For(SkeletonAnimation)` / `For(SkeletonGraphic)`, `SetPart`/`ClearPart`/`ExcludeSlots`, `ApplyAsync`, `SwapAttachment`. `IDisposable`. |
| `RepackedSkinHandle` | Owns a repack's `Texture2D`/`Material`. Composer-owned - you never touch this directly, `ApplyAsync`/`Dispose` manage it for you. |
| `RepackOptions` | `MaxAtlasSize` (1024), `Padding` (2), `Format` (RGBA32), `Mipmaps` (false), `UseOriginalNonrenderables` (true). |
| `SkinApplyResult` / `SkinApplyOutcome` | Typed result - `SkinNotFound`/`TargetInvalid`/`RepackFailed` are expected failures, never exceptions. |
| `ISkinCatalog` / `ListSkinCatalog` | Spine-free seam + in-memory impl - enumerate available skins per category, works standalone (e.g. built from a server response). |
| `SkeletonDataSkinCatalog` | Spine-gated default `ISkinCatalog` - reflects over an already-loaded `SkeletonData`'s skins. |
| `SkinLoadout` | `JsonUtility`-safe serializable category-to-skin-name map. `ToLoadout()`/`ApplyLoadout()` on `SkinComposer`. Persistence is injected - write/read it through your own save system. |
| `SkinLoadoutValidator` | Checks a loadout (e.g. one just loaded from a save file) against a catalog for unknown categories/skins - the stale-save-file path. |
| `SpineSkinSettings` | Resources-loaded settings singleton for `ApplyAsync`'s repack step - atlas size tier, format, and repack pacing. See [Settings](#settings-spineskinsettings) below. |

No static facade and no `ISkinComposer` interface. Unlike the rest of this ecosystem's substitutable pieces,
skin composition over a Spine skeleton has exactly one possible implementation - an interface here would only
leak Spine types into a seam nothing actually substitutes.

## Composing and applying

```csharp
using var composer = SkinComposer.For(skeletonAnimation);
composer.SetBaseSkin("default");           // optional, "default" is already the default
composer.SetPart("hair", "blonde");
composer.SetPart("outfit", "casual");
composer.ClearPart("hat");

SkinApplyResult result = await composer.ApplyAsync(ct: ct);
if (!result.IsSuccess)
{
    // e.g. result.Outcome == SkinApplyOutcome.SkinNotFound, result.Category, result.SkinName
}
```

`ApplyAsync` yields a frame every few parts combined instead of building the whole skin in one unyielded
loop - a large loadout never costs a single CPU spike frame, mirroring the throttled-batch pattern already
used elsewhere in this ecosystem for indefinitely-large async loops.

### Excluding slots (e.g. a no-face "emotion" skin)

```csharp
composer.ExcludeSlots("app_eyes_l", "app_eyes_r", "app_mouth");
await composer.ApplyAsync(ct: ct);
```

### Repacking into one atlas texture

```csharp
SkinApplyResult result = await composer.ApplyAsync(repack: true, ct: ct);
// composer.ActiveRepack.Texture / .Material valid until the next ApplyAsync or Dispose
```

A failed repack leaves the skeleton and any previously active repack completely untouched - `ApplyAsync`
only commits the new state (skeleton skin + `ActiveRepack`) after the repack succeeds, and only disposes the
*previous* repack once the new one is live. Re-`ApplyAsync` without `repack` after a repacked apply disposes
the stale repacked texture automatically. `SkinComposer.Dispose()` disposes whatever repack is still active;
the shared Spine intermediate atlas cache is only cleared once the last live `SkinComposer` in the scene is
disposed (refcounted), not on every build.

### Settings (`SpineSkinSettings`)

```csharp
// Assets > Create > KidzDev > Spine Skin Settings, saved under any Resources/ folder
// as "SpineSkinSettings" - ApplyAsync picks it up automatically.
```

`ApplyAsync(repack: true)` falls back to `SpineSkinSettings.Instance.ToRepackOptions()` whenever you don't
pass an explicit `RepackOptions` override. No asset present -> the same built-in defaults as
`RepackOptions.Default`, so this is non-breaking for existing callers.

`GetRepackedSkin` is a single synchronous call into spine-unity - there's no manual hook to chunk it across
frames the way the part-combining loop above is chunked. The honest levers this package actually gives you:

- **`atlasSizeTier`** bounds the worst-case cost of that one call (both CPU time to pack+encode and the
  resulting texture's memory footprint) - pick the smallest tier your art actually needs.
- **`minFramesBetweenRepacks`** prevents several skeletons repacking around the same moment (e.g. a lobby of
  avatars) from stacking multiple synchronous bakes into one frame; it's a global pacing gate across every
  `SkinComposer`, not a per-call setting.
- **`clearIntermediateCacheAfterRepack`** trades repack-to-repack speed (cache reused) for a smaller memory
  footprint (cache released right away) - pick it on memory-tight targets or when repacks are rare.
- Still call `ApplyAsync(repack: true)` during a loading screen or scene transition where you can - even a
  size-bounded repack is a real, non-zero cost.

### Single-slot swap without a full rebuild

```csharp
composer.SwapAttachment("cos_tool_r", "sword");
```

Swaps an attachment variant that already exists in the skeleton's current skin into a slot (e.g. a weapon in
a hand) - cheaper than rebuilding the whole combined skin for a one-slot change. Does not pull attachments in
from other skins; the variant must already be part of the currently-applied skin.

### Save-friendly loadouts

```csharp
SkinLoadout loadout = composer.ToLoadout();
string json = JsonUtility.ToJson(loadout);   // your save system writes this

var restored = JsonUtility.FromJson<SkinLoadout>(json);
SkinLoadoutValidationResult check = SkinLoadoutValidator.Validate(restored, catalog);
if (check.IsValid)
{
    composer.ApplyLoadout(restored);
    await composer.ApplyAsync(ct: ct);
}
```

## Requires spine-unity (not bundled)

The core package (`KidzDev.Unity.SpineSkin` - `SkinLoadout`, `ISkinCatalog`, `ListSkinCatalog`,
`SkinNameConvention`, `SkinLoadoutValidator`) has no Spine dependency and always compiles. Everything else -
`SkinComposer` and the rest of the product - lives in a separate assembly
(`KidzDev.Unity.SpineSkin.Spine`) gated by a single symbol, `SPINE_SKIN_SUPPORT`, via **either**:

- spine-unity installed as the UPM package `com.esotericsoftware.spine.spine-unity` - a `versionDefines`
  check picks this up with nothing to configure; **or**
- The `SPINE_SKIN_SUPPORT` scripting define - the manual fallback for spine-unity installed via the Asset
  Store / a raw drop, which (unlike a UPM package) has no Package Manager identity for `versionDefines` to
  match against. Add it to **Project Settings ▸ Player ▸ Scripting Define Symbols** for each build target.

The gate is a `defineConstraints` check on the whole assembly, not per-file `#if` - the assembly simply isn't
compiled at all when spine-unity is absent, with zero `#if` in the source.

Minimum spine-unity version: **4.1+** (relies on `Skeleton.SetSlotsToSetupPose()` /
`AnimationState.Apply(Skeleton)` and the current `Skin.GetRepackedSkin` signature) - compile- and
runtime-verified against a real spine-unity **4.2** install, see [Testing](#testing) below. Not yet verified
against 4.3, which reorganizes `spine-csharp` around a Data/Pose split (`BonePose`, `SlotPose`,
`PhysicsConstraint`, etc.) - if targeting 4.3+, verify manually before relying on it.

## Scope (v1)

- Skin-level mix-and-match (`AddSkin` per staged part) plus slot exclusion and single-attachment swap.
- **Not included in v1**: sprite-remapped equips (`GetRemappedClone` with an arbitrary runtime `Sprite`) -
  deferred, since it drags in PMA/texture-import correctness concerns that deserve their own pass.

## Separator slots (out of scope)

Want to sandwich a non-Spine GameObject visually between two of the skeleton's own render layers (e.g. a 3D
prop between the body and the hair)? That's spine-unity's own `SkeletonRenderSeparator` /
`separatorSlotNames` / `FindAndApplySeparatorSlots` mechanism - a rendering-order-splitting feature keyed
purely on slot names, orthogonal to `Skin`/attachment composition. spine-skin deliberately doesn't wrap it -
call spine-unity's API directly:

```csharp
skeletonRenderer.FindAndApplySeparatorSlots("separator-");
SkeletonRenderSeparator.AddToSkeletonRenderer(skeletonRenderer, partsRenderers);
```

One fact worth knowing for confidence: `SkinComposer.ApplyAsync`/`SwapAttachment` only ever change which
`Skin`/`Attachment` a `Slot` currently shows - they never touch the slot list itself (fixed by `SkeletonData`
at skeleton construction), so separator slots configured once keep working across repeated `ApplyAsync` calls
with no need to reconfigure them.

## Testing

The ungated core ships full EditMode coverage in this repo (`SkinLoadout` serialization/last-wins semantics,
`SkinNameConvention` parsing, `ListSkinCatalog`, `SkinLoadoutValidator`) - runs with no Spine dependency and
no authored skeleton assets.

**The Spine-gated half (`SkinComposer` and everything around it) has no *automated* coverage in this repo.**
That's structural, not an oversight: it requires the spine-unity assemblies plus an authored
`SkeletonDataAsset` with categorized skins, and Esoteric's license forbids redistributing either in this
repo or CI. It has been manually verified once, though, in a local project with spine-unity **4.2** installed
against Esoteric's own `mix-and-match-pro` example skeleton (8 real categories: `hair`, `eyes`, `clothes`,
`legs`, `accessories`, `eyelids`, `nose`, `full-skins`):

1. ✅ `KidzDev.Unity.SpineSkin.Spine` compiles with no errors (also 768/768 EditMode tests green project-wide).
2. ✅ Composed 3 real parts, `ApplyAsync`, skeleton rendered the combined skin (`Skeleton.Skin.Name` confirmed
   non-null and correct).
3. ✅ Re-`ApplyAsync` with a changed part, confirmed a distinct `Skin` instance each time (no stale-reference
   aliasing) - also confirmed live through the actual demo UI (button click cycled `hair` from `blue` to
   `brown` with zero errors).
4. ✅ `ApplyAsync(repack: true)` produced a real packed `Texture2D` (512x256) and succeeded.
5. ✅ `Dispose()` disposed the active repack handle (`IsDisposed == true` after).
6. ✅ `SwapAttachment` confirmed both ways: the failure path (unknown attachment name -> typed `SkinNotFound`,
   no exception) and a genuine repeatable successful swap (`mouth-close` <-> `mouth-smile` on a real
   two-attachment slot, confirmed via the actual `Slot.Attachment.Name` changing and changing back). This
   verification pass **found and fixed a real bug**: `SwapAttachment` originally called the same
   `ISkeletonTarget.Refresh()` used after a full skin change, but `Refresh()`'s `SetSlotsToSetupPose()`
   resolves every slot from its `SlotData.attachmentName` - the skeleton's fixed, skin-independent setup-pose
   default - which silently reverted the just-applied swap whenever that default wasn't the swapped-to name.
   `SwapAttachment` no longer calls `Refresh()`; `Skeleton.SetAttachment` alone is sufficient. A Memory
   Profiler check for zero growth over many repeated repacks is still open (not correctness-critical - the
   dispose/replace logic itself is confirmed correct, this is only about long-run memory pressure).
7. ⬜ The `SkeletonRenderSeparator` interaction (checklist item below) is still unverified.

If also using `SkeletonRenderSeparator`, confirm every split parts-renderer picks up the new repacked
material/texture on the frame after `ApplyAsync(repack: true)` - no stale material on one segment.

## Samples

- **Mix And Match** (`Samples~/MixAndMatch`) - code + scene wiring only, no bundled Spine skeleton/atlas
  (Spine Runtimes example assets aren't redistributable in an MIT package). Point it at spine-unity's own
  imported Mix and Match example skeleton, or your own categorized skeleton - see the sample's own README.

## Authorship

Built with [Claude Code](https://claude.com/claude-code), Anthropic's AI coding agent: the design, direction, and review are human ([@knabsiraphop](https://github.com/knabsiraphop)); most of the implementation code was written by Claude under that direction. All code is original — nothing copied from or bundled with third-party sources.

## License

MIT — see [LICENSE.md](LICENSE.md).
