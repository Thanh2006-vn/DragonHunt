# Dragon Hunt environment art

Procedurally drawn in `Tools/Art/generate_level_floors.py`.
- `forest_path_map_1440x320.png`: full Forest layout, dirt path across the center and dense trees along both sides; 45x10 world units at 32 PPU. Use as a non-tiled Sprite.
- `forest_ground_seamless_512.png`: plain grass material variant; not the full Forest layout.
- `mountain_summit_seamless_512.png`: DragonFight stone floor, seamless, 16x16 world units at 32 PPU.
- `../Props/MountainSummit/summit_rock_*.png`: four transparent 2x2 world unit rock decorations.
- MountainSummit floor and props share one limited palette of five slate-gray colors.

Unity import for all PNGs: Texture Type Sprite (2D and UI), Sprite Mode Single, Pixels Per Unit 32, Filter Mode Point (no filter), Compression None.
