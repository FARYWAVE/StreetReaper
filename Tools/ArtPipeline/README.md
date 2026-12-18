# Sprite processing

`python Tools/ArtPipeline/slice_sprites.py` reads PNG sheets from `ArtSource/StreetReaper/Raw`. It registers each frame on the 64-pixel grid and saves the runtime sheets and individual frames in `Assets/Art/Sprites`.

Unity: `Tools > StreetReaper > Build Assets and Level` creates clips, controllers, props, weapon prefabs, new modular chunks and applies them to the existing game scene. Original files are backed up under ArtSource/StreetReaper/OriginalAssets before applying changes.
