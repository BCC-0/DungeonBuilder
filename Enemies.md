# Enemies

Every enemy is a mix of a body and a head. The body has health, speed and range, and moves the enemy. The head has the attack. Every enemy needs one body and one head. See [Values.md](Values.md) for the minimum, maximum and default of each property.

## Death drops

- Every enemy can have 0 or more drops. Each drop is an item object, not another entity.
- A drop is consumed by the object that owns it: it is hidden until the enemy dies.
- When the enemy dies or falls into a pit, each drop appears at the enemy, bounces in a random direction and falls to the ground with gravity.
- Before the bounce, the drop calculates its landing point. If that point has no tile, has a solid collider on it, or its path from the dead enemy crosses a solid collider, the drop lands on the nearest tile that has no solid collider on it and that can be reached from the dead enemy without touching a solid collider. If no such tile exists, the drop lands on the nearest tile that has no solid collider on it, even when a solid collider blocks the path to it. If there is no free tile at all, or the tilemap is not loaded, the drop stays where the enemy died and does not bounce.
- A drop stops before the first solid collider in its bounce path, such as a wall, door or other blocking object. Moving entities, such as the player and enemies, do not count as blockers.
- A dropped item can be picked up after it lands.
- A drop does not show a selection outline.
- Chests use the same drops list, bounce settings and landing rules. See [Mechanics.md](Mechanics.md).

## Level 1) Farm theme:

- Heads:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
| Cow | Lets out a moo occasionally, weakening the player’s damage. | Simple | Timer length, weakening percentage. |
| Chicken | Shoots an egg at the player. | Simple | Eyesight length, attacking speed. |
| Pig | Squeals when attacked, this alerts all enemies within range. Doesn’t attack, so only hurts enemy when it tries to walk through. | Simple | Alertion reach. |
| Dog | Buffs enemies within reach with extra damage. | Simple | Buff reach. |
| Ram | If the player is in direct eyesight, it triggers an immediate charge along that line, moving with its body's move type. | Simple | Eyesight length, attacking speed, charge speed. |
- Bodies:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
| Cow | Simple movement with speed. Player can’t simply walk through (is like a wall). | Simple | Speed |
| Chicken | Simple movement with speed. Tries to stay a certain distance from the player. | Simple | Speed, distance |
| Pig | Simple movement with speed. When hit, the player takes no damage, but gives knockback if it was melee!| Simple | Speed, knockback. |
| Dog | Walks towards other enemies with speed. | Simple | Speed. |
| Ram | Wanders. When the player touches its woolly body, the player is slowed. | Simple | Speed, slow amount, slow time. |

## Level 2) Forest theme:

- Heads:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
| Frog | Can lick with tongue within their reach. Deals damage. | Simple | Damage, health, tongue reach. |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
- Bodies:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
| Frog | Jumps within reach if timer is finished. | Simple | Jump timer, jump speed, jump reach. |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |

## Level 3) Underwater theme:

- Heads:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
- Bodies:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |

## Level 4) Icy caves theme:

- Heads:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
- Bodies:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |

## Level 5) Desert theme:

- Heads:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
- Bodies:

| Name | Behavior | Difficulty | Adjustable properties |
| --- | --- | --- | --- |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |
