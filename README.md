# Tears Of The Forge

A factory builder set on the workshop floor of a giant. You play a small automaton, mine ore, carry it on belts, raise its value with
machines and sell it, until your first few blocks have grown into towering monoliths.

This project is made with an AI assistant, this project will never be sold for monetary gain and is simply used as a learning device and for fun, all music, concepts and balancing are done by a human and everything is tested.

![The main menu, with the burning forge behind it](Docs/Screenshots/main-menu.jpg)

Made with Unity 6 and the Universal Render Pipeline. The game is in development, and its numbers are still being balanced.

## Features

- **59 items in four tiers**, from Ember to Arcane: mines, conveyors, upgraders, processors, decorations and mobility items.
- **Upgraders with beams.** Ore gains value only when it touches one. Some multiply, some add once, some add a little on every pass.
- **Belts with momentum.** Ore and the player swing around corners instead of snapping to them.
- **Gates and teleporters** that split ore by count, value or tag, or send it across the factory.
- **Mobility items** that throw, push and lift you, and infusers that make you faster or let you jump higher for good.
- **A living forge** with fire, molten metal, a power hammer, day and night, and snow outside the windows.
- **Four ways to play:** Easy, Medium, Hard, and Creative with endless money and items. Up to 10 save slots.
- **Made for building:** undo and redo, selecting many items at once, placing whole rows and double-clicking to move.
- Works with mouse and keyboard, with gamepad support for almost everything, and the controls can be changed in the settings.

| The forge | The shop |

## How to play

1. Place your **Ore Mine** and **Small Furnace**, and join them with conveyors from the Shop.
2. Put **upgraders** on the way, so every ore is worth more when it reaches the furnace. Most kinds only count a few times for the same ore,
   so mix different ones.
3. Buy better machines and a **larger baseplate**, and work your way up through the tiers.

### Default controls

| Action | Mouse and keyboard | Gamepad |
|---|---|---|
| Walk | W A S D | Left stick |
| Sprint | Left Shift | Press left stick |
| Jump | Space | South button |
| Look | Hold right mouse button | Right stick |
| Select or place | Left mouse button | West button |
| Select more items | Hold Left Ctrl | Left trigger |
| Rotate | R | Right shoulder |
| Cancel | Right mouse button | East button |
| Inventory / Shop / Index | I / B / N | D-pad up / D-pad down / Select |
| Undo / Redo | U / Y, or Ctrl+Z / Ctrl+Y | D-pad left / D-pad right |
| Pause | Escape | — |

## Open the project

You need **Unity 6000.4.3f1**.

1. Clone the repository:
   ```
   git clone https://github.com/JAllen-Prof/Tears-Of-The-Forge.git
   ```
2. Add the folder in Unity Hub and open it. The first import takes a while.
3. Open `Assets/Scenes/MainMenu.unity` and press Play.

## Project layout

| Folder | What is in it |
|---|---|
| `Assets/Scripts/` | Gameplay code: the factory, ore, player, saves and audio |
| `Assets/UI/` | Menus, in-game screens and settings, made with UI Toolkit |
| `Assets/Art/` | Models, materials, textures and shaders |
| `Assets/Resources/Items/` | One asset for each item, with its stats and price |
| `Tools/` | The scripts that make the models, icons, textures and sound |
| `Docs/` | The style guide and pictures |

**To add an item,** choose Create > Forge > Item in `Assets/Resources/Items`. The Shop, Inventory and Index pick it up without new code.

## Tools

The models and nearly all of the audio are made by scripts, so they can be changed and made again. You only need these tools to change
the assets, not to run the game. The Python scripts need `numpy`, `scipy` and `Pillow`, and the models need Blender (made with 5.3).

| Command | What it does |
|---|---|
| `blender --background --factory-startup --python Tools/Blender/make_item_models.py` | Exports the item models |
| `blender --background --factory-startup --python Tools/Blender/render_item_icons.py` | Renders the shop icons |
| `blender --background --factory-startup --python Tools/Blender/make_forge_hall.py` | Exports the giant's forge |
| `blender --background --factory-startup --python Tools/Blender/make_snowscape.py` | Exports the snowy land outside |
| `py Tools/Audio/make_audio.py` | Makes the music and sound effects. Add names to make only those |
| `py Tools/UI/make_tier_textures.py` | Makes the designs of the item tiers |
| `py Tools/Economy/simulate.py` | Plays through the shop and shows how long the progression takes |

## More to read

- [Changelog](CHANGELOG.md)
- [Style guide](Docs/STYLE_GUIDE.md): how models, lighting, UI and sound should look and feel
- [CLAUDE.md](CLAUDE.md): detailed notes on how the systems work

## License

[MIT](LICENSE). The instruments in `Tools/Audio/roblox_reels` come from the roblox-reels plugin, under
[its own MIT license](Tools/Audio/roblox_reels/LICENSE).
