# Tears Of The Forge: Style Guide

**In one line:** dark, heavy forge machines that glow from within, set in a colourful, dreamlike world.

Inspired by the *principles* of Mechanical Ascension X (Roblox). Never copy its
specific machines, names, logo or assets.

## 1. The five rules

1. **Dark body, bright heart.** Machines are dark metal and stone. The glow sits where the action happens.
2. **One glow colour per object.** It tells the player the tier or function. Never mix two on one machine.
3. **Built from parts.** Every item looks like a Roblox Studio build: plain blocks, wedges, cylinders and jagged shards, with
   sharp edges. Chunky and angular, never bevelled. No thin, fiddly detail. See section 3.
4. **Machines are dark, the world is colourful.** Saturated colour belongs to plants, crystals and sky.
5. **Scale is progression.** Early machines are small and simple. Late-game machines are huge monoliths that dwarf the player. See section 4.

## 2. Materials

Use the shared materials in `Assets/Art/Materials`. Do not make one-off copies.
Blender material slots use the same names and are remapped to these on import.

| Material | Hex | Use |
|---|---|---|
| `M_DarkPlate` | `#30333D` | Main machine body, diamond-plate metal |
| `M_Steel` | `#7C8494` | Lighter frames, panels, character body |
| `M_Brass` | `#B07A3C` | Small accents only, under 10% of an object |
| `M_Stone` | `#4A4C5C` | Rock, foundations, mines |
| `M_BuildGrid` | `#3B4252` | Buildable floor, thin faint line per cell. Must never compete with machines |
| `M_Glow_Ember` | `#FF6A1F` | Emissive, tier 1 |
| `M_Glow_Frost`, `M_Glow_Verdant`, `M_Glow_Arcane` | see below | Emissive, tiers 2 to 4 |
| `M_Beam_Ember`, `_Frost`, `_Verdant`, `_Arcane` | glow colours, 42% | The see-through sheet of an upgrade beam. For nothing else |
| `M_OreValue` | tier designs | The text above ore with its value |
| `M_Molten` | ember | Molten metal: one solid ember glow with faint, broad waves of heat that drift. No cracks or crust. Channel, hot metal |
| `M_MoltenFall` | ember | The same, falling. Only for the falls |
| `M_Flame` | yellow to ember | Flames that sway. Needs the vertex colours of `tag_flame` in `forge_style.py` |
| `M_Lantern` | ember | Lantern glass that flickers |
| `M_SunShaft` | sunlight | Shafts of light from the windows |
| `M_Snowscape` | vertex colours | The snowy land outside. Lit by the sun and sky only |
| `M_Snowfall` | white | The flakes outside the windows |
| `M_Puff` | grey | Eight-sided puffs: steam, dust and smoke |
| `M_BeltTread` | `#7C8494` | The running surface of a belt. The texture is 1 m long and moves (`BeltSurface`) |
| `M_BeltFlow` | the item's glow | Bands of light that run along a belt while it is being placed. White where it doesn't fit |
| `M_Preview_Valid` | `#E8EAF2` | See-through placement preview and outline: it fits, or it is selected |
| `M_Highlight` | `#E8EAF2` | Faint sides of the box around the item under the cursor |
| `M_Spark` | white, 2x | The sparks of ore. The particle's own colour makes them match the glow |
| `M_Preview_Invalid` | `#FF8A80` | See-through placement preview: it doesn't fit |

### Glow colours

Crimson has no material yet. Create it as `M_Glow_Crimson` when first needed.

| Name | Hex | Meaning |
|---|---|---|
| Ember | `#FF6A1F` | Tier 1, heat, furnaces, the player |
| Frost | `#4FD8FF` | Tier 2, upgraders, cooling |
| Verdant | `#3DFF6E` | Tier 3, energy, processing |
| Arcane | `#B44CFF` | Tier 4, magic, crystals |
| Crimson | `#FF2A3C` | Tier 5, corrupted, endgame |

Glow materials: black base colour, emission = the hex colour at 2x intensity. Brighter clips and shifts the hue.
Keep glow to roughly 5-15% of an object's visible surface.

### World colours

Teal `#2A8C8C`, magenta `#C23B8A`, orange `#E0742E`, purple `#6B3FA0`, deep blue `#1F2F6B`.

## 3. Shapes and scale

- 1 Unity unit = 1 metre. The player is about 1.8 m tall.
- **Build cell = 1 x 1 m.** Machine footprints are whole cells.
- Make big forms heavy at the bottom: stack smaller blocks on larger ones, or lean wedges against them.
- **Every upgrader has a beam, and ore is upgraded only when it touches the beam.** It is a see-through sheet in the tier colour, from
  emitter to emitter across the whole belt, with a solid glowing bar on top (`upgrade_beam` in `shape_parts.py`). Keep it in sight:
  a closed machine has it at its mouth. It has no collider and no shadow. Only upgraders have one.
- **Gates and teleporters** notice ore with a flat glowing line on the belt (`scan_line`), so they never look like upgraders.
  A lip on the side of a gate shows where it pushes to. Its sides stay open: posts stand at the back corners.
- **Teleporters** glow in the colour the player chose (`Channels`), which is their function. A sender is a portal with horns that lean
  inward, a receiver a ring on the belt between four upright horns.
- Silhouettes: upgrader = arch over a conveyor; mine = stepped plinth, heavy tower, braced neck and a blunt head; processor = glowing pad.
- **Belts are 2 m wide (2 cells)** with the surface at 0.21 m, on every conveyor and upgrader.
- **A lip shows the direction, never an arrow** (`lip` in `shape_parts.py`, made by `belt`). It is a low ramp with a glowing edge at the
  belt's exit, with a tongue that hangs over the end and slopes to the floor. It shows only where nothing stands next to it, so never between two machines. Nothing collides with it.
- **Belts join without a gap.** They fill their cells to the edge, with square ends. The first conveyor is
  a flat slab without walls. Better conveyors have solid side walls that run on from one belt to the next. A wall opens by
  itself where another belt feeds in. In Blender, each wall is a separate object with a name starting with `wall`.
- **Mines are symmetrical,** left and right, rubble included. `make_item_models.py` refuses to export one that isn't.
- A glowing seam runs around a mine's plinth, in its tier colour: the ore it stands on.
- A mine's nozzle reaches 1 m past its front edge, over the middle of a belt placed there.
- **Every processor sells on a pad of exactly 2 x 2 cells** in its middle (`sell_pad`), a glowing bed under a square grate. Nothing stands on it.
  A bigger processor has a flat floor around it with a slatted chute from every side (`deck`), and its body stands in the corners.
- **Mobility items** are made for the player's feet, so they stay small in every tier: 2 x 2 cells, or 4 x 4 for a vent. Steps are at most 0.2 m high.
  Gadgets have a flat plate or grate, and a lip shows where one throws you. Infusers are stepped pedestals with a glowing top: swept fins
  mean speed, tall spires mean jump, and a low rail means back to normal. More fins or higher spires come with every tier. Shapes: `mobility_shapes.py`.
- A pad may glow on more of its surface than other parts.
- **Ore is always the same solid 0.4 m cube** with sharp edges and four flat, square studs on each side, like a plain Roblox part.
  Ores differ only by material, texture and sparks, never by shape. The body is a main material of the mine that made it, the
  studs and sparks its glow colour. The two mines of a tier have different bodies.
- **Value text:** every ore has its value floating above it, in the design of the tier of its mine (`OreValues`), with a dark outline.
  Players can set its size from 50% to 200%. It faces the camera, keeps its size on the screen and fades out between 28 and 36 m. It stands still, like the item grids.
- World plants and rocks are faceted low-poly, and may be oversized.

### Building with parts

- **Parts:** block, wedge, corner wedge, cylinder, ball, shard (a jagged spike) and gem (a crystal that floats). They are in
  `Tools/Blender/shape_parts.py`. A slope is a wedge, not a tapered block.
- **No bevels, chamfers or rounded edges.** Faces are flat and shading is flat, also on cylinders (8 to 16 sides) and balls.
- **Sizes:** the main body is 1 to 5 large parts that give the silhouette. Then add a few medium parts (buttresses, caps, beams) and a
  little trim. The thinnest trim is about 0.05 m in tier 1, 0.1 m in tiers 2 and 3, and 0.2 m in tier 4.
- **Combining:** push parts into each other, so nothing looks glued on. Let caps and trim stick out 0.02 m or more in tier 1,
  and up to 0.4 m in tier 4. Visible seams and steps between parts are good.
- **Jagged shapes are welcome** where they fit: ice, crystals, flames, thorns, teeth, broken stone, horns. Vary their height and lean.
  Mines stay symmetrical, so mirror them there.
- **No flicker (z-fighting):** two parts must never show a face in the same plane. Offset one by 1 cm or more, or hide it inside the
  other. `make_item_models.py` checks this and refuses to export a model that breaks it.
- The player and the baseplate still have small chamfers from before this style. Keep new items sharp.

## 4. Progression: small to monolithic

| Tier | Footprint (cells) | Height | Character |
|---|---|---|---|
| 1 Ember | 1x1 to 2x2, upgraders 4x2 | up to 2 m | A few plain blocks, one small glow |
| 2 Frost | 3x3 | 3-5 m | Clear frame, one moving part |
| 3 Verdant | 5x5 to 6x6 | 8-12 m | Layered body, taller than anything before |
| 4 Arcane | 9x9 to 12x12 | 20-30 m | Towering, walk-under arches, floating parts |
| 5 Crimson | 16x16 to 30x30 | 50-100 m | Monolith: one colossal, simple silhouette |

- Bigger does **not** mean busier. Monoliths are a few enormous slabs with deep glowing seams.
- Show scale with small details at player height: steps, doors, railings, lamps.
- Edges stay sharp at every size. Parts grow with the machine instead of getting more numerous. Big parts move slowly.
- **The baseplate grows too:** 40, 60, 90, 130, 180 cells a side, one size per tier. Its pylons and
  foundation grow with it. It is generated in code by `Assets/Scripts/World/Baseplate.cs`; call `Upgrade()`.
- Never hard-code the plate size. Read `Baseplate.Size` and listen to `Baseplate.Resized`.

### The giant's forge

The game takes place on the workshop floor of a giant. `Tools/Blender/make_forge_hall.py` makes the hall, `ForgeHall` arranges it.

- **Scale:** the hall is 270 m wide and 130 m high. The anvil is about 28 m high and the windows 60 m. Give props a giant's size and show the
  player's size with something small beside them, such as the little door in the gate.
- **Parts:** the same sharp-edged parts as the items, only bigger. Trim is at least 0.5 m thick, and two faces that point the same way
  are at least 3 cm apart, because they are seen from far away. The script refuses to export a hall that breaks this.
- **Closed:** floor, walls and roof leave no gaps. The sky shows only through the windows.
- **Outside** it is always winter: faceted snowy peaks with violet rock, giant teal pines, snow on the sills and icicles under the window tops. Snow falls slowly.
  The sky keeps its colours of the day. It never comes inside, and nothing out there glows.
- **Furnished:** a workbench, crates and kegs, a sword rack and a grindstone stand in the corners outside the channel. Iron plates sit where floor
  stones meet, and cramps hold some bricks. Small lamp posts at the bridges are for the player's kind.
- **Quiet:** walls and floor are `M_Stone` and `M_DarkPlate`. Ember is the only glow: hearth, lanterns, hot metal, the falls and the channel in the floor.
- **Alive:** something always moves, but slowly and far away: fire, molten metal, the power hammer, gears, bellows, swinging chains, steam.
  One loud moment at a time (the hammer), with long rests. It must never draw the eye away from the factory.
- **Cold:** in the intro the forge is dead: grey glass, dark metal, moonlight. The fire spreads outward from the hearth.
- Keep 105 m above the middle free, and everything further than 96 m from the middle, so the largest baseplate and tier 4 machines fit.
  Crimson machines of up to 100 m just fit too.

## 5. Lighting and post-processing

- URP, linear colour, HDR on.
- **Day and night** (`DayNightCycle`): the sun rises in the east, stands in the south at noon and sets in the west, never higher
  than 38 degrees, so it shines through the windows. At night the same light is a dim, cool moon.
- Sky, ambient light and haze follow the time: teal and blue by day, orange and violet at dawn and dusk, deep blue with stars at night.
- The hearth and lanterns always burn. They keep the hall warm and readable at night. Only the sun casts shadows.
- Shadows reach across the whole hall, or sunlight would shine through the walls.
- Bloom threshold about 1, so only emissive materials bloom. Neutral tonemapping.
- Shared profile: `Assets/Settings/ForgeVolumeProfile.asset`.

## 6. Motion

- Weighty and mechanical: slow wind-up, firm stop.
- Ore and the player swing around belt corners with their momentum. Nothing snaps to a new direction.
- **Highlight:** the item under the cursor gets a light, see-through box around its cells, as high as the model (`HitboxHighlight`).
  Many selected items get outlines on the ground instead. Never show both kinds at once: while adding to a selection, the hint at the
  bottom names the item under the cursor.
- **While placing,** bands of light run along every belt toward its exit, one per metre, at about the speed of the belt.
- **Machines move:** belts run all the time. Mines kick, presses slam and bellows pump at the moment they work on an ore. Crystals float and
  rings turn slowly, and faster while they work. An upgrader's beam stays calm when ore is upgraded: only sparks fly. Fast hit, slow return.
- **When an upgrader can do nothing** for an ore, its beam goes out and flares up twice, in its own colour and at most once a second, with a
  quiet, dull sound.
- **Effects of machines** are small: a few sparks in the tier colour and one puff. Far away and in huge factories they are left out.
- Placed items drop a short way and stop hard, without bouncing. Dust shoots out from under them.
- Menus open with a 0.14 s slide and fade, and close at once. Buttons react instantly when pressed. Use `UIMotion`.
- Glows may pulse gently. Sparks and embers rise and match the object's glow colour.

## 7. UI

- UI Toolkit. All menus share `Assets/UI/Menu.uss`; use its colour variables.
- Dark plate panels, light text, ember for accents, hover and focus only.
- **Everything is rounded and smooth.** Use the variables in `Menu.uss`: `--round-large` (20 px) for panels, `--round` (12 px) for
  buttons, boxes and pictures, `--round-small` (8 px) for small parts. No square corners. This is for the UI only: models have sharp edges.
- Buttons are dark, with a thin even outline that turns ember on hover and focus. Labels are short capitals.
- Every menu must work with mouse, keyboard and gamepad.
- **Tier colours** may be used in item UI, but only for that item: its tier banner, tag, picture frame and title lines.
  Text on a tier colour is near-black. The higher the tier, the richer the design, see "Tier designs" below.
- Item screens share `Items.uss`. The Inventory is a panel on the left and the Shop one on the
  right. The Inventory has its grid above and the selected item below. The Shop has the selected item on the left, and category
  tabs, a search field and square price tiles on the right. Keep the middle clear, so the factory stays visible.
  Only the Index fills the screen: a list of tiles, boxes with statistics, and a card with the picture. Its titles use the item's tier colour.
- **Green `#1E583E` and red `#622E34`** mark buying more and taking away in the Shop (Buy, + and −).
- Both panels have a FILTERS button. It pops out Sort By, Category and Tiers (`ItemFilters`) beside the panel, as
  boxes (the Shop has its categories as tabs instead) with two columns of buttons. Only one popout is open at a time. Selected choices get a light outline.
  Choices without any items are greyed out.
- **Category colours** are dark, muted tints with pale text, used for the category buttons: Conveyor teal `#2C5258`,
  Mine blue `#2C4266`, Upgrader brown `#584632`, Processor red `#622E34`, Decoration green `#1E583E`, Mobility violet `#4A3668`.
  Tier buttons are the tier's own design, darkened, with pale text.
- **Tier** is progression (Ember to Crimson). **Tag** is what the item is: Conveyor, Mine, Upgrader, Processor, Decoration, Mobility.
- Something the player cannot afford is dimmed, with its price in soft red `#FF8A80`. Always say how much is missing.
- **Descriptions** say what an item looks like: its shape, material and character, in one short sentence or two (up to about 90 characters).
  They never say what it does. The numbers are stat lines, see `ItemText.Stats`: ore value and time per ore, multiplier, limit
  and MPU, "+$1" for an additive upgrader, "+$2 up to $15" for a stepped one, what a processor pays, or the use of a special conveyor. The Shop, Inventory and Index all show them.
- **MPU** is the multiplier per unit: an upgrader's multiplier divided by the cells it covers. Only multipliers have one.
- When a model changes, check that its description still fits.
- A stat that does not apply shows as "—", never 0 or blank.
- The mouse cursor is always visible. Never hide or lock it.
- **While placing or moving,** a small dark card at the right edge lists the keys: what it does on the left, the key in a rounded box on the right.
- **Key colors** (`key-color--` in `Items.uss`) have pale text and a lighter outline: Inventory and Rotate blue, Shop and Place green, Index and Look purple,
  Cancel red, Undo and Redo brown. Only for keys on the HUD and in that card.
- Never write a key name into text. Use `GameControls.Name`, because players can change their controls.
- The menu beside a placed item is a small dark panel with an outline in the item's tier colour.
  For many selected items the outline is light, because they can be of different tiers.
  An item's own choices stand above the buttons: colours as a row of swatches, the rest as fields to type in. Text that makes no sense brings back the old choice.
- **Main menu:** the burning forge at dusk with the automaton in front. The left side is darkened for the text, the right stays free.
  Continue comes first and has the only ember outline. Lines slide in one by one. The title has an ember glow, nothing else does.
- **Intro:** wide black bars, one short line of text at a time, title together with the hammer. It can always be skipped. Scenes fade through black.
- **New song:** the same card as in the pause menu slides in at the bottom left for 5 seconds when a song starts, then fades away. Not over an open screen.
- **Pause menu:** a small card at the bottom left slides in with the name of the song. It is hidden when the music is off.
- Save slots have a list on the left and the selected slot on the right. Deleting always asks first.
- Item icons are 256 px, transparent, seen from the front corner. Made by `Tools/Blender/render_item_icons.py`.

### Tier designs

An item's design in the UI gets one more colour and one more layer of detail with every tier. See `Docs/TierDesigns.png`.

| Tier | Colours | Detail | Frame | Backdrop behind the picture |
|---|---|---|---|---|
| 1 Ember | 1: `#FF6A1F` | Flat colour | 3 px | Flat dark |
| 2 Frost | 2: `#4FD8FF` `#4F9CFF` | Plain gradient | 3 px | Two-colour gradient |
| 3 Verdant | 3: `#3DFF6E` `#C2FF4A` `#2EE6B0` | Gradient with a soft sheen | 4 px | Three-colour glow |
| 4 Arcane | 4: `#B44CFF` `#FF6AD5` `#8A84FF` `#5CC8FF` | Crystal facets, flows slowly | 5 px | Glow with rays and facets |
| 5 Crimson | 5: `#FF2A3C` `#FF7A1F` `#FFD04A` `#FF6A5A` `#FF3D8B` | Molten cracks, flows faster | 6 px | Rays, glowing cracks and sparks |

- The first colour is the tier's main colour. Gradients are for the item UI only: a machine's glow stays one colour.
- Show an item's picture with `TierPicture`, and give anything else in tier colours the class `tier-fill`. Both follow the tier
  class on a parent, so new items get the right design by themselves.
- Only the selected item's design moves (`UIMotion.Flow`). Grids stand still.
- To change a design, edit `Tools/UI/make_tier_textures.py` and run it. The variables are at the top of `Items.uss`.

## 8. Sound

- **Music:** D minor. The menu song (72 bpm, slow and heavy) and the gameplay song (92 bpm, light and steady) are
  arrangements of one theme: soft horns, bells, plucked strings, low drums, a distant anvil. Both loop without a gap.
  "Embers of the Morning" (100.4 bpm) is the developer's own song with its own melody: bowed strings alone, then the forge joins in layer by layer.
  "Horns of God" is the developer's recording. "Cinder Waltz" (112 bpm, 3/4) is a small dance for music box, strings and the forge.
- **Effects:** iron, stone and hammers. Short and weighty. Anything with a pitch uses notes of D minor, to fit the music.
- **The hall** sounds from where things are: fire, pouring metal, steam, bellows, the winch of the hammer, a chain now and then. Quiet, and always below the machines nearby.
- One sound per action. A button that buys something plays the buying sound, not also a click.
- Good news rises in pitch, errors fall. Sounds that repeat all the time (ore, footsteps) are quiet and vary slightly.
- Set loudness in `Tools/Audio/make_audio.py`, never in code. Music and effects each have a volume setting.

## 9. Making a new model

Items: add the shape to `Tools/Blender/item_shapes.py` (tier 1) or `tier_shapes.py` (higher tiers), with parts from `shape_parts.py`, then run `make_item_models.py` and `render_item_icons.py`.
Put parts that move inside `with moving("press"):`, see `shape_parts.py` for the kinds. They get no collider, so never make a wall or a floor of them.
An upgrader needs one `upgrade_beam` and a place in `UPGRADERS`, or the export stops.
Set the environment variable `ONLY` to item names to skip the rest. A mine's `oreOutput` must match its nozzle.
Turn on Read/Write for the imported model, because placed items build their collider from it.

1. Script it in `Tools/Blender/`, importing `forge_style.py` for blocks, the flicker check and export.
2. Export FBX to `Assets/Art/Models/`. Front faces Blender -Y, which becomes Unity +Z.
3. Remap its slots to the shared materials.
4. Check it in the Game view beside the player.

**Checklist:** dark body? one glow colour? readable silhouette? built from parts with sharp edges? no flicker? fits whole cells? shared materials only?
