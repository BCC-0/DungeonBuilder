# Mechanics

## Connections

Connections link an input to another object.

- Switches
- Buttons
- Pressure plates
- Targets
- Keys/doors: see Keys and doors below.
- Items with their own components

### Interaction

- The player interacts with the object in the cell in front.
- On keyboard, the interact key is Space. On touch, double tap interacts.
- A switch, a button and a locked unlockable door that needs a key can be interacted with.
- A switch and a button are always ready to interact with. A locked door is ready when the player carries a key.
- The object in front is highlighted while it is ready to interact with.
- Interacting with a locked door uses a key like the key tool does: it unlocks the door and consumes the key.

### Puzzle elements

- Every puzzle element has a triggered objects list. The references are shared: one object can be triggered by several elements, and the list can be empty.
- An element sends on and off to its triggered objects. A triggerable entity counts its active sources and is triggered while at least one source is on.
- A triggered unlockable opens. When no source triggers it anymore, an unlockable that was opened by a puzzle element closes again. A door opened with a key stays open.
- Switch: flips between on and off when the player interacts with it. It triggers while it is on.
- Button: the player presses it by interacting. It stays pressed and triggers for the press duration. A duration of 0 stays pressed forever. Pressing it again restarts the timer.
- Pressure plate: triggers while the rigidbody of an entity is on it. Projectiles do not trigger it. When nothing is on it, it removes the trigger.
- Target: triggers when it takes damage from the player or an enemy. It stays triggered for the trigger duration. A duration of 0 stays triggered forever. New damage restarts the timer.

### Keys and doors

- An unlockable is an object that a key or a puzzle element can unlock. Doors are unlockables.
- Every unlockable has a Needs Key property. When it is on, a key can unlock the object. When it is off, only puzzle elements can unlock it.
- An unlockable that needs a key shows its locked sprite until it is unlocked.
- A door is an entity placed like a wall prefab. It does not connect to walls and never changes its orientation on its own.
- Every door has an Orientation property: Up, Right, Down or Left. See [Values.md](Values.md) for the default.
- Every door has 4 closed orientation sprites, 4 locked orientation sprites and 4 optional open orientation sprites. When the open sprites are empty, an open door keeps its closed sprite for that orientation.
- Every door blocks movement and sight.
- A key is a tool. Using a key while facing an unlockable that needs a key unlocks the object. Any simple key unlocks any unlockable that needs a key. The key is consumed when it unlocks an object.
- An unlockable that does not need a key ignores the key. Puzzle elements choose unlockables as their triggered objects and unlock them. Puzzle elements hold the references, so one unlockable can be triggered by several puzzle elements.
- A door opened with a key lets the player pass and stays open. A door opened by a puzzle element closes again when its trigger ends. Enemies and items can never pass through a door, also when it is open.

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
