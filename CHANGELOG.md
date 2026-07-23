# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-07-23

### Added
- `SkinComposer`: async (`UniTask`) skin mix-and-match over a `SkeletonAnimation`/`SkeletonGraphic` -
  `SetPart`/`ClearPart` per category, `ExcludeSlots`, `ApplyAsync` (frame-yield-throttled combine, never a
  single-frame CPU spike on large loadouts), optional atlas repack, `SwapAttachment` for single-slot swaps
  without a full rebuild. Compiles only when spine-unity is installed (`SPINE_SKIN_SUPPORT`
  `versionDefines`/scripting-define gate) - inert otherwise, no `#if` soup in the source.
- `RepackedSkinHandle`: explicit `IDisposable` owning the repacked `Texture2D`/`Material`, composer-owned and
  auto-replaced on re-`ApplyAsync` instead of the old global `AtlasUtilities.ClearCache()`-after-every-build
  pattern; last-live-composer-out still clears the shared intermediate cache exactly once.
- `ISkinCatalog` / `ListSkinCatalog` (Spine-free) / `SkeletonDataSkinCatalog` (Spine-gated): enumerate
  available part skins per category from a `category/name` skin-naming convention (`SkinNameConvention`).
- `SkinLoadout`: `JsonUtility`-safe serializable category-to-skin-name map, injected-persistence friendly
  (consumer owns the save file), plus `SkinLoadoutValidator` for detecting stale/unknown entries against a
  catalog.
- Zero automated coverage for the Spine-gated half (requires a licensed spine-unity install + skeleton
  assets, cannot ship in this repo/CI) - see README Testing section for the manual verification checklist.
  Manually verified once during development against a real spine-unity 4.2 install and Esoteric's own
  `mix-and-match-pro` example skeleton: combine, re-apply (no stale skin reference), repack (real packed
  texture produced), a genuine repeatable successful `SwapAttachment` plus its failure path, and dispose all
  confirmed working end to end.

### Fixed
- `SwapAttachment` silently reverted the swap it had just applied, whenever the target slot's
  skeleton-data setup-pose default attachment wasn't the swapped-to name. Cause: it called the same
  `Refresh()` used after a full skin change, whose `SetSlotsToSetupPose()` resets every slot from its fixed
  `SlotData.attachmentName` - independent of anything just set via `SetAttachment`. Found via manual
  verification against a real skeleton (a `mouth` slot with two named attachments). Fix: `SwapAttachment` no
  longer calls `Refresh()` - `Skeleton.SetAttachment` alone is sufficient and needs no further step to render.
- **Mix And Match** sample (`Samples~/MixAndMatch`): runtime-driven demo scene - one Prev/Next row is
  generated per category straight from whatever skeleton's catalog you assign, nothing hardcoded to a
  specific character. Ships with no skeleton assigned (Spine example assets aren't redistributable in an MIT
  package) - see the sample's own README for pointing it at spine-unity's own example or your own character.
- `SpineSkinSettings`: Resources-loaded settings singleton (mirrors `AddressablesToolkitSettings`) for
  `ApplyAsync`'s repack step - atlas size tier, format/mipmaps/padding, whether to clear spine-unity's shared
  intermediate cache after each repack, and a `minFramesBetweenRepacks` pacing gate for when several
  skeletons repack around the same moment (e.g. a lobby of avatars). No asset present -> same built-in
  defaults as before, non-breaking.
- Documented (README) that separator-slot rendering (`SkeletonRenderSeparator`/`separatorSlotNames`) is
  intentionally out of scope - it's a rendering-order-splitting mechanism orthogonal to skin/attachment
  composition, call spine-unity's own API directly.
