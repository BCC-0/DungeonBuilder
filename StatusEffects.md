# Status Effects

Status effects are temporary changes to the player or an enemy. Every effect has a level from I to V, but some effects have only one level. Every effect has a potion item that applies it to the player.

## Rules

- An effect has a duration in seconds. A duration of 0 lasts until the effect is removed.
- An effect can stack up to a maximum number of stacks. When an effect is already active, a new application refreshes it and adds a stack up to the maximum.
- Multipliers multiply across all active effects. Damage reflection adds up and is capped at 1. A vision radius uses the smallest active radius.
- Durations, level values and default multipliers are in [Values.md](Values.md).

## Damage effects

| Name | What it does | Levels | Potion |
| --- | --- | --- | --- |
| Strength | Multiplies the damage dealt. | I to V | Strength Potion |
| Weakness | Lowers the damage dealt. | I to V | Weakness Potion |
| Poison | Deals damage over time. | I to V | Poison Potion |
| Vulnerability | Multiplies the damage taken. | I to V | Vulnerability Potion |
| Shield | Lowers the damage taken. | I to V | Shield Potion |
| Reflection | Reflects part of the damage taken back to the attacker. | I to V | Reflection Potion |

## Speed effects

| Name | What it does | Levels | Potion |
| --- | --- | --- | --- |
| Attack Speed Up | Lowers the time between attacks. | I to V | Attack Speed Up Potion |
| Attack Speed Down | Raises the time between attacks. | I to V | Attack Speed Down Potion |
| Movement Speed Up | Raises the movement speed. | I to V | Movement Speed Up Potion |
| Movement Speed Down | Lowers the movement speed. | I to V | Movement Speed Down Potion |

## Control effects

| Name | What it does | Levels | Potion |
| --- | --- | --- | --- |
| Root | Prevents movement. | I | Root Potion |
| Stun | Prevents movement, attack and item use. | I | Stun Potion |
| Fear | Makes the entity run away from its attacker. | I | Fear Potion |
| Confusion | Makes the entity move around its target instead of towards it. | I | Confusion Potion |
| Blind | Removes eyesight. | I to V | Blind Potion |
| Silence | Prevents attack and item use. | I | Silence Potion |
| Alert | Marks the target as found, whatever the distance. | I | Alert Potion |

## Potions

- A potion is a consumable item that applies its status effect to the player when picked up.
- A potion has an editable duration and level. See [Items.md](Items.md).
- Current potion values and defaults are in [Values.md](Values.md).
