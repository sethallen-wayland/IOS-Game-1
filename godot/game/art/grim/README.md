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
