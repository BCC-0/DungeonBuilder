# Builder

Builder Mode is used to make dungeons. The player places objects, edits their properties, tests the dungeon and saves it.

## Layers

The builder edits two layers:
- Background: tiles and walls.
- Foreground: entities.

Only one layer is edited at a time. Walls are entities on the Background layer, next to tiles.

## Actions

- Place: put a tile, wall or entity in the dungeon.
- Delete: remove a placed object.
- Copy/paste: copy placed objects and paste them in another place.
- Selection: select objects to edit them together. Objects of the same type can be edited at the same time.
- Pick: select an existing object to place more of it.
- Inspect: read the properties of an object.
- Undo / Redo: step back or forward through actions.
- Test dungeon: play the dungeon in Crawler mode.
- Save and load: save a dungeon, load it later and add existing maps.
- Shortcuts: keys for common actions.

## Grid

- The builder shows a grid over the map cells.
- The middle lines at x = 0 and y = 0 use a different colour.

## Property rules

Each placed object has adjustable properties. Properties have a name and a description. The builder shows the properties in a fixed order. On an enemy the order is Name, head, drops, health, speed and range.

Property kinds:
- MUST SET: the player must set this property before playtest or save.
- COULD SET: optional. If the property is not set, the behavior does nothing.
- Reference: links to another object in the dungeon. The builder enters select mode to pick the object.
    - Shared: the referenced object still exists, and other objects can also reference it.
    - Consuming: the referenced object is consumed and can only be referenced by one object.
    - Min and max references: the number of links a reference needs. See [Values.md](Values.md) for the default.
    - Reference button: shows a shared sprite or a consumed sprite on its mode indicator. Set both sprites on the ReferenceButton script.
- Variable: a number, text or enum value chosen by the player.
    - Range: the minimum and maximum from the SaveField or RuntimeEditable attribute.
    - Default: the value the object has when it is placed in a dungeon.
- Runtime-editable item values: item values such as attack speed, damage, knockback, potion duration and potion level can be changed for each placed item.

## Playtest check

- The MinReferences check runs before a playtest starts.
- Every MUST SET reference must have its minimum number of links. If not, the playtest does not start.

## Saving

- A dungeon save stores the placed tiles, walls and entities with their edited values.
- References between entities are stored with the save.
- See [Values.md](Values.md) for ranges, minimums, maximums and defaults.
