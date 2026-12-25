# CLAUDE.md

Rules for Claude (and any AI assistant) working on **Into the Abyss**.

## The GDD is the source of truth
- `GDD.md` (repo root) describes what the game is and how every feature should work.
- **Workflow:** we discuss a feature or concept → when the designer says so, write it into `GDD.md` → only then change the code to match the GDD.
- **Plan first, always.** When the designer asks you to implement something, first describe how you will do it (which files, what changes, any assumptions) and ask whether you may continue. Do not write code until the designer says yes.
- **Report, then wait.** After implementing, tell the designer what you did. The designer decides whether it may go to `main`.
- Do not write discussed ideas into the GDD until the designer asks you to.
- Do not implement gameplay features or change game behaviour that the GDD does not describe. If something needed for the code is missing or unclear in the GDD, ask first.
- When code and GDD disagree, point it out and ask which one is right. Do not silently "fix" either.
- Every feature change updates `GDD.md` in the same branch, so the GDD always matches what the game actually does (how the feature works, any assumptions made, and the code files involved).
- After implementing a feature, update its status in the GDD (`[Planned]` → `[Partial]` / `[Implemented]`) and add a line to the GDD changelog.
- Keep stat tables in the GDD in sync with the ScriptableObject assets when you change values.

## Project facts
- Unity **6000.6.2f1**, Universal Render Pipeline, new Input System, Cinemachine, AI Navigation (NavMesh).
- The Unity project lives in the `IntoTheAbyss/` subfolder. Open that folder in Unity Hub, not the repo root.
- Gameplay code: `IntoTheAbyss/Assets/Scripts/`.
- Data (stats, items, enemies): `IntoTheAbyss/Assets/ScriptableObjects/`. Balance values belong in these assets, not hard-coded in scripts.
- Main test scene: `IntoTheAbyss/Assets/Scenes/TestingArea.unity`.
- Input actions: `IntoTheAbyss/Assets/MultiplayerInput.inputactions`.

## Code conventions (follow the existing style)
- One `MonoBehaviour` per file, file name = class name.
- Private fields: `_camelCase` with `[SerializeField]` when set in the Inspector. Public fields/properties: `camelCase` / `PascalCase`.
- Data in ScriptableObjects (`ItemData` and subclasses, `EnemyData` and subclasses).
- Systems talk through C# events (`event Action`) and interfaces (`IDamageable`, `IAttacker`, `IInteractable`). Prefer these over direct references between unrelated systems.
- Every feature must work for **2 local players**: no singletons that assume one player, each player owns its own inventory/weapons/UI.
- Support both keyboard + mouse and gamepad for any new input.
- No inline conditionals: do not use the ternary operator (`a ? b : c`). Write a full `if` / `else` block instead.
- Code comments may be in Czech or English; keep messages to the designer in English unless asked otherwise.

## Working with Unity files
- Never edit `.meta` files by hand and never delete them separately from their asset.
- Scenes (`.unity`) and prefabs (`.prefab`) are YAML: never hand-edit them as text.
- Inspector work (adding components, assigning references, wiring PlayerInput events, creating ScriptableObject assets) is done by Claude through the open Unity Editor (Unity CLI `unity command script eval`, using `PrefabUtility` / `SerializedObject` / `AssetDatabase`), not left to the designer. Do it on the feature branch, commit it separately, verify that references are set, and list what was changed in the report.
- When a feature adds new items or objects to try out, also place a few test instances in `TestingArea.unity` through the Editor (e.g. pickups under `Loot`), so the feature can be tested right away.
- **Concepts before modelling:** when the designer asks for a new 3D model, first create **3-5 concept images** that show clearly different designs, send them to the designer and wait. Only after the designer chooses one, model it in 3D and import it into Unity (next rules).
- **Model style:** stylized low-poly. Before drawing concepts, look at the models already in the game and take inspiration from them: the weapons (`Assets/Models/Weapons/`, `Assets/Prefabs/Weapons/`) and the grenades (`Assets/Models/FragGrenade/`, `NoiseMaker/`, `Molotov/`).
- **New models (almost always):** save the model and its textures/materials in `Assets/Models/<Name>/`, then put it in a scene, **unpack** it (no link to the model file left), set it up and save it as a prefab in the matching `Assets/Prefabs/` subfolder (`Ammo`, `Consumable`, `Crafting_Mat`, `Throwable`, `Weapons`). If a model seems to need a different setup, say so in the plan.
- **Pickup prefab structure** (reference: `Assets/Prefabs/Ammo/HeavyAmmo.prefab`): everything sits on **one root object**, with no nested model object:
  - Name = item name, tag `Untagged`, layer `Interact`, position and rotation 0; set the size with the root scale.
  - `MeshFilter` + `MeshRenderer` with the model's mesh and its URP/Lit material.
  - `WorldItem` with `Item Data` set to the item's ScriptableObject and `Amount` 0.
  - `BoxCollider` with `Is Trigger` on, fitted to the mesh.
  - `Outline`, component **disabled** (Outline All, white, width 5, Precompute Outline off).
  - The model file has **Read/Write on** in its import settings (`ModelImporter.isReadable`), or the outline breaks when the level is loaded from the menu. This also goes for every other model on an object with `Outline`, such as loot containers.
- If the Editor is not running, start it yourself with the Unity CLI (`unity open <path to the IntoTheAbyss/ folder>`) and wait until `unity status` says ready. Only if a change still cannot be done through the Editor API, describe the exact Inspector steps for the designer.
- Claude may open Unity and Blender on its own (GUI, headless/CLI, or through their MCP servers) whenever the work needs them, without asking the designer for permission. This does not cover playtests (next rule).
- Ask the designer before conducting a playtest (entering Play Mode or driving the game in the Editor). Compiling to check for errors does not need asking.
- Do not touch `Library/`, `Temp/`, `Logs/`, `UserSettings/` (ignored by git).
- Third-party folders (`QuickOutline/`, `TextMesh Pro/`, `UI/Downloads/`, `Models/KayKit_*`) are not ours: do not modify them.

## Git (strict)
- **Always create a new branch** for every change, push it, and stop there. By default, do not open pull requests: the designer opens PRs and merges them.
- **Pull requests on request:** the default way is to make branches, but when the designer says to create a PR, create it.
- **Branch names:** `Claude/<descriptive-word-for-the-feature>`, e.g. `Claude/aim-assist`. (Git branch names can't contain `:` or spaces, so "Claude: feature" is written as `Claude/feature`.)
- **NEVER commit or push to `main` or to any other existing branch.** Only work on the new branch you created for the task.
- **NEVER merge into `main` or push to `main` by yourself**, not even after the work is done. Only the designer gets changes into `main`.
- **NEVER change code you were not explicitly asked to change.** No unrequested refactors, cleanups, renames, formatting or "while I'm here" fixes. If you notice something that should change, point it out and wait.
- Keep changes small and focused on one GDD feature at a time.
- Commit messages say which GDD section the change implements.
