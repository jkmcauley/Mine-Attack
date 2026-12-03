# Cozy Sandbox Tileset - Unity guide
by Fleuff Studios

A seamless 16 x 16 side-view tileset for platformer, sandbox, mining and farming games: grass, dirt, farmland, mud,
stone, 6 ores, slopes, gentle slopes, half blocks, cave ceilings, cave walls, water, ladders, ropes, platforms, fences
and decorations. 1,392 tile pieces, joined for you by smart tiles.

## Quick start
1. Open **Demo/Cozy Sandbox Tileset Demo** to see a finished level.
2. Open **Window > 2D > Tile Palette** and choose **Cozy Sandbox Palette** (in Tiles/).
3. Paint with the smart tiles. Each one turns into the exact piece that fits its neighbours: edges, corners, slopes,
   half-block steps, the grass under a slope, farmland beside grass, cave ceilings. Just paint the kind you want.

## Layers (back to front)
Make one Tilemap per layer under a Grid, with the Tilemap Renderer sorting order rising in this order:
**Walls** (cave walls), **Water**, **Ground**, **Stone**, **Ores**, **Decor** (ladders, ropes, fences, platforms, flowers).
- Paint dirt under your stone too: stone sits on its own layer, so stone and dirt never need joining pieces.
- Put **FleuffSandboxLayer** on the Walls Tilemap and add Ground and Stone to **Block Layers**: walls then get a soft
  shadow under the rock above, and update by themselves when the ground changes.

## Collisions
- Add a **Tilemap Collider 2D** to Ground and Stone (optionally with a Composite Collider 2D). Full blocks, 45-degree
  slopes, gentle slopes, half blocks and ceiling slopes all have matching collision shapes.
- Platforms are one-way: on the Decor Tilemap add a Tilemap Collider 2D with **Used By Effector** ticked, and a
  **Platform Effector 2D**. Ladders, ropes and decorations have no collision.

## Game code (farming, digging, mining)
Smart tiles fix their neighbours by themselves, so changing the world is just SetTile:

```csharp
using FleuffStudios.Sandbox;

ground.SetTile(cell, farmlandTile);                    // till grass into farmland (a smart tile from Tiles/Smart Tiles)
ground.SetTile(cell, null);                            // dig a block out
string kind = FleuffSandbox.KindAt(ground, cell);      // "G", "F", "S45R" ...
bool climb  = FleuffSandbox.IsClimbable(decor, cell);  // ladders and ropes
string ore  = FleuffSandbox.OreAt(ores, cell);         // "coal", "iron", "copper", "silver", "gold", "diamond"
```

Kinds: G grass dirt, B dirt, F farmland, W watered farmland, M mud, S stone, GH / BH half blocks, G45R / G45L (also B and
S) 45-degree slopes, G2R1 G2R2 G2L1 G2L2 (also B) gentle slopes, BC_R BC_L SC_R SC_L ceiling slopes.

## What's inside
- **Tiles/cozy_sandbox_tiles_16x16.png** the atlas, sliced, with collision shapes.
- **Tiles/Smart Tiles/** a smart tile per kind, plus cave walls and animated water.
- **Tiles/Decor Tiles/** ores, flowers, ladders, ropes, fences, gates and platforms.
- **Tiles/Cozy Sandbox Palette** the ready-made Tile Palette.
- **Data/** the joining rules (Cozy Sandbox Set) and the same rules as JSON.
- **Documentation/** this guide and a labelled picture of every tile.

## Pixel-perfect tips
- The atlas is imported at **16 pixels per unit** with **Point** filtering and **no compression**, so pixels stay sharp.
- Add **FleuffPixelCamera** (Fleuff Studios/Shared/Scripts) to an orthographic camera: it picks the biggest whole-number
  zoom that fits the screen, so every pixel stays the same size. Works with the Built-in Render Pipeline, URP and HDRP.

## Owning more than one Fleuff Studios pack
The shared scripts live in `Assets/Fleuff Studios/Shared/` (the smart-tile scripts in `Shared/Platformer Tiles/`, also
used by the Underwater Sea Tileset). Every pack ships the same copy, so importing another pack just updates it and never
makes a duplicate.

## Support
Questions or requests: fleuffstudios.com (contact page). Credit is appreciated: "Art by Fleuff Studios".
