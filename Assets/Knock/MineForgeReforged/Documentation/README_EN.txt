MINE TO FORGE - REFORGED PIXEL KIT 2.0.0
knock | https://knock-game-assets.blogspot.com/
Support: suk88suk@naver.com

NEW BUILD
This is a newly authored replacement, not a repack of Mine to Forge v.1.
All three source art sheets and all included Unity scenes, clips, controllers,
prefabs and C# scripts were newly created for this version. Artwork uses
ChatGPT image generation. Visual style: coarse low-resolution pixel appearance.
Source PNG dimensions are larger than the apparent pixel-art design grid.

QUICK START
1. Back up your project. For first inspection create a clean Unity 2022.3 LTS
   or newer 2D project using the Built-in render pipeline.
2. Import MineForgeReforged_v2.unitypackage. Keep every package file selected.
   Alternatively copy the complete Assets/Knock/MineForgeReforged folder from
   the optional folder export into your project's Assets/Knock folder.
3. Wait for Unity to finish importing and compiling. No automatic content
   builder or Editor setup step is required to populate the demo scene.
4. Open Assets/Knock/MineForgeReforged/Demo/MineForge_Demo.unity.
   There are eight preplaced SpriteRenderers, their Animator controllers,
   an orthographic Camera and the demo controller, already serialized.
5. Use Game view at 1280x720 or 1920x1080 for the clearest UI. Other aspect
   ratios use letterboxing. Press Play.
6. Inspect all eight station animations. Select a station, Pause, use Frame +,
   or change Playback speed from 0.25x to 2x.
7. On the production workbench, use MINE > SMELT > FORGE > QUENCH in order.
   Auto cycle runs the same example rules. Reset demo restores starting stock.
8. Open Console and confirm that no errors are emitted in your Editor.

EXAMPLE RECIPES / INCLUDED DEMO RULES
Mine: no input, 1.0 second, produces 2 iron ore.
Smelt: consumes 2 iron ore and 1 coal, 2.0 seconds, produces 1 iron ingot.
Forge: consumes 1 iron ingot and 1 wood, 1.6 seconds, produces 1 hot blade.
Quench: consumes 1 hot blade, 1.2 seconds, produces 1 finished sword.
Starting fuel: 8 coal and 8 wood. Auto stops if a required resource runs out.
These are demonstration recipes, not a complete economy or crafting game.
No character controller, combat AI, save system, multiplayer or audio included.

CONTENT
8 station designs: Furnace, Anvil, IronDeposit, Minecart, Bellows,
QuenchBarrel, Grindstone, CastingStation.
Each station has 4 authored image frames at 6 fps in a looping native clip.
The clip repeats its first image at the loop boundary; this is not a fifth
unique frame. 8 .anim files, 8 .controller files and 8 station prefabs.
16 inventory designs: iron/copper/coal/gold ore, iron/copper/gold/steel ingots,
wood, pickaxe, hammer, tongs, sword, axe, shield and nails; 16 item prefabs.
24 unique designs, 48 sprite frames total, 1 serialized native .unity demo.
All atlas slicing, pivots, GUIDs and animation references are supplied in .meta.
Textures use Point filtering, no mipmaps, no compression and Full Rect sprites.
Source PNG bytes are retained unchanged. Atlas rectangles intentionally follow
the source artwork layout rather than assuming a perfectly uniform grid.
Some AI-authored frame shapes may vary slightly; inspect motion for your use.

RUNTIME / EDITOR CODE
Scripts/ForgeProduction.cs: plain C# single-job production state model.
Scripts/MineForgeDemo.cs: optional demo UI and preview controls.
Editor/MineForgeValidation.cs: explicit import/reference checks; does not run
automatically or change your project settings. Tools > Knock > Mine and Forge
> Validate Imported Package. A passing reference check still requires Play
Mode inspection. Tools > Knock > Mine and Forge > Open Demo opens the scene.

COMPATIBILITY AND VALIDATION LIMIT
Authored for Unity 2022.3 LTS or newer, Built-in 2D, default Sprites/Default
material and Unity IMGUI. No third-party packages, paid fonts, custom shaders,
new Input System, old Input Manager or external service are required by code.
URP/HDRP compatibility has not been verified. Do not advertise it as verified.
Unity Editor is not installed in the build environment. Actual import,
compilation, Play Mode, build and Asset Store Validator have NOT been run.
Two offline QA passes cover content, serialized references, C# syntax and
archive roundtrip only; see QA_REPORT.txt. They do not replace Editor testing.

BEFORE RESUBMISSION
Use a clean Built-in project. Verify imported sprites/prefabs and eight clips,
run the menu validation, open the scene, exercise all demo controls and recipes,
check Console, then run the current Asset Store Tools Validator. Upload the
new package content through Unity Editor. Do not submit the previous v.1
binary merely because its marketing media has been updated.

LICENSING
Store purchases are governed by the applicable Unity Asset Store EULA.
This download does not add third-party artwork or font licenses.
AI_DISCLOSURE.txt documents the art generation and implementation workflow.
