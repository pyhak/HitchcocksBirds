# Hunter and Tactical • animated art sources

The shipped alpha.5 Primitive is unchanged. Each folder has a packed Blender scene, FBX, sRGB base colour map (2048 px) and transparent icon (512 px). Keep the directories separate. In the game since alpha.6: `hbKadaHunter` and `hbKadaTactical` ([KADA](../../../docs/KADA.md)).

| Model | Triangles | HBK1 vertices | Height |
| --- | ---: | ---: | ---: |
| Hunter | 18154 | 17912 | 23.42 cm |
| Tactical | 18424 | 17005 | 23.74 cm |

Blender 4.3.2 round trips preserve Draw and Release. Frames 1/45/54 show idle, drawn and snap poses. Both FBXs passed tools/kada.py convert and write_mesh. Use each mesh's own pouch position, draw and release offsets. The rest pouch is higher than T1 to keep the brand visible.

For game integration, give each variant its own item ID, icon and asset path. Keep the existing T1 path for legacy saves. Check hand clearance, wrist brace clipping and pouch position on both clients. No damage values, recipes or unlocks changed.
