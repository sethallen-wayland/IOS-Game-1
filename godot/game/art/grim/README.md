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

The wonders (`source/gen_wonders.py`, packed with `source/pack.py`): marble, gilt, verdigris and megalith, material ids 77
to 80 (the top of the range; 71 to 76 are left for other additions). Their models, one for each of the 19 wonders and a
grim scaffold for a wonder being built, are in `map3d/GrimWonders.cs`; the other moods keep `map3d/Wonders.cs`. To look
at them as they stand in play: `--mood=grimreal --do="wonderrow:sunpyramid+gardens;zoom:3.6"`.

Less mud (20 December 2026): `source/clean.py` flattens the broad dark-brown blotches of the ground and troop maps (turf,
steppe, needles, jungleearth, dirt, tundra, mud, hide, sackcloth, leather, bone, iron, timber) and keeps their fine grain.
Run it once after packing those maps. The Drakkull got two materials of their own: Bronze (71, the iron keeping the painted
colour) and Redscale (72, the red scale tiles, small, on their hides, wings and drakes).
