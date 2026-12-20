# Potential Graphic Change: the grim texture set (a sample)

Twelve tileable materials, made by the scripts in `source/` (numpy + Pillow, no external art):
hide, iron, leather, sackcloth, bone, timber, stonewall, mud (the Gorrakh's figures and towns) and turf, rock, dirt, snow (the ground).

- `<name>_ar.png`: albedo (sRGB) with roughness in alpha, 512 px.
- `<name>_nm.png`: normal map (OpenGL, +Y up) with metalness in alpha, 512 px.

They are used only by the "Grim (textured)" world mood (`Moods.GrimReal`, `map3d/GrimTex.cs`): laid on the existing
flat-shaded meshes by triplanar projection, so no model needed UVs. To try it: Settings, World mood, "Grim (textured)",
or run with `-- --mood=grimreal`.

Regenerate: `python3 source/gen.py out && python3 source/gen_ground.py out` (writes 1024 px maps to `out/`), then pack
into `_ar` / `_nm` at 512 px as described in the thread.

Later additions (`source/gen_more.py`, packed with `source/pack.py`): the building materials of the other seven peoples
(whitestone, leafroof, mossflag, obsidian, blackiron, duskpave, sandstone, palmthatch, jungleearth, fieldstone, thatch, gravel,
seastone, bluetile, sand, adobe, canvas, brickpave, cryptstone, lead, blight) and the land and its trees (steppe, tundra, ice,
needles, bark, pinefoliage, leaves, cactusskin). New town models for every people are in `map3d/GrimModels.cs` and
`map3d/GrimModels2.cs`; fuller trees, rocks and plants in `Props3D.GrimProp`; craggier mountains in `Terrain3D.GrimPeak`.
