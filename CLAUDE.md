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
- `Tools/UI/make_tier_textures.py`: makes the gradient designs of the item tiers and the letters above ore in `Assets/UI/Tiers/`
- `Tools/Blender/`: model scripts. Items are built from sharp-edged parts (`shape_parts.py`). The export stops if two parts would flicker. Run: `blender --background --factory-startup --python Tools/Blender/<script>.py`

## World

- **Hall:** `Forge Hall` in the Forge scene. Floor, walls and roof collide as plain boxes (`Bounds`), props with their mesh.
  `ForgeHall` moves the steps and pylon stones when the baseplate grows. The floor is at y -1.2, the buildable surface at 0.
- **Day and night:** `DayNightCycle` on the Sun. The length is a setting in the Game tab (`GameSettings.DayLength`). For testing, set
  Minutes Per Day on the component (0 = use the setting) or `TimeOfDay` from code. The time is not saved.
- The sun must not light the roof from the inside: the roof is on rendering layer 2, which the sun only uses for shadows.
- **Overhang layer (6):** `ItemColliders` cuts a model along the edge of its cells. What sticks out goes on this layer: the cursor
  finds it, but the player and camera pass through. It works by itself for new items. Exclude the layer from other checks for solid things.
- **In the background** the game keeps running (Run In Background). `FactoryControls.OnApplicationFocus` drops a dragged row or
  selection when the window loses focus, and ignores the click that brings it back.

## Items and progress

- **Add an item:** Create > Forge > Item in `Assets/Resources/Items`. All three screens pick it up; no code needed. Never change an item's `id`.
- **Economy:** tiers 1 to 4 carry a player from $1K to about $1T, where Reforge will come (not built yet). Tier 5 (Crimson) has
  no items yet: it is meant for after Reforge. The first Reforge should take a real
  player at most about 1.5 hours; the simulated perfect player needs 40 to 56 minutes. After changing prices or stats, run `py Tools/Economy/simulate.py`: it plays through
  the shop and prints when each item is bought. Keep its `PLATES` equal to the baseplate prices in the Forge scene.
- **Upgraders need a Use Limit** (not Stepped ones): how many of one kind count for the same ore. Without it, a row of cheap upgraders beats the whole
  shop. Processors have a Sell Multiplier. Both show by themselves as stat lines in the Shop, Inventory and Index
  (`ItemText.Stats`), so keep numbers and effects out of the description: it says what the item looks like.
- **Kinds of upgraders** (`Upgrade Kind` on the item): Multiplier in every tier, Additive (adds Added Value once) in tiers 1 and 3, Stepped
  (adds it on every pass, up to Value Cap) in tiers 2 and 4. Adding before multiplying pays most, and `simulate.py` assumes that.
- **Beams:** the model's part named `beam` is an upgrader's beam, `scan` is the line of a gate or sender. `PlacedItem.IsSensed` measures
  them and `OreFlow.Notice` runs the machine once per pass. They have no colliders. Never upgrade ore in any other way.
- **Belt direction:** `belt()` in `shape_parts.py` gives every belt its `lip`, and gates have a `side_...` lip for each side.
  `Factory.UpdateNeighbours` hides a lip while anything stands in front of it. `PlacedItem.IsIntangible`
  lists the parts without colliders. `PlacementPreview` adds the running bands to any item with a Conveyor Speed.
- **Processors** sell ore in the middle, on their 2 x 2 `sell_pad`. Ore that lands anywhere else on one slides there first (`OreFlow.MoveToPad`).
- **Special conveyors** (`Conveyor Kind`): Reversible, Sender, Receiver, CountGate, SortingGate. What the player chose for one is in its
  `PlacedRecord`, where 0 or empty means the default. Change it with `Factory.Change` or `Factory.Reverse`, and add its row to
  `PlacedItemOptions`. Picking an item up forgets its choices, moving it doesn't.
- **Teleporters:** receivers of one colour take turns. A sender without a receiver works as a plain belt. Add colours at the end of `Channels.All`.
- **Ore tags:** `Ore.Tags` holds names such as "Burning". No item gives any yet. Fill in `Ore Tags` on a mine or upgrader and sorting gates
  list the tag by themselves. Meant for the items that come with Reforge.
- **Value text:** `OreValues` draws the text of all ore as one mesh. The letters are `Assets/UI/Tiers/OreText.png`, made by
  `make_tier_textures.py`. Its layout is in both files. It can be turned off in the Game tab.
- **Ore look:** each mine's `Ore Body`, `Ore Studs` (materials) and `Ore Sparks` are on the item asset. Left empty, `OreLook` takes the
  largest dark and glowing materials of the model, so a new mine works without them. All ore shares `Ore.fbx` (`ONLY=ore` with
  `make_item_models.py`) and one particle system with a fixed maximum. Upgraders don't change how ore looks.
- **MPU** (`ItemDefinition.Mpu`) is computed from the multiplier and footprint. Never store it.
- The Index's related items are a guess (same tag, then same tier). There is no data yet about upgrading or crafting items.
- `PlayerData` holds money, inventory, discovery and baseplate level of the slot being played. Machines should call `PlayerData.Earn`.
- `SaveSlots` keeps up to 10 slots, one JSON file each in `Application.persistentDataPath/Saves`. The field names in
  `SaveData` are the file format: add fields freely, never rename them. Settings and controls are global, in PlayerPrefs.
- `Difficulty` lists the game modes (Easy, Medium, Hard, Creative) and their multipliers. A slot's mode never changes. For a new
  difference, add a property there and read `PlayerData.Difficulty`.
- **Creative** is a game mode with endless money and items (`PlayerData.IsCreative`). Nothing is bought, sold or earned, and the save
  keeps only what is placed. Show counts with `ItemText.Count` and money with `ItemText.Money`, so both show as ∞.
- **Prices:** show and charge `PlayerData.GetPrice(item)`, never `BasePrice`. Baseplate prices don't depend on the mode.
- **No softlocks:** items with Always Owned ticked (Ore Mine, Small Furnace) are given free if missing, and the last one
  can't be sold. Keep it on for at least one mine and one processor that work side by side.
- `GameScreens` opens the Inventory (left side), Shop (right side) and Index (whole screen), and raises `PlaceRequested`.
  The Inventory and Shop can be open together; Escape closes popped-out filters first, then both.
  `UIMotion.PrepareTyping` sets up every text field; hotkeys and walking pause while one has the focus.
  `ItemFilters` is the popout with Sort By, Category and Tiers in both. New items, tags and tiers show up in it by themselves.
- `FactoryControls` handles placing and the placed-item menu. `Factory` tracks what stands on which cells; change the
  factory only through its methods, so the world, the save and the inventory stay in step.
- After moving one item, placing goes on with more of the same from the inventory, until none are left or the player cancels.
- `HitboxHighlight` shows the box around the item under the cursor. Only `FactoryControls` shows and hides it.
- Holding Select and dragging selects many placed items (`ItemSelection`) or places a row of new ones, locked to one axis
  (`ItemPlacer`). Both can be turned off in the Game tab of the settings (`GameSettings.Game`; add new gameplay options there).
  Wrap many changes to the save in `PlayerData.Batch`, so the file is written once.
- `OreFlow` runs the factory by item tag: mines drop ore, belts carry it, upgraders multiply its value, processors sell it.
  It moves ore in code, not physics. Ore has momentum: `BeltMotion` bends its velocity toward the belt's, and carries
  the player by the same rule. Ore that touches the baseplate is lost. Never set ore velocity or position to match a belt directly. Machine stats are on the item asset.
- `GameAudio` plays everything: `Play(Sound.X)` for the interface and player, `PlayAt(Sound.X, position)` for machines.
  Buttons click by themselves. To add a sound: add it to `SFX` in `Tools/Audio/make_audio.py`, run
  `py Tools/Audio/make_audio.py <Name>`, and add the same name to the `Sound` enum.
- Beside the Inventory and Shop the player can walk and look around (`InputMode.BesideMenu`), except while typing. A look drag
  must start beside the panels. `GameSettings.MenuKeys` can give the movement keys to the menu cursor instead of walking.
- `GameScreens.ShowInIndex(item, onBack)` opens the Index on one item and runs `onBack` when it closes. Used by right-clicking an
  Inventory card, the Shop's button and Item Index (G) in the placed-item menu. Swap Direction (T) is in the same menu.
- `GameControls` holds the rebindable controls and saves them. To make an action rebindable, add it to the list there.
- `PauseMenu` owns Escape: placed-item menu or selection, then a dragged row, then placement, then an open screen, then pause. Extend that order; never add another Escape handler.
- Camera: hold right mouse (rebindable) to look. The cursor is never hidden or locked.
- Prices, speeds, ore values, starting money, baseplate prices and the sell price (`PlayerData.SellFraction`, 50%) are placeholders until balancing.
- To start over while testing: right-click the Game Screens component in Play mode > Reset Saved Progress. It restarts only the slot being played.
