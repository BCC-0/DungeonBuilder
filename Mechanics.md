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
- A switch, a button and a locked unlockable (door or chest) that needs a key can be interacted with.
- A switch and a button are always ready to interact with. A locked door is ready when the player carries a key.
- The object in front is highlighted while it is ready to interact with.
- Interacting with a locked door or chest uses a key like the key tool does: it unlocks the object and consumes the key.

### Puzzle elements

- Every puzzle element has a triggered objects list. The references are shared: one object can be triggered by several elements, and the list can be empty.
- An element sends on and off to its triggered objects. A triggerable entity counts its active sources and is triggered while at least one source is on.
- A triggered unlockable opens. When no source triggers it anymore, an unlockable that was opened by a puzzle element closes again. A door opened with a key stays open.
- Switch: flips between on and off when the player interacts with it. It triggers while it is on.
- Button: the player presses it by interacting. It stays pressed and triggers for the press duration. A duration of 0 stays pressed forever. Pressing it again restarts the timer.
- Pressure plate: triggers while the rigidbody of an entity is on it. Projectiles do not trigger it. When nothing is on it, it removes the trigger.
- Target: triggers when it takes damage from the player or an enemy. It stays triggered for the trigger duration. A duration of 0 stays triggered forever. New damage restarts the timer.

### Keys and doors

- An unlockable is an object that a key or a puzzle element can unlock. Doors and chests are unlockables.
- Every unlockable has a Needs Key property. When it is on, a key can unlock the object. When it is off, only puzzle elements can unlock it.
- An unlockable that needs a key shows its locked sprite until it is unlocked.
- A door is an entity placed like a wall prefab. It does not connect to walls and never changes its orientation on its own.
- Every door has an Orientation property: Up, Right, Down or Left. See [Values.md](Values.md) for the default.
- Every door has 4 closed orientation sprites, 4 locked orientation sprites and 4 optional open orientation sprites. When the open sprites are empty, an open door keeps its closed sprite for that orientation.
- A closed door blocks movement and sight.
- A key is a tool. Using a key while facing an unlockable that needs a key unlocks the object. Any simple key unlocks any unlockable that needs a key. The key is consumed when it unlocks an object.
- An unlockable that does not need a key ignores the key. Puzzle elements choose unlockables as their triggered objects and unlock them. Puzzle elements hold the references, so one unlockable can be triggered by several puzzle elements.
- A door opened with a key lets the player and enemies pass and stays open. A door opened by a puzzle element closes again when its trigger ends. An open door does not block enemy sight. Items can never pass through a door, also when it is open.
- A chest is an unlockable placed like an entity. It has 4 sprites: no lock, lock, wired and open.
- A chest that needs a key shows the lock sprite and opens with a key.
- A chest that does not need a key shows the wired sprite while a puzzle element triggers it, and only that trigger opens it. When no puzzle element triggers it, it shows the no lock sprite and the player opens it by interacting.
- In the builder, a chest shows the lock sprite when it needs a key, the wired sprite when a puzzle element triggers it, and the no lock sprite otherwise.
- A chest drops its items the first time it opens. After that it shows the open sprite, cannot be closed and does nothing else.

## Traps

- Pits
- Spikes
- Lava

## Enemy placement

- Only place enemy: the enemy stays dead after the player kills it.
- Enemy spawner: the enemy comes back when the player enters the room again.
- Timed enemy spawner: the enemy spawns again after a set number of seconds.

## Combat

- An enemy that takes damage from the player detects the player for 5 seconds and turns to face the player. Each hit restarts the time.
- A chicken egg ignores a wall for its first 0.1 seconds when it moves away from it. An egg that moves into a wall, or is still in it after 0.1 seconds, breaks.
- A ram that is charging ends its charge and bounces back when it hits something or takes damage.

## Win condition

- The player wins a dungeon by reaching the WinBook.
- If the player has no health left, the dungeon ends.
- If the player is stuck inside a collision, they suffocate and lose 10% of their max health immediately and then every second.
- If the player is not standing on a tile, they fall to their death.
- Enemies also suffocate when stuck inside a collision and fall when they no longer touch a tile. A fallen enemy stops moving and shrinks until it disappears.

## Logic and properties

The builder property rules are in [Builder.md](Builder.md).
