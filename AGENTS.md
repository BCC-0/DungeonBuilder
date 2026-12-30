# AGENTS.md — Instructions for all AI agents working in this repository

This is a Unity project (`DungeonBuilder`, Unity 6000.4.0f1) that uses the
**Unity-StyleCop** package. Read and follow every rule below before you propose
or make any change. If an instruction here conflicts with a user's direct
request, follow the user — but say so explicitly in your plan.

---

## 1. Adhere to Unity StyleCop

All C# code must satisfy the ruleset shipped with the Unity-StyleCop package:

```
Packages/Unity-StyleCop/RequiredPackages/UnityStyleCop.ruleset
```

That ruleset is applied to every generated project (`Assembly-CSharp.csproj`,
`Assembly-CSharp-Editor.csproj`, `Assembly-CSharp-firstpass.csproj`,
`StyleCop.Analyzer.csproj`). The only project-level exception is configured in
`.editorconfig`:

- `SA1305` (Hungarian notation on fields, e.g. `m_Name`) — disabled.

Practical consequences you must respect in any code you touch:

- Every type, member and field has an XML documentation header (`/// <summary>`)
  with the SA16xx requirements: `<param>`, `<returns>`, `<typeparam>`, and
  `<inheritdoc/>` for overrides/interface implementations.
- One type per file, file name matches the type name, `using` directives outside
  the namespace and sorted (`System` first).
- Namespaces match folder structure; access modifiers are always explicit —
  `public`, `private`, `protected` and `internal` are written out (never omit).
- Braces on their own line (Allman); a single space after keywords (`if (x)`);
  no trailing whitespace; file ends with exactly one newline.
- `this.` prefix on instance member access (SA1101 is enabled).
- Elements ordered: constants → fields → constructors → properties → methods;
  static before instance, public before private.
- Comments start with a capital letter and end with a period; TODOs are
  formatted `// TODO: ...`.
- Use `string.Empty` rather than `""`, `default(T)` rather than literal zeroes,
  and no regions (SA1124 is enabled).
- File headers are not required (SA1633 is set to `None`).
- Do not add `#pragma warning disable` or per-file suppressions to silence
  StyleCop. Fix the code, or ask the user before touching the ruleset.

Match the style of the surrounding file even when it is stricter than the
minimums above. New code should not introduce a single new StyleCop warning.

Also follow Unity conventions: `[SerializeField] private` fields over public
ones, `Time.deltaTime` in `Update`, `GetComponent` cached in `Awake`, and
`#if UNITY_EDITOR` guards around editor-only API use in runtime scripts.

---

## 2. Always ask before editing files

You may **read, search and analyse freely**. You may not edit, create, move,
rename or delete a file until the user has approved the specific change.

Before applying anything, present a proposal in this exact shape:

```
### Files to edit
- Assets/Scripts/.../BuilderInventory.cs
- Assets/Scripts/.../PickTool.cs

### Methods to edit
- BuilderInventory.SelectItem(int index) — lines 84–112
- PickTool.HandleClick(Vector2 worldPos) — lines 40–58

### Exact changes
BuilderInventory.cs, lines 91–95
-   thumbnail.image.rectTransform.sizeDelta = new Vector2(48f, 48f);
+   thumbnail.image.rectTransform.sizeDelta = FitPreservingAspect(48f, sprite);
  (and a new private static Vector2 FitPreservingAspect(...) below SelectItem)
```

Rules for the proposal:

- Be exhaustive and precise: file path, method signature, the line numbers or the
  exact before/after text of every hunk. No "and similar places" hand-waving.
- State explicitly if a change also touches Unity `.meta` files, prefabs, scenes,
  asmdefs or ProjectSettings — and wait for a separate approval for those.
- Explain *why* in one or two sentences, and flag anything you are unsure about
  instead of guessing.
- After approval, apply only the approved hunks. If you find you need a hunk that
  was not in the proposal, stop and ask again.
- When a request is ambiguous, ask a question rather than choosing a direction
  and editing.

---

## 3. Never touch Git

Git is the user's alone. Do not run, at any point and for any reason:

- `git add`, `git commit`, `git reset`, `git checkout`, `git switch`, `git restore`
- `git stash`, `git clean`, `git rebase`, `git merge`, `git cherry-pick`
- `git push`, `git pull`, `git fetch`, `git tag`, `git branch`
- `git config`, `git remote`, `git submodule`, `git worktree`
- any wrapper or script (including hooks, `gh`, or IDE commands) that performs the above

Do not stage, unstage, stage-split, write hooks, edit `.gitignore` /
`.gitattributes` / `.mailmap`, resolve conflicts, or authored commit messages
unless the user explicitly asks for text they will paste themselves. Read-only
inspection (`git status`, `git diff`, `git log`, `git blame`) is allowed when it
helps you understand the code, but never as a step towards changing repository
state. **Never create a commit.** The user commits.

### GitHub is read-only

The user's GitHub is read-only for you. Do not change anything on it. Do not
create, edit, close, reopen, label, assign, comment on, or delete issues, pull
requests, commits, branches, tags, releases, wiki pages or repository settings.
Do not push. Reading is allowed when it helps you understand the code or the
backlog: view issues, pull requests, files and history, and nothing else.

---

## 4. Never touch assets — only scripts

Everything under `Assets/` that is **not** a C# script is the user's asset and is
off-limits. Do not create, edit, move, rename, delete, reimport or regenerate:

- prefabs, scenes, ScriptableObjects, `.asset`, `.unity`, `.prefab`, `.mat`
- textures, sprites, sprite atlases, `.png`, `.psd`, `.aseprite`, `.tga`
- animations, controllers, `.anim`, `.controller`, `.overrideController`
- audio, fonts, shaders, `.shader`, `.shadergraph`, VFX graphs
- text assets, `.json`, `.csv`, `.txt` data files, localization tables
- `.meta` files, asmdefs, `Packages/`, `ProjectSettings/`, `UserSettings/`,
  `Assembly-CSharp*.csproj`, `DungeonBuilder.sln`
- anything in `Library/`, `Temp/`, `obj/`, `build/`, `Logs/`

You **may** work on:

- `.cs` files under `Assets/` (Unity scripts and editor scripts)
- documentation markdown at the repository root (`README.md`, `AGENTS.md`, etc.)
  when the user asks for it

The only exception is a **clear, explicit instruction** to change a specific
non-script asset — for example "add the sprite to this prefab". Even then,
touch only the named asset, confirm the exact file path with the user first, and
prefer changing data through C# / editor tooling if that is an option.

Never generate new binary assets, run `AssetDatabase.Refresh` on the user's
behalf without approval, or "fix" import settings.

---

## 5. SaveField ranges and defaults

Fields that mean the same thing must use the same `[SaveField]` range and the
same default value on every entity, so the builder shows one consistent field
per concept. Use these values for anything new, and extend the table in the same
change when a concept is genuinely new:

| Concept | `[SaveField]` range | Default |
| --- | --- | --- |
| health | `1`–`100` | `50f` |
| speed (movement, including the charge speed of a head) | `1`–`7` | `4f` |
| attack speed (attack chances per second) | `1`–`3` | `2f` |
| range, distance, eyesight | `1`–`15` | `8f` |
| damage | `1`–`100` | `20f` |
| knockback | `1`–`10` | `5.5f` |
| duration, time (seconds) | `0`–`300` | `5f` |

- Write the bounds as integer literals, like the existing fields:
  `[SaveField(1, 10, displayName: "knockback", description: "...")]`.
- `displayName` capitalisation does not matter, because the builder draws the
  names in uppercase. Match the wording of a concept, not the casing.
- A damage or knockback value that is **not** builder-editable still follows the
  same range and default, using `[Range(1f, 10f)]` on the inspector field, the
  way `DamageSource.Knockback` does.
- Current references: `EnemyBody` (health, speed, range), `CrawlerPlayerData`
  (health, speed), `ChickenBody.minDistance` (distance), `ChickenHead` (attack
  speed, damage, knockback), `RamHead` (attack speed, charge speed), `RamBody`
  (slow time), `PigHead` (alert duration) and `DamageSource` (knockback).
- Do not widen a range "just in case". A value that needs a bigger maximum is a
  new concept and needs its own row here.

---

## 6. Standardized animation names

Every enemy animator state is named after the action plus the direction the
enemy faces, spelled exactly like `EnemyBody.Direction` (`Down`, `Right`, `Up`,
`Left`):

| Animation | Name | Example |
| --- | --- | --- |
| idle | `Idle` + direction | `IdleDown` |
| walk, the movement of a body | `Walk` + direction | `WalkLeft` |
| attack, the action of a head | `Attack` + direction | `AttackRight` |

- The body plays `Walk`/`Idle`; the head plays `Attack`/`Idle`.
- An attack does not get an enemy-specific name. The moo of a cow is an attack,
  so it is `Attack` + direction, the same name the chicken and the pig use.
- A multi-part attack adds a prefix to the ordinary attack name and keeps the
  direction suffix: `RamHead` plays `StartAttack` + direction once, then
  `Attack` + direction for the loop.
- Ambient idle animations use their own verb: `ChickenHead` plays `Ambient` +
  direction.
- When a new animation concept is genuinely needed, add its row here in the
  same change.

---

## 7. Do not find a prefab by name when a SerializeField works

Do not find a prefab by name when a `[SerializeField]` reference can be used
instead. A name lookup breaks without a compile error when the prefab is
renamed, and the Inspector cannot show the reference.

Add a `[SerializeField]` field to the component that uses the prefab, and
assign the prefab in the Inspector. For example:

`[SerializeField] private ConfirmationPopup confirmationPopupPrefab;`

then call `Instantiate(this.confirmationPopupPrefab)`.

This rule applies to finding a prefab by name. It is not a ban on every other
kind of lookup.

---

## 8. Assign fixed button actions in the Inspector

When a `Button` always calls the same method, assign that method in the
Inspector's `On Click ()` list. Do not call `onClick.AddListener` or a `Wire`
helper for it in code.

- The method must be `public` so the Inspector can call it, for example
  `MapBrowserController.CreateMap()` or `MapBrowserController.Back()`.
- Keep the `[SerializeField]` reference only when the script needs the button
  for something else, such as showing or hiding it, changing its label or
  disabling it.
- Remove the reference when the script does not use it for anything else.
- Wire a button in code only when its action depends on context: the map row
  it belongs to, the current role, runtime data, or a value chosen per item.
  For example, `MapEntryUI` wires its play, rename and delete buttons in code
  because each row acts on its own map.
- Do not refactor existing buttons in code you were not asked to touch. Apply
  this rule to new buttons and to the buttons of the script you change.

## 9. Keep the markdown docs updated

Every change that adds, removes or changes a game feature must also update the
root markdown docs that describe it. Do this in the same proposal and the same
change.

- `README.md`: game overview, modes, layers, themes, components and the
  document map.
- `Tiles.md`, `Walls.md`: tiles and walls, per theme.
- `Themes.md`: the theme checklist and what each theme has.
- `Enemies.md`, `Weapons.md`, `Tools.md`: enemies, weapons and tools, per
  theme.
- `Items.md`, `StatusEffects.md`: items, item rules, status effects and
  potions.
- `Builder.md`, `Mechanics.md`: builder actions, property rules, connections,
  traps, enemy placement and win condition.
- `Values.md`: builder ranges, runtime-editable item values, references,
  status effect values and fixed behavior constants.

Rules:

- Add a new tile, wall, enemy part, weapon, tool, item, status effect, theme,
  builder action or property to the right file.
- When a minimum, maximum or default value changes, update `Values.md`. It
  lists the values the game uses.
- When a markdown file is added, renamed or removed, update the document map
  in `README.md`.
- Keep the game markdown files free of issue numbers, art details and UI
  details.
- Include the needed markdown edits in the proposal. Wait for approval before
  editing them.

## 10. Working checklist

1. Read the relevant code and its neighbours; check existing style.
2. Write out the proposal: files, methods, exact line-level changes.
3. Check which root markdown files need an update, and include those edits in
   the proposal.
4. Wait for approval.
5. Apply exactly the approved changes, StyleCop-clean, and update the approved
   markdown files.
6. Report what changed, what you could not verify, and stop — do not start
   refactoring, committing or tidying.
