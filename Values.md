# Values

This file is a check table for the values in the game. The default values are the values the game uses. When a value changes in the game, update this file.

## Shared value rules

| Concept | Min | Max | Default | Used by |
| --- | --- | --- | --- | --- |
| health | 1 | 100 | 50 | EnemyBody, CrawlerPlayerData |
| speed (movement and charge speed) | 1 | 7 | 4 (RamHead charge speed: 7) | EnemyBody, CrawlerPlayerData, RamHead charge speed |
| attack speed (chances per second) | 1 | 3 | 2 | ChickenHead, CowHead, RamHead, DogHead buff speed, Weapon |
| range, distance, eyesight | 1 | 15 | 8 (ChickenBody distance: 3) | EnemyBody range, RamHead eyesight length, ChickenBody distance |
| damage | 1 | 100 | 20 | RamHead, ChickenHead egg damage, Weapon |
| knockback | 1 | 10 | 5.5 | RamHead, ChickenHead egg knockback, Weapon |
| duration, time (seconds) | 0 | 300 | 5 (PotionItem duration: 0) | RamBody, PigHead, CowHead, DogHead, PotionItem, CrawlerPlayerHandler pickup hold |

Deviations from the shared rules:
- DogHead buff reach uses 1 to 5, default 3. It is not the shared range of 1 to 15.
- ChickenBody distance defaults to 3, not the shared range default of 8.
- ChickenHead egg speed uses 1 to 20, default 10. It is a projectile speed, not the shared speed of 1 to 7.
- RamHead charge speed defaults to 7, not the shared speed default of 4.
- PotionItem duration defaults to 0 (until removed), not the shared duration default of 5.
- RamHead own knockback uses 1 to 10, default 5.5. It is set per prefab and not in the builder.

## Builder fields (SaveField)

| Field | Class | Min | Max | Default | Notes |
| --- | --- | --- | --- | --- | --- |
| health | CrawlerPlayerData | 1 | 100 | 50 | Max health of the player. |
| speed | CrawlerPlayerData | 1 | 7 | 4 | Walk speed of the player. |
| Name | EnemyBody | - | - | Empty | Text. The name of the enemy. |
| health | EnemyBody | 1 | 100 | 50 | Max health of the enemy. |
| speed | EnemyBody | 1 | 7 | 4 | Movement speed of the enemy. |
| range | EnemyBody | 1 | 15 | 8 | The distance to spot the player. |
| head | EnemyBody | Reference | Consuming, min 1, max 1 | None | Required. Each enemy needs a head. |
| Attack speed | ChickenHead | 1 | 3 | 2 |  |
| Egg speed | ChickenHead | 1 | 20 | 10 | Projectile speed. Uses 1 to 20, not the shared speed range of 1 to 7. |
| Egg damage | ChickenHead | 1 | 100 | 20 |  |
| Knockback | ChickenHead | 1 | 10 | 5.5 | Egg knockback. |
| distance | ChickenBody | 1 | 15 | 3 |  |
| Attack speed | CowHead | 1 | 3 | 2 |  |
| weakening amount | CowHead | I | V | I | Level of the Weakness effect. |
| effect length (s) | CowHead | 0 | 300 | 5 | 0 lasts until removed. |
| alert duration (s) | PigHead | 0 | 300 | 5 | 0 lasts until removed. |
| buff reach | DogHead | 1 | 5 | 3 | Uses 1 to 5, not the shared range of 1 to 15. |
| buff speed | DogHead | 1 | 3 | 2 |  |
| buff amount | DogHead | I | V | I | Level of the buff effect. |
| buff length (s) | DogHead | 0 | 300 | 5 | 0 lasts until removed. |
| eyesight length | RamHead | 1 | 15 | 8 |  |
| attack speed | RamHead | 1 | 3 | 2 |  |
| charge speed | RamHead | 1 | 7 | 7 | Saved in prefab 9-RamHead as attackingSpeed. |
| damage | RamHead | 1 | 100 | 20 | Contact damage. |
| knockback | RamHead | 1 | 10 | 5.5 | Push on the player. |
| slow amount | RamBody | I | V | I | Level of the Movement Speed Down effect. |
| slow time (s) | RamBody | 0 | 300 | 5 | 0 lasts until removed. |
| orientation | Wall, Door | Up (0) | Left (3) | Up | Values: Up, Right, Down, Left. Chosen in the builder. |
| needs key | UnlockableEntity | Off | On | On | Boolean. When off, only puzzle elements unlock the object, or the player interacts with a chest without a lock. |
| press duration (s) | PuzzleButton | 0 | 300 | 5 | 0 stays pressed forever. |
| trigger duration (s) | Target | 0 | 300 | 5 | 0 stays triggered forever. |

CowBody, PigBody and DogBody have no fields of their own. They use the EnemyBody fields.

## Runtime-editable item values (RuntimeEditable)

| Field | Class | Min | Max | Default | Notes |
| --- | --- | --- | --- | --- | --- |
| Attack speed | Weapon | 1 | 3 | 2 | Pitchfork asset uses 2. |
| Damage | Weapon | 1 | 100 | 20 | Pitchfork asset uses 20. |
| Knockback | Weapon | 1 | 10 | 5.5 | Pitchfork asset uses 5.5. |
| Duration (s) | PotionItem | 0 | 300 | 0 | 0 lasts until removed. All 17 potion assets use 0. |
| Level | PotionItem | I | V | I | All 17 potion assets use I. |
| heal amount | PotionItem | 0 | None | 0 | Not editable in the builder. All 17 potion assets use 0. |

## Reference fields

| Field | Class | Mode | Min references | Max references | Notes |
| --- | --- | --- | --- | --- | --- |
| head | EnemyBody | Consuming | 1 | 1 | Required. The playtest check blocks when the head is missing. |
| triggered objects | PuzzleElement | Shared | 0 | Unlimited | Optional. Entities this element triggers. |
| drops | SaveableEntity (enemies, chests) | Consuming | 0 | Unlimited | Optional. Item objects that drop when the entity dies or opens. Shown right after the head on an enemy. Hidden on the player and on doors. |

The SaveField reference defaults are mode Consuming, 1 minimum reference and 1 maximum reference.

## Status effect values

General rules:
- Every current effect has a maximum of 1 stack.
- The default duration is 5 seconds, except Poison (8 seconds).
- A duration of 0 lasts until the effect is removed.
- The base multipliers of every effect are 1, except where listed below. A base value is used only when the effect has no level value for that stat. When level values exist for a stat, the level value replaces the base value.
- Every effect has a matching potion asset. All 17 potion assets use duration 0 and level I.

| Effect | Duration (s) | Max level | I | II | III | IV | V | Stat and base value |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Strength | 5 | 5 | 1.2 | 1.4 | 1.6 | 1.8 | 2 | Damage dealt multiplier (base 1.5) |
| Weakness | 5 | 5 | 0.8 | 0.6 | 0.4 | 0.2 | 0 | Damage dealt multiplier (base 0.6) |
| Poison | 8 | 5 | 0.33 | 0.67 | 1 | 1.5 | 2 | Damage per second (base 0) |
| Vulnerability | 5 | 5 | 1.2 | 1.4 | 1.6 | 1.8 | 2 | Damage taken multiplier (base 1.5) |
| Shield | 5 | 5 | 0.8 | 0.6 | 0.4 | 0.2 | 0 | Damage taken multiplier (base 1) |
| Reflection | 5 | 5 | 0.2 | 0.4 | 0.6 | 0.8 | 1 | Damage reflection fraction (base 0.5) |
| Attack Speed Up | 5 | 5 | 0.8 | 0.6 | 0.4 | 0.2 | 0.05 | Attack interval multiplier (base 0.7). Lower is faster. |
| Attack Speed Down | 5 | 5 | 1.2 | 1.4 | 1.6 | 1.8 | 2 | Attack interval multiplier (base 1.5) |
| Movement Speed Up | 5 | 5 | 1.2 | 1.4 | 1.6 | 1.8 | 2 | Movement speed multiplier (base 1.5) |
| Movement Speed Down | 5 | 5 | 0.8 | 0.6 | 0.4 | 0.2 | 0.05 | Movement speed multiplier (base 0.6) |
| Root | 5 | 1 | 0 | - | - | - | - | Movement speed multiplier 0. Prevents movement. |
| Stun | 5 | 1 | - | - | - | - | - | Prevents movement, attack and item use. |
| Fear | 5 | 1 | - | - | - | - | - | Flees from the attacker. |
| Confusion | 5 | 1 | - | - | - | - | - | Moves around its target instead of towards it. |
| Blind (vision radius) | 5 | 5 | 5 | 4 | 3 | 2 | 1 | Vision radius. |
| Blind (vision multiplier) | 5 | 5 | 0.8 | 0.6 | 0.4 | 0.2 | 0 | Vision multiplier (base 0). |
| Silence | 5 | 1 | - | - | - | - | - | Prevents attack and item use. |
| Alert | 5 | 1 | 5 | - | - | - | - | Alert targets stat value. Reveals the target. |

## Fixed behavior constants

These values are fixed in the code or the prefabs. The builder cannot change them.

| Constant | Value | Where |
| --- | --- | --- |
| Wander speed | 50% of the normal speed (multiplier 0.5) | EnemyBody |
| Direction switch delay | 0.2 s | EnemyBody prefabs |
| Bob height | 0.05 (ChickenBody: 0.0625) | EnemyBody prefabs |
| Bob speed | 12 (ChickenBody: 8) | EnemyBody prefabs |
| Attack chance per interval | 0.2 (20%) | TimedAttackHead prefabs (Chicken, Cow, Dog) |
| Attack interval multiplier | 0.75 to 1.25 | TimedAttackHead prefabs (Chicken, Cow, Dog) |
| Random walk duration | 1 s | Wandering body prefabs |
| Idle duration | 2 to 5 s | Wandering body prefabs |
| Knockback or bounce pause | 0.2 s | ChickenBody, PigBody, DogBody, RamBody prefabs |
| Egg spawn delay | 0.2 s | ChickenHead prefab |
| Chicken ambient interval | 4 to 8 s | ChickenHead prefab |
| Cow wave duration | 0.4 s | CowHead prefab |
| Alert line fade in | 0.15 s | PigHead prefab |
| Alert line fade out | 0.25 s | PigHead prefab |
| Ram start attack minimum length | 0.05 s | RamHead |
| Ram eyesight line tolerance | 0.5 | RamHead |
| Ram moved target tolerance | 0.5 | RamHead |
| Ram moved target run multiplier | 2 | RamHead |
| Ram slow refresh interval | 0.25 s | RamBody |
| Wall cell size | 1 | Wall prefabs |
| Builder grid pixels per cell | 16 (line width 1 pixel) | BuilderGridOverlay |
| Tool use interval | 0.5 s (then multiplied by the attack speed status effects) | EquippableItem (tools) |
| Pickup hold duration | 5 s default, 0 to 300 s in the Inspector | CrawlerPlayerHandler |
| Suffocation damage | 10% of max health immediately, then every 1 s | CrawlerPlayerHandler, EnemyBody |
| Suffocation interval | 1 s | CrawlerPlayerHandler, EnemyBody |
| Stuck collision depth | More than 0.05 units of overlap | CrawlerPlayerHandler, EnemyBody |
| Stuck grace time | 0.2 s | CrawlerPlayerHandler, EnemyBody |
| Damage alert duration | 5 s | EnemyBody |
| Egg wall ignore time | 0.1 s | EggProjectile |
| Enemy fall shrink duration | 0.5 s | EnemyBody |
| Fall animation timeout | 5 s default, in the Inspector | CrawlerPlayerHandler |
| Death drop gravity | 12 | ItemDropMotion |
| Death drop horizontal drift factor | 0.35 | ItemDropMotion |
| Death drop bounce force | 3 to 5 default, 0 or more in the Inspector | Drop objects (enemies, chests) |
| Death drop allowed angle | 0 to 360 degrees default, in the Inspector | Drop objects (enemies, chests) |
| Death drop tile probe radius | 0.3 | ItemDropSpawner |
