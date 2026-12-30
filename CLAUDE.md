# Tears Of The Forge

Unity 6000.4 URP game: a forge-themed factory builder. Uses the new Input System only.

## Style (required)

Follow the style guide for ALL visual work: models, materials, lighting, VFX, UI and maps.
If a request conflicts with it, say so and ask. When the user approves a style change, update the guide.

@Docs/STYLE_GUIDE.md

## Layout

- `Assets/Scenes/MainMenu.unity`: start scene. `Assets/Scenes/Forge.unity`: gameplay scene
- `Assets/UI/`: menus, shared styles, saved settings (`GameSettings`)
- `Assets/Art/`: models, shared materials, textures, shaders
- `Assets/Scripts/`: gameplay code. `Saves/` holds the save slots and game modes
- `Assets/Art/Models/Hall/`: the giant's forge around the baseplate, made by `Tools/Blender/make_forge_hall.py`
- `Assets/Resources/Audio/`: generated music and sound effects. `Tools/Audio/`: the script that makes them
- `Tools/UI/make_effect_textures.py`: makes the textures of belts, smoke and the menu's dark side
- `Assets/Art/Prefabs/Forge Hall.prefab`: the hall with its lights and effects, used by both scenes. Change the prefab, not one scene
- `Tools/UI/make_tier_textures.py`: makes the gradient designs of the item tiers and the letters above ore in `Assets/UI/Tiers/`
- `Tools/Blender/`: model scripts. Items are built from sharp-edged parts (`shape_parts.py`). The export stops if two parts would flicker. Run: `blender --background --factory-startup --python Tools/Blender/<script>.py`
- `CHANGELOG.md`: what changed, written for players. Add new things on top, under Unreleased, until they get a version

## World

- **Hall:** `Forge Hall` in the Forge scene. Floor, walls and roof collide as plain boxes (`Bounds`), props with their mesh.
  `ForgeHall` moves the steps and pylon stones when the baseplate grows. The floor is at y -1.2, the buildable surface at 0.
- **Living hall:** `ForgeLife` moves the hammer, gears, bellows and chains, flickers the lights and lets steam escape. It finds the parts by their
  names in `ForgeHall.fbx`. `ForgeLife.SetCold` (0 burning, 1 dead) also drives the shaders of fire and molten metal (`ForgeFire.hlsl`).
  World Effects in the Performance tab turns off the light shafts, dust and most embers.
- **Snow outside:** `Snowscape` (one mesh with vertex colours, made by `Tools/Blender/make_snowscape.py`) and `Snowfall` (one mesh that its shader moves) are in the
  hall prefab: two draw calls, no shadows, no colliders. The camera sees 500 m, so nothing may stand further than 375 m from the middle. World Effects turns off the snowfall only.
- **Hall sounds:** `ForgeLife` plays them with `GameAudio.PlayInHall`, and its `Loops` (fire, molten metal) are in `Assets/Resources/Audio/Hall`, made from
  `LOOPS` in `make_audio.py`. A new solid part of `ForgeHall.fbx` needs a Mesh Collider in the prefab.
- **Machines:** `MachineMotion` moves the parts named `move_<kind>` and shows sparks and puffs. A beam only flashes on a fail. It only looks: `OreFlow` calls `Work`
  when a machine does its job. `BeltSurface` runs the treads, one material per belt speed. A moving part never has a collider.
- **Intro:** `ForgeIntro` plays when `PlayerData.IsNewGame`, with the menus and controls off, so no play time counts. Its times match the bars of
  `intro_theme` in `make_audio.py`: change both together. The camera shots are on the component. To see it again: start a new slot.
- **Main menu:** `MenuBackdrop` drifts the camera and moves the automaton. Continue opens `SaveSlots.MostRecent`.
- **Day and night:** `DayNightCycle` on the Sun. The length is a setting in the Game tab (`GameSettings.DayLength`). For testing, set
  Minutes Per Day on the component (0 = use the setting) or `TimeOfDay` from code. The time is not saved.
- The sun must not light the roof from the inside: the roof is on rendering layer 2, which the sun only uses for shadows.
- **Overhang layer (6):** `ItemColliders` cuts a model along the edge of its cells. What sticks out goes on this layer: the cursor
  finds it, but the player and camera pass through. It works by itself for new items. Exclude the layer from other checks for solid things.
- **In the background** the game keeps running (Run In Background). `FactoryControls.OnApplicationFocus` drops a dragged row or
  selection when the window loses focus, and ignores the click that brings it back.

## Items and progress

- **Add an item:** Create > Forge > Item in `Assets/Resources/Items`. All three screens pick it up; no code needed. Never change an item's `id`.
- **Economy:** tiers 1 to 4 carry a player from $1K to $1Qn (1e18), where Reforge will come (not built yet). Tier 5 (Crimson) has
  no items yet: it is meant for after Reforge. The first Reforge should take
  about 30 minutes: the simulated perfect player needs 30 on Easy, 35 on Medium and 39 on Hard, and real players are slower. After changing prices or stats, run `py Tools/Economy/simulate.py`: it plays through
  the shop and prints when each item is bought. Keep its `PLATES` equal to the baseplate prices in the Forge scene.
- **Upgraders need a Use Limit** (not Stepped ones): how many of one kind count for the same ore. Without it, a row of cheap upgraders beats the whole
  shop. Processors have a Sell Multiplier. Both show by themselves as stat lines in the Shop, Inventory and Index
  (`ItemText.Stats`), so keep numbers and effects out of the description: it says what the item looks like.
- **Kinds of upgraders** (`Upgrade Kind` on the item): Multiplier in every tier, Additive (adds Added Value once) in tiers 1 and 3, Stepped
  (adds it on every pass, up to Value Cap) in tiers 2 and 4. Adding before multiplying pays most, and `simulate.py` assumes that.
- **Beams:** the model's part named `beam` is an upgrader's beam, `scan` is the line of a gate or sender. `PlacedItem.IsSensed` measures
  them and `OreFlow.Notice` runs the machine once per pass. They have no colliders. Never upgrade ore in any other way.
- **An upgrader that can do nothing** (use limit or value cap reached) calls `MachineMotion.Reject`: its beam stutters and `Sound.Reject` plays.
- **Belt direction:** `belt()` in `shape_parts.py` gives every belt its `lip`, and gates have a `side_...` lip for each side.
  `Factory.UpdateNeighbours` hides a lip while anything stands in front of it. `PlacedItem.IsIntangible`
  lists the parts without colliders. `PlacementPreview` adds the running bands to any item with a Conveyor Speed.
- **Belt speed** depends only on the tier, for conveyors, gates and upgraders alike: 2, 4, 8, 16 and 32 m/s for tiers 1 to 5. Give a new item with a belt the
  speed of its tier. Ore moves at most `MaxStepTime` at once, so fast ore can't skip a corner or gate.
- **Processors** sell ore in the middle, on their 2 x 2 `sell_pad`. Ore that lands anywhere else on one slides there first (`OreFlow.MoveToPad`).
- **Special conveyors** (`Conveyor Kind`): Reversible, Sender, Receiver, CountGate, SortingGate. What the player chose for one is in its
  `PlacedRecord`, where 0 or empty means the default. Change it with `Factory.Change` or `Factory.Reverse`, and add its row to
  `PlacedItemOptions`. Picking an item up forgets its choices, moving it doesn't.
- **Teleporters:** receivers of one colour take turns. A sender without a receiver works as a plain belt. Add colours at the end of `Channels.All`.
- **Gate choices are typed:** `PlacedItemOptions.AddField` reads the text (`ItemText.TryParseMoney` for money such as 2.5T). Enter or leaving the field
  applies it, Escape drops it, a gamepad steps with left and right. Only colors are buttons. Hotkeys pause while `PlacedItemMenu.IsTyping`.
- **Ore tags:** `Ore.Tags` holds names such as "Burning". No item gives any yet. Fill in `Ore Tags` on a mine or upgrader and sorting gates
  list the tag by themselves. Meant for the items that come with Reforge.
- **Value text:** `OreValues` draws the text of all ore as one mesh. The letters are `Assets/UI/Tiers/OreText.png`, made by
  `make_tier_textures.py`. Its layout is in both files. Turn it off or change its size in the Game tab.
- **Mobility items** (`Mobility Kind` and `Mobility Power` on the item) only work on the player: `PlayerMovement.UseGadget` looks up the item in the cell under the
  player. Gadgets throw, push, lift or teleport. Infusers change speed or jump for good (`PlayerData.TryInfuse`, saved in the slot): they set the multiplier, never stack,
  and the Stillness Infuser takes it away. Ore can't pass a mobility item. Test one by walking onto it, not only by dropping the player on it.
- **Ore look:** each mine's `Ore Body`, `Ore Studs` (materials) and `Ore Sparks` are on the item asset. Left empty, `OreLook` takes the
  largest dark and glowing materials of the model, so a new mine works without them. All ore shares `Ore.fbx` (`ONLY=ore` with
  `make_item_models.py`) and one particle system with a fixed maximum. Upgraders don't change how ore looks.
- **MPU** (`ItemDefinition.Mpu`) is computed from the multiplier and footprint. Never store it.
- **Index text size** (`GameSettings.IndexTextSize`) is in the Index and the Game tab. Its sizes are the `--index-` variables in `Items.uss`; use those for new text there.
- The Index's related items are a guess (same tag, then same tier). There is no data yet about upgrading or crafting items.
- `PlayerData` holds money, inventory, discovery and baseplate level of the slot being played. Machines should call `PlayerData.Earn`.
- `SaveSlots` keeps up to 10 slots, one JSON file each in `Application.persistentDataPath/Saves`. The field names in
  `SaveData` are the file format: add fields freely, never rename them. Settings and controls are global, in PlayerPrefs.
- `Difficulty` lists the game modes (Easy, Medium, Hard, Creative) and their multipliers. A slot's mode never changes. For a new
  difference, add a property there and read `PlayerData.Difficulty`.
- **Creative** is a game mode with endless money and items (`PlayerData.IsCreative`). Nothing is bought, sold or earned, and the save
  keeps only what is placed. Show counts with `ItemText.Count` and money with `ItemText.Money`, so both show as ∞.
- **Large numbers:** `ItemText.Money` writes suffixes or scientific notation (`GameSettings.NumberFormat`). Never format money yourself. A new letter
  must also be in the alphabet of `make_tier_textures.py`.
- **Prices:** show and charge `PlayerData.GetPrice(item)`, never `BasePrice`. Baseplate prices don't depend on the mode.
- **No softlocks:** items with Always Owned ticked (Ore Mine, Small Furnace) are given free if missing, and the last one
  can't be sold. Keep it on for at least one mine and one processor that work side by side.
- `GameScreens` opens the Inventory (left side), Shop (right side) and Index (whole screen), and raises `PlaceRequested`.
  The Inventory and Shop can be open together; Escape closes popped-out filters first, then both.
  `UIMotion.PrepareTyping` sets up every text field; hotkeys and walking pause while one has the focus.
  `ItemFilters` is the popout with Sort By, Category and Tiers in both. New items, tags and tiers show up in it by themselves.
- `FactoryControls` handles placing and the placed-item menu. `Factory` tracks what stands on which cells; change the
  factory only through its methods, so the world, the save and the inventory stay in step.
- **Undo and redo:** every change to the factory adds a `FactoryEdit` to its `FactoryHistory`, and `Factory.TryUndo` applies it backwards or again.
  A new method that changes the factory must add one too. Records stay the same objects, so later edits still find them. Buying isn't undone.
  The keys are rebindable; Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z always work.
- `PlacingTips` shows the keys while placing or moving (can be turned off in the Game tab). The hint at the bottom only has the name and the problem.
- **Double-click** on a placed item moves it (`GameSettings.DoubleClickMove`): the first click opens its menu, a quick second one chooses Move.
  When a menu opens or closes, `WasPressedThisFrame` can report the same press again: set `ignoreSelect` in `FactoryControls` there.
- After moving one item, placing goes on with more of the same from the inventory, until none are left or the player cancels.
- `HitboxHighlight` shows the box around the item under the cursor. Only `FactoryControls` shows and hides it.
- Holding Select and dragging selects many placed items (`ItemSelection`) or places a row of new ones, locked to one axis
  (`ItemPlacer`). Both can be turned off in the Game tab of the settings (`GameSettings.Game`; add new gameplay options there).
  Wrap many changes to the save in `PlayerData.Batch`, so the file is written once.
- Holding Select More (Left Ctrl) in the world or an open item menu gathers a selection: clicks add and remove items, a drag adds a box, and
  the menu opens when it is released. Turning the camera closes the menu for a moment and keeps the selection. All of it is in `FactoryControls`.
- `OreFlow` runs the factory by item tag: mines drop ore, belts carry it, upgraders multiply its value, processors sell it.
  It moves ore in code, not physics. Ore has momentum: `BeltMotion` bends its velocity toward the belt's, and carries
  the player by the same rule. Ore that touches the baseplate is lost. Never set ore velocity or position to match a belt directly. Machine stats are on the item asset.
- `GameAudio` plays everything: `Play(Sound.X)` for the interface and player, `PlayAt(Sound.X, position)` for machines.
  Buttons click by themselves. To add a sound: add it to `SFX` in `Tools/Audio/make_audio.py`, run
  `py Tools/Audio/make_audio.py <Name>`, and add the same name to the `Sound` enum.
- **Songs:** the factory plays the `Songs` of `GameAudio` in a random order: each once before one comes back. `SongPopup` names a new song in the corner. To add one: add it to `songs` in `make_audio.py` (or put a finished recording at -21 LUFS
  in `Audio/Music`, like `HornsOfGod`), and its clip and title to `Songs`. The pause menu shows the title (`GameAudio.SongTitle`).
- Beside the Inventory and Shop the player can walk and look around (`InputMode.BesideMenu`), except while typing. A look drag
  must start beside the panels. `GameSettings.MenuKeys` can give the movement keys to the menu cursor instead of walking.
  The menu of a placed item works the same for walking, but turning the camera closes it for a moment. Only the Index stops the player.
- **Mouse look:** `GameSettings.Controls` holds the rows above the keys: sensitivity, Keep Cursor in Place (`PlayerCamera.HoldCursor` puts the cursor
  back every frame, it is never locked) and Movement Keys in Menus.
- `GameScreens.ShowInIndex(item, onBack)` opens the Index on one item and runs `onBack` when it closes. Used by right-clicking an
  Inventory card, the Shop's button and Item Index (G) in the placed-item menu. Swap Direction (T) is in the same menu.
- `GameControls` holds the rebindable controls and saves them. To make an action rebindable, add it to the list there.
- `PauseMenu` owns Escape: placed-item menu or selection, then a dragged row, then placement, then an open screen, then pause. Extend that order; never add another Escape handler.
- Camera: hold right mouse (rebindable) to look. The cursor is never hidden or locked.
- Prices, speeds, ore values, starting money, baseplate prices and the sell price (`PlayerData.SellFraction`, 50%) are placeholders until balancing.
- To start over while testing: right-click the Game Screens component in Play mode > Reset Saved Progress. It restarts only the slot being played.
