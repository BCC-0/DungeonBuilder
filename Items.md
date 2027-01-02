# Items

Items are objects the player can find and use in Crawler mode. The player carries items in the inventory. One weapon and one tool can be equipped at the same time.

## Item types

- Weapon: used to attack enemies. Each theme has 3 weapons. See [Weapons.md](Weapons.md).
- Tool: used for tool actions, such as farming. Each theme has 3 tools. See [Tools.md](Tools.md).
- Consumable: used immediately when it is picked up. Potions are consumables. See [StatusEffects.md](StatusEffects.md).
- Key: a tool that unlocks objects that need a key. See [Mechanics.md](Mechanics.md).

A seed is an item that can hold any SaveableEntity. See [Tools.md](Tools.md).

## Item classes

- Item: the base class. It holds the item ID, description, prefab and item type. The item ID is the name of the item.
- EquippableItem: an item the player can equip. It has use animations.
- Weapon: an equippable item that deals damage and can attack. It has an attack speed, damage and knockback, and can apply status effects on hit.
- Tool: an equippable item the player uses to change the dungeon.
- KeyItem: the tool used to unlock objects that need a key. Any simple key unlocks any unlockable that needs a key, and the key is consumed when it unlocks one.
- ConsumableItem: an item that is consumed when it is used.
- PotionItem: a consumable that applies one status effect to the player. It has a duration, a level and an optional heal amount.

## Inventory rules

- Picked-up weapons and tools go into the player's inventory.
- Picked-up consumables are used immediately and are not stored in the inventory.
- A new weapon or tool is equipped automatically when its slot is empty.
- The player has one weapon slot and one tool slot.
- The hover info of an item object in the builder uses the name and the description of its item. The item ID is the only stored name, and the description field is the only stored description.
- The crawler inventory shows the name, the description and the builder-editable values of the equipped weapon or tool. Each value uses the same label and the same shown value as the builder.
- When the player picks up an item, the player plays a pickup animation and holds the item. The item sprite follows the placeholder in the animation. The last frame stays on screen for a set time, and the item sprite is shown during the animation and the hold.

## Drops

- Enemies can drop items when they die. See [Enemies.md](Enemies.md).
- Chests drop items the first time they open. See [Mechanics.md](Mechanics.md).
- A dropped item is an item object with its own item and runtime-editable values.

## Builder-editable item values

- Weapons have an attack speed, damage and knockback.
- Potions have a duration and a level.
- The ranges and defaults are in [Values.md](Values.md).

## Items so far

| Name | Type | Notes |
| --- | --- | --- |
| Pitchfork | Weapon (Farm) | Simple stab. Values are in [Values.md](Values.md). |
| Simple Key | Tool (Default) | Unlocks any unlockable that needs a key. Is consumed when it unlocks one. |
| Strength Potion | Consumable | Applies the Strength status effect. |
| Weakness Potion | Consumable | Applies the Weakness status effect. |
| Poison Potion | Consumable | Applies the Poison status effect. |
| Vulnerability Potion | Consumable | Applies the Vulnerability status effect. |
| Shield Potion | Consumable | Applies the Shield status effect. |
| Reflection Potion | Consumable | Applies the Reflection status effect. |
| Attack Speed Up Potion | Consumable | Applies the Attack Speed Up status effect. |
| Attack Speed Down Potion | Consumable | Applies the Attack Speed Down status effect. |
| Movement Speed Up Potion | Consumable | Applies the Movement Speed Up status effect. |
| Movement Speed Down Potion | Consumable | Applies the Movement Speed Down status effect. |
| Root Potion | Consumable | Applies the Root status effect. |
| Stun Potion | Consumable | Applies the Stun status effect. |
| Fear Potion | Consumable | Applies the Fear status effect. |
| Confusion Potion | Consumable | Applies the Confusion status effect. |
| Blind Potion | Consumable | Applies the Blind status effect. |
| Silence Potion | Consumable | Applies the Silence status effect. |
| Alert Potion | Consumable | Applies the Alert status effect. |

The builder can change the duration and the level of a placed potion. Current potion values and defaults are in [Values.md](Values.md).
