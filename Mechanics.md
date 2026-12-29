# Mechanics

## Connections

Connections link an input to another object.

- Switches
- Buttons
- Pressure plates
- Targets
- Keys/doors: see Keys and doors below.
- Items with their own components

### Keys and doors

- A door is an entity placed like a wall prefab. It does not connect to walls and never changes its orientation on its own.
- Every door has an Orientation property: Up, Right, Down or Left. See [Values.md](Values.md) for the default.
- Every door has a Needs Key property.
- Every door blocks movement and sight.
- A key is a tool. Using a key while facing a door that needs a key opens the door. Any simple key opens any simple door. The key is consumed when it opens a door.
- A door that does not need a key ignores the key. Puzzle elements choose doors as their triggered objects and open them. Puzzle elements hold the references, so one door can be triggered by several puzzle elements.
- An open door lets the player pass and stays open. Enemies and items can never pass through a door, also when it is open.

## Traps

- Pits
- Spikes
- Lava

## Enemy placement

- Only place enemy: the enemy stays dead after the player kills it.
- Enemy spawner: the enemy comes back when the player enters the room again.
- Timed enemy spawner: the enemy spawns again after a set number of seconds.

## Win condition

- The player wins a dungeon by reaching the WinBook.
- If the player has no health left, the dungeon ends.

## Logic and properties

The builder property rules are in [Builder.md](Builder.md).
