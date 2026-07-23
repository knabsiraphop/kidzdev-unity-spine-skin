# Mix And Match Sample

Code + scene wiring for `SkinComposer` driven entirely from a real skeleton's own catalog - no categories
are hardcoded. `MixAndMatchDemoController` reads `SkeletonAnimation.skeletonDataAsset`'s skins via
`SkeletonDataSkinCatalog`, builds one Prev/Next row per category found (`hair`, `clothes`, `eyes`, ...), and
wires a "Repack" toggle. It works on **any** categorized skeleton you assign - it isn't specific to any one
character.

## No skeleton is bundled

Spine Runtimes example assets aren't redistributable in an MIT package, so `MixAndMatchDemo.unity`'s
`MixAndMatchCharacter` GameObject ships with `SkeletonAnimation.skeletonDataAsset` **unassigned**. Assign one
before pressing Play:

- **Use spine-unity's own Mix and Match example** (recommended for a quick try): install the
  `com.esotericsoftware.spine.spine-unity-examples` package (Package Manager > Add package via git URL, or
  the Spine Unity Download page), then drag its `mix-and-match-pro_SkeletonData` asset onto the
  `Skeleton Data Asset` field. Set the controller's `Base Skin Name` field to `skin-base` (that example's own
  body-base skin name - `default` in that asset is an empty placeholder skin, not the character).
- **Use your own character**: any `SkeletonDataAsset` whose skins follow the `category/name` naming
  convention (see the package README's "Skin naming convention" section) works as-is - just assign it and
  set `Base Skin Name` to whatever your rig's base/body skin is actually called.

This sample was verified during development against spine-unity's own `mix-and-match-pro` example (8
categories, `skin-base` base skin) - combine, re-apply, repack, and unknown-skin/attachment failure paths all
confirmed working end to end.

Spine rigs vary widely in authored unit scale - `MixAndMatchCharacter`'s transform and the Main Camera's
orthographic size are tuned for that specific example (~100-unit rig, so a 0.01 local scale) and will very
likely need adjusting to fit whatever skeleton you actually assign.

## Files

- `MixAndMatchDemo.unity` - the scene (Canvas + category rows generated at runtime, `SkeletonAnimation` in
  world space).
- `Scripts/MixAndMatchDemoController.cs` - builds one row per category from the assigned skeleton's catalog,
  wires the repack toggle, drives `SkinComposer.ApplyAsync`.
- `Scripts/CategoryRow.cs` - a single category's Prev/Name/Next row, cycling through that category's skins.
