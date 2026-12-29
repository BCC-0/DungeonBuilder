# DungeonBuilder

DungeonBuilder is a dungeon building game. The player crawls dungeons, collects parts, builds new dungeons and tests them.

## Core Gameplay Loop

- Crawl a dungeon → Unlock parts → Build dungeons → Test/Play → Repeat
- Pros:
    - Solving puzzles made by someone else
    - Being creative with dungeons and animal mixes
    - Collecting all parts
    - 100% completing the set dungeons
- Cons:
    - Needs a smooth and fun dungeon building program
    - Needs consistent enemy design for the mixing idea

## What Makes Our Version Unique

- All enemies and bosses are mixes:
    - The head has its own attack against the player.
    - The body has its own movement type and speed.
- Light, simple humor and story without a background.

## Game Modes

### Builder Mode

- Place and edit tiles and walls on the Background layer.
- Place and edit entities on the Foreground layer.
- Edit the properties of each placed object.
- Copy, paste, delete and undo or redo actions.
- Save and load dungeons.
- Test a dungeon.

See [Builder.md](Builder.md) for the builder rules and property rules.

### Crawler Mode

- Walk through a dungeon and fight enemies.
- Equip one weapon and one tool.
- Use weapons, tools and consumables such as potions.
- Reach the WinBook to win the dungeon.
- If the player has no health left, the dungeon ends.

See [Items.md](Items.md), [Weapons.md](Weapons.md), [Tools.md](Tools.md) and [Enemies.md](Enemies.md).

## Layers

The builder edits two layers:
- Background: tiles and walls.
- Foreground: entities.

Only one layer is edited at a time. Walls are entities on the Background layer, next to tiles. See [Builder.md](Builder.md).

## Themes

The game has five themes, in this order:
1. Farm
2. Forest
3. Underwater
4. Icy caves
5. Desert

Each theme can have its own tiles, walls, weapons, tools and enemies. Each theme gets 3 weapons and 3 tools. See [Themes.md](Themes.md).

## Dungeon Components

- Tiles: the floor of each room. Tiles belong to tile sets. See [Tiles.md](Tiles.md).
- Walls: block movement and sight. See [Walls.md](Walls.md).
- Connections: switches, buttons, pressure plates, targets and keys/doors. See [Mechanics.md](Mechanics.md).
- Traps: pits, spikes and lava. See [Mechanics.md](Mechanics.md).
- Enemies: mixes of a head and a body. See [Enemies.md](Enemies.md).
- Weapons: 3 per theme. See [Weapons.md](Weapons.md).
- Tools: 3 per theme. See [Tools.md](Tools.md).
- Items: weapons, tools and consumables such as potions. See [Items.md](Items.md).
- Status effects: temporary changes to the player or an enemy, in levels I to V. See [StatusEffects.md](StatusEffects.md).
- Enemy placement: a placed enemy, an enemy spawner or a timed enemy spawner. See [Mechanics.md](Mechanics.md).
- Win condition: reach the WinBook to win the dungeon. See [Mechanics.md](Mechanics.md).

## Value Reference

All builder ranges, minimums, maximums, defaults and status effect values are in [Values.md](Values.md).

## Document Map

| File | What it explains |
| --- | --- |
| [Tiles.md](Tiles.md) | Tile rules, the default tile set, the Farm tile set, tile ideas and empty theme tables |
| [Walls.md](Walls.md) | Wall rules, the default walls, the Farm walls and empty theme tables |
| [Themes.md](Themes.md) | Theme order and the contents of each theme |
| [Enemies.md](Enemies.md) | Enemy mix rules and enemy heads and bodies per theme |
| [Weapons.md](Weapons.md) | 3 weapons per theme |
| [Tools.md](Tools.md) | 3 tools per theme |
| [Items.md](Items.md) | Item types, item rules and the item list |
| [StatusEffects.md](StatusEffects.md) | The 17 status effects, their levels and potions |
| [Builder.md](Builder.md) | Layers, builder actions and property rules |
| [Mechanics.md](Mechanics.md) | Connections, traps, enemy placement and win condition |
| [Values.md](Values.md) | Check table of all values: min, max, default and where they are used |
