# Into the Abyss: Game Design Document

> This document is the source of truth for what the game is and how it should work.
> Code follows the GDD. When a feature or rule changes, it changes here first.
>
> Every section is marked with a status:
> - **[Implemented]**: in the code and working as described.
> - **[Partial]**: some of it exists in the code; the gaps are listed.
> - **[Planned]**: agreed design, not in the code yet.
> - **[Idea]**: under discussion, not agreed yet.

_Last updated: 2026-12-25. First version written from the code at commit `cc542aa` on 2026-12-17._

---

## 1. Overview

| | |
|---|---|
| **Genre** | Top-down extraction shooter |
| **Players** | 1 to 2, local co-op (same screen, splits when far apart) |
| **Platform** | PC (keyboard + mouse, gamepads) |
| **Engine** | Unity 6 (6000.6.2f1), URP |
| **Camera** | Shared top-down camera that splits into two views when the players are far apart (see 2.7) |

**Pitch:** _TBD. To be written with the designer._

**Core loop:** extraction shooter. Enter a level, explore and loot weapons, ammo and materials, fight enemies that hear your gunshots and hunt you down, then **extract** to keep what you found.

- Exploring, looting and fighting: [Implemented] (see sections 3 to 5).
- Extraction: [Partial]. See 1.1.

### 1.1 Extraction [Partial]
- **The zone:** a glowing green circle on the floor, 2 m in radius. The `Game` scene has 4 possible spots, one near each corner. Each run opens one of them at random.
- **Extracting:** a player who stands in the zone gets their own **10 s** countdown on their HUD (see 6.1). Leaving the zone starts it again from the beginning. At 0 the player is out of the run and the camera stays with the partner.
- **The partner:** when the first player is out, the other one has **60 s** to extract. When the time runs out, it counts as dying (see 1.2). A partner who is standing in the zone at that moment can still finish their 10 s countdown and extract, but is lost if they leave the zone.
- If a player dies, the other one can keep playing without a time limit.
- **End of the run:** when everyone is out or dead, the screen shows "Extracted" or "Lost" for each player for 3 s and then the stash opens.
- A level with a zone that is opened directly in Unity saves nothing and starts again at the end.
- **Missing [Planned]:** spots generated across the map, together with the procedural levels (see 9). Dragging a downed partner to the zone (see 2.4).
- Data: times and size are in `Assets/ScriptableObjects/Extraction/Extraction.asset` (`ExtractionData`).
- Code: `RunManager.cs` (picks the zone, timers, end of the run, saving), `ExtractionZone.cs`, `RunPlayer.cs`, `RunState.cs`, `RunUI.cs` (partner's time, result), `PlayerHUD.cs` (countdown), `PlayerInput.cs` (death), `InputManager.cs` (spawning). Prefab: `Assets/Prefabs/ExtractionZone.prefab`.

### 1.2 Loot and death [Implemented]
- After a successful extraction, a player returns to the stash with everything they carried in their loadout and can store it there with one button (see 6.7). Their weapons are unloaded, the rounds are kept as ammo (see 3.2).
- Jammed weapons are cleared on extraction (see 3.8).
- On death, a player loses everything they carried: what they brought and what they found. A partner who extracts keeps their own things.
- Quitting during a run counts as dying.
- Everything left in the stash is always safe.
- **How it is saved:** the saved loadout is emptied when the player spawns in the level and written again when they extract. A crash, or stopping Play Mode in Unity during a run, therefore also loses the loadout.
- A player whose gamepad is unplugged before the level starts does not spawn and keeps their loadout.
- Code: `RunManager.cs`, `SavedItem.cs`.

---

## 2. Players

### 2.1 Joining [Implemented]
- Up to **2 players**.
- Players join in the character creator (see 6.6), before the run:
  - Press **Space** on the keyboard to join with keyboard + mouse (one keyboard player max).
  - Press the **South button** (A / Cross) on a gamepad to join with that gamepad.
- One player can play alone. Nobody can join once the run has started.
- In the level, everyone who joined spawns at the scene's spawn points with their character's look, their loadout (see 6.7) and their own device. Player 1 uses the `Player1` prefab, player 2 uses `Player2`.
- **For testing:** when a level is opened directly in Unity, players join in it with Space / South button as above, with the default look.
- Code: `CharacterMenu.cs` (joining), `GameSession.cs` and `SessionPlayer.cs` (who plays, carried between scenes), `InputManager.cs` (spawning).

### 2.2 Movement and aiming [Implemented]
- Move on the ground plane with WASD / left stick at a fixed speed (set on the prefab). Walk speed is **7** (`_speed` on `Player1`/`Player2`), so Walkers (speed 5) are still slower than a walking player.
- **Mouse:** the player turns to face the point under the cursor, in their own view while the screen is split (see 2.7).
- **Gamepad:** the player turns toward the right-stick direction.
- **Aim assist:** [Planned]. For both mouse and gamepad: aiming slows down around an enemy's collider.
- **Sprint:** uses stamina, see 2.6. No dodge or jump.
- Code: `PlayerInput.cs`.

### 2.3 Health [Partial]
- Players have **100 HP**. Health is shown on the player's HUD (see 6.1), not above the character. At 0 HP the player object is destroyed.
- Medkits heal up to max HP (see 4.5).
- At 0 HP the player is lost for the run (see 1.2). When nobody is left, the result is shown and the stash opens (see 1.1).
- Missing: going down instead of dying (see 2.4).

### 2.4 Co-op death [Planned]
- A player who reaches 0 HP goes down instead of dying straight away.
- A downed player can be revived by the other player, with no time limit.
- Reviving needs a **CPR machine** (see 4.5). It is the only way to revive.
- **Revive prompt:** when a player who carries a CPR machine goes near the downed partner, a "Revive" prompt appears. Pressing it (Interact) starts attaching the machine.
- A downed player can be dragged to an extraction spot or to safety, but not while a CPR machine is running on them.

### 2.5 Controls [Implemented]
Defined in `Assets/MultiplayerInput.inputactions`. Action maps: **Gameplay** and **UI**. Control schemes: `WASD` (keyboard + mouse) and `Gamepad`.

| Action | Keyboard + mouse | Gamepad | Description |
|---|---|---|---|
| Join | Space | South button (A / Cross) | Join the game (see 2.1) |
| Move | WASD | Left stick | Walk |
| Look | Mouse | Right stick | Aim |
| Fire | Left mouse | RT | Shoot (hold for automatic fire) |
| Reload | R | West button (X / Square) | Reload current weapon |
| SwitchWeapon | 1 | LB | Cycle between equipped weapons |
| Interact | E | South button (A / Cross) | Pick up the highlighted item |
| ToggleInventory | Tab | D-pad down | Open/close the inventory (switches to the UI action map) |
| SwapThrowable | T | D-pad right | Select the next throwable |
| Throw | G | RB | Press to start aiming a throwable, press again to cancel. While aiming, Look moves the landing point and Fire throws |
| SwapConsumable | C | D-pad left | Select the next consumable |
| UseConsumable | Q | North button (Y / Triangle) | Use the selected consumable |
| InspectStatus | Left Alt | D-pad up | Hold to show the details of active status effects on the HUD |
| Sprint | Left Shift | LT | Hold to sprint, see 2.6 |
| PreviousTab, NextTab | Q, E | LB, RB | Switch between the Backpack and Status tabs while the inventory is open |
| TakeAll | R | West button (X / Square) | Take everything out of the open loot container (see 4.12) |

### 2.6 Stamina and sprint [Implemented]
- Each player has their own **stamina**, 100 at most. Sprinting is the only thing that uses it. There is no dodge roll.
- **Sprint:** hold Sprint (left Shift / LT) while moving. Sprinting is **1.5x** walk speed (10.5), and multiplies with the weapon's move speed bonus (3.7).
  - Sprinting drains **20 stamina per second** (a full bar lasts 5 s). Standing still while holding Sprint does not drain it.
  - **No shooting while sprinting.** The player can fire again as soon as they stop sprinting.
- **Regeneration:** **25 per second**, starting **1 s** after the player stops sprinting.
- **Exhausted:** when stamina reaches 0, the player cannot sprint until it refills to **30%**, and regeneration starts after **2 s** instead of 1 s. While Exhausted, spread grows **1.5x** faster when shooting (see 3.6). Exhausted shows as a harmful (red) status effect (see 6.3).
- **Adrenaline** (see 4.5): while it is active, sprinting costs no stamina. Using a shot also refills stamina to full and ends Exhausted.
- **HUD:** a thin line under the health line (see 6.1).
- **Later status effects** can change how fast stamina drains and regenerates (a drain multiplier and a regen multiplier), for example an injury or a heavy load. None exist yet.
- **Data:** the values (max stamina, sprint multiplier, drain, regen, regen delay, exhausted delay, exhausted threshold, exhausted spread multiplier) live in `Assets/ScriptableObjects/Player/Stamina.asset` (`StaminaData`), not in the scripts.
- Code: `PlayerStamina.cs` (stamina, sprint, Exhausted), `StaminaData.cs`, `PlayerInput.cs` (Sprint input, speed), `WeaponInput.cs` (no firing while sprinting), `Weapon.cs` (Exhausted spread), `ConsumableUser.cs` and `ConsumableData.cs` (adrenaline, effect `FreeSprint`), `PlayerHUD.cs` (stamina line), `StatusEffects.cs` and `StatusEffectRow.cs` (effects without a timer).

### 2.7 Camera and split screen [Partial]
- **One shared camera** while the players are close: it looks at the middle between them. Its height, angle and zoom never change. It moves smoothly, catching up in about 0.15 s.
- **Split:** when the players get about half a screen apart (about 20 m side by side or 12 m up and down on a 16:9 screen), the picture splits into two views, one per player. Each player stays in the middle of their own half.
- **No jump:** at the moment of the split both views show the same picture, and they only start to differ as the players get further apart. Coming back together works the same way in reverse.
- **Dividing line:** goes through the middle of the screen and turns with the direction between the players, so it can be vertical, horizontal or diagonal. It is thin, amber on player 1's side and teal on player 2's. It fades in over the first 3 m past the split distance.
- There is no arrow to the other player: both are always on screen, and the line shows the direction.
- **Joining and dying:** when the second player joins, the camera widens to them (or splits) in 0.8 s. When a player dies, the other one gets the whole screen back in the same time. With nobody left the camera stays where it is.
- **HUD and inventory** keep their fixed places (player 1 left, player 2 right, see 6), so they can lie over the other player's view when the line turns.
- **Aiming and tooltips** use the player's own view. The mouse cursor is not kept inside it.
- The world is drawn twice while the screen is split, so the game is heavier then.
- **For new levels:** add `SplitScreenCamera` with the `SplitScreen` settings to the main camera, and do not move that camera with Cinemachine. A scene without it uses the main camera as it is.
- **Data:** distance, angle, follow and join time, split position and the line are in `Assets/ScriptableObjects/Player/SplitScreen.asset` (`SplitScreenData`).
- Code: `SplitScreenCamera.cs` (on the main camera; places both views), `SplitScreenFeature.cs` (URP renderer feature, on the PC and Mobile renderers), `Assets/Shaders/SplitScreen.shader`, `SplitScreenData.cs`; `PlayerInput.cs` (registers the player, mouse aim), `ItemTooltip.cs` (placement).

### 2.8 Player model [Partial]
- Both players use the same low-poly model: a person in a hoodie with the hood up, dark trousers with grey camo below the knees, knee pads, gloves and boots. 2,830 triangles, 21 bones. The model is scaled by 1.5 in the player prefabs, so the players are about 3 m tall.
- **Hoodie colour:** the whole hoodie (hood, body and sleeves) is one colour with a camo pattern, and the game can change it at any time. A new character of player 1 starts with amber, of player 2 with teal.
- **Trousers and skin:** the camo part of the trousers and the skin can change colour too. The darker parts of the face follow the skin.
- Players choose these colours in the character creator (see 6.6).
- **Armbands** always stay in the player's colour (amber for player 1, teal for player 2), so the players can be told apart even with the same hoodie colour.
- The model has no backpack. Backpacks are upgrades that come later (4.10).
- The collider is a capsule as tall as the model (3 m) and 1 m wide. The width has not changed since the 2 m placeholder, so players fit through the same gaps and enemies reach them from the same distance.
- **Animations:** idle, running forward, back, left and right (relative to where the player looks), sprint, aiming a throwable, throwing, and using a consumable. The steps follow the real speed, so the feet do not slide. Throwing and using items only move the left arm.
- **Hands on the weapon:** both hands hold whichever weapon is equipped, and the chest turns so the left hand reaches the front of the weapon. Each weapon has its own hand points. While reloading or clearing a jam, the left hand goes to the magazine, then to the hip, and back. Without a weapon, the arms swing freely. While throwing or using an item, only the right hand holds the weapon.
- **Weapon size:** weapons in the hands are 0.78 times the size of the same weapon lying on the ground, so they fit the body. The muzzle of every weapon is 1.8 m above the floor: high enough for the 3 m body and low enough to hit every enemy, also the 2 m Runner and Walker. Bullets pass over things lower than that, such as single barrels. Damage and `range` stay the same.
- Not made yet: animations for being downed and reviving (2.4).
- Assets: `Assets/Models/Player/`. Code: `PlayerAppearance.cs` (colours), `PlayerAnimator.cs` (animations), `PlayerHands.cs` (arms), `WeaponGrip.cs` (hand points on each weapon prefab), `WeaponController.cs` (size and position of the weapon), `Weapon.cs` (reload progress), `ThrowController.cs` (tells when something is thrown).

---

## 3. Weapons [Implemented]

### 3.1 How shooting works
- Hitscan: a ray is fired from the weapon's fire point. Anything with `IDamageable` that is hit takes the weapon's damage.
- **Blocked muzzle:** if something (a wall, an enemy) is between the player's body and the fire point, the shot hits that instead, so a long barrel cannot shoot through a wall the player stands against. For shotguns this applies to every pellet.
- **Spread:** random horizontal offset up to the current spread; vertical offset is 10x smaller. The current spread starts at `spread` and grows while firing (see 3.6).
- **Fire rate:** `fireRate` is the **delay in seconds between shots** (lower = faster).
- Visuals: muzzle flash, bullet trail (a shot that hits nothing ends its trail at the weapon's `range`), bullet hole decal, impact particles.
- **Bullet holes:** every bullet or pellet that hits a surface leaves a flat, low-poly bullet hole decal for 10 s, turned randomly and about 25 cm wide (+-15%). Nothing that takes damage gets a bullet hole: players get only the impact particles, enemies bleed instead (see 5.5). The look depends on the weapon's ammo type:
  - **Light ammo and shotgun shells:** a clean hole without cracks (`BulletHoleLight`).
  - **Medium ammo:** a chipped hole with short cracks (`BulletHoleMedium`).
  - **Heavy ammo:** a big chipped hole with long cracks and debris (`BulletHoleHeavy`).
  - Assets: `Assets/VFX/BulletHole*.prefab` (with `.mat` and `.png`), set in the `bulletHole` field of each weapon prefab.
- **Muzzle flash:** every shot shows a low-poly star of fire at the muzzle, yellow-white in the middle and orange at the tips, for 0.05 s. Each one is turned and sized (+-10%) a little differently. A shotgun shows one flash per shot, not per pellet. It is only a visual effect: enemies react to the noise, not to the flash. The look depends on the weapon's ammo type:

  | Ammo | Prefab | Flash | Length |
  |---|---|---|---|
  | Light | `MuzzleFlashLight` | Small and round | 0.5 m |
  | Medium | `MuzzleFlashMedium` | Star with side spikes | 0.9 m |
  | Shotgun shells | `MuzzleFlashShells` | Wide cone | 1.1 m |
  | Heavy | `MuzzleFlashHeavy` | Long, with a jet to each side | 1.4 m |

  - **Light:** the flash lights the floor, walls, enemies and players within 5 m. The light has no shadows, so it can shine through a thin wall. It does not reveal anything in the fog of war (see 7.1).
  - **Quieter shots** have a smaller flash and a weaker light (see 3.7).
  - **Blocked muzzle:** the flash appears in front of the obstacle.
  - Assets: `Assets/VFX/MuzzleFlash*.prefab` (size, time and light are set there), meshes and material in `Assets/Models/MuzzleFlash/`. Set in `muzzleFlash` of each `WeaponData` asset (empty = no flash). Code: `MuzzleFlash.cs`, `Weapon.cs`.
- Every shot emits **noise** (see 5.3). A suppressor makes it quieter (see 3.7).
- **Friendly fire:** shots hurt the other player too, not only enemies (anything with health that the ray hits takes damage). Explosions and molotov fire do as well (see 4.7).
- Code: `Weapon.cs`, `WeaponController.cs`, `WeaponInput.cs`. Weapon types with special shooting inherit from `Weapon` (see 3.5).

### 3.2 Reloading and ammo
- Reload takes `reloadTime` seconds and pulls ammo of the weapon's ammo type from the inventory.
- With no matching ammo in the inventory, reloading shows the "out of ammo" indicator instead.
- Ammo left in a magazine is remembered when the weapon is unequipped, stored or picked up again.
- **Start of a run:** the weapons in the two weapon slots are filled to their full magazine (with magazine attachments, see 3.7). The rounds are the player's own: from the backpack first, then from their stash, smallest stacks first. Without enough ammo a weapon is only partly filled. Weapons in the backpack are not filled.
- **Extraction:** every weapon the player carries, also in the backpack, is unloaded. The rounds become ammo in the backpack. What does not fit goes to the stash, and if that is full too, it stays in the weapon.
- Code for both: `RunManager.cs`, `InventoryManager.cs`, `SavedItem.cs`.
- **Weapons found in the world** have a random number of rounds in the magazine, from empty to full (set when the pickup appears). Code: `WorldItem.cs`.
- Reloading takes ammo from the **smallest stacks first**.

### 3.3 Weapon slots
- **2 weapon slots.** Picked-up weapons go to a free weapon slot, otherwise to the backpack.
- SwitchWeapon cycles through the weapons in the weapon slots.

### 3.4 Weapon list
Values from `Assets/ScriptableObjects/Items/Weapons/`.

| Weapon | Ammo | Damage | Delay between shots (s) | Magazine | Reload (s) | Range | Starting spread |
|---|---|---|---|---|---|---|---|
| Glock 17 | Light | 20 | 0.25 | 12 | 2 | 30 | 0.005 |
| M45A1 | Light | 30 | 0.3 | 7 | 3 | 30 | 0.005 |
| MP7 | Light | 25 | 0.08 | 30 | 0.8 | 15 | 0.005 |
| AK-12 | Medium | 50 | 0.15 | 35 | 3.5 | 30 | 0.005 |
| M5 SCW | Medium | 45 | 0.1 | 30 | 3.5 | 30 | 0.005 |
| Benelli M4 | Shotgun shells | 30 | 1.0 | 8 | 5 | 8 | 0.325 |
| MP5 | Light | 28 | 0.09 | 30 | 2 | 22 | 0.005 |
| AR-15 | Medium | 40 | 0.12 | 30 | 2.8 | 30 | 0.005 |
| AKM | Medium | 55 | 0.17 | 30 | 3.5 | 30 | 0.005 |
| AS Val | Medium | 45 | 0.09 | 20 | 3 | 20 | 0.005 |
| C14 Timberwolf | Heavy | 200 | 1.5 | 5 | 4 | 60 | 0.002 |
| TOZ-34 | Shotgun shells | 35 | 0.4 | 2 | 2.5 | 8 | 0.3 |
| AA-12 | Shotgun shells | 15 | 0.2 | 20 | 5 | 6 | 0.4 |

Notes: the Benelli M4, TOZ-34 and AA-12 are shotguns: damage is **per pellet**, 8 pellets per shot (see 3.5). How the spread grows while firing is in 3.6.

- **AS Val:** has a built-in suppressor: its shots are always 50% quieter (`noiseLoudness` 0.5 in `WeaponData`, 1 on every other weapon, see 5.3). It has no barrel slot.
- **C14 Timberwolf:** sniper rifle, the only weapon that uses heavy ammo. One hit kills a Walker (200 HP). The bolt action is only the long delay between shots, there is no bolt animation.
- **TOZ-34:** double-barrelled shotgun: two quick shots, then a reload.
- **AA-12:** very fast automatic shotgun with short range and the widest spread, epic rarity. It has a 20-round drum.
- **Models of these seven weapons:** in `Assets/Models/<Name>/`, black metal and polymer, only the AKM and TOZ-34 have wooden parts. Their shared materials are in `Assets/Models/Weapons/Materials/` (`GunBlack`, `GunPolymer`, `GunSteel`, `GunWood`). Scopes, spare magazines and loose rounds were removed. Prefabs: `Assets/Prefabs/Weapons/`, built like the older weapons (separate parts under `Model`, because attachments hide some of them). Authors: see 8.

### 3.5 Shotguns [Implemented]
- A shotgun shot fires several **pellets** at once (`pelletCount`, 8 on all three shotguns). Each pellet is its own hitscan ray with its own random spread (same spread rules as 3.1) and deals the weapon's full `damage`.
- One shot still uses **1 ammo** (one shotgun shell, see 4.2), emits noise once and waits the normal delay between shots.
- Short range (6 to 8) and wide spread: up close almost every pellet hits, so a full Benelli M4 shot (8 x 30 = 240) or TOZ-34 shot (8 x 35 = 280) one-shots a Walker (200 HP) at close range; further away fewer pellets land. The AA-12 needs two full shots (8 x 15 = 120 each).
- Data: `ShotgunData` (inherits `WeaponData`, adds `pelletCount`). Code: `Shotgun.cs` (inherits `Weapon`, overrides the shooting logic). The shotgun prefabs use the `Shotgun` component.

### 3.6 Bloom (growing spread) [Implemented]
- The first shot is almost dead centre. Every shot adds to the spread, up to a maximum.
- **Recovery:** spread does not recover while the player keeps firing at full speed. It starts shrinking `bloomRecoveryDelay` seconds after the weapon could fire again, back down to the starting spread.
- Each weapon keeps its own bloom, and it keeps recovering while the weapon is put away or reloading.
- **Fire modes:** every weapon fires automatically while Fire is held, so one rule covers them all. Tapping slowly lets the spread recover.
- **Shotguns:** the starting spread is the pellet fan, so the first shot is as wide as before. Fast follow-up shots widen the fan. One shot adds bloom once, not once per pellet.
- **Moving** does not affect spread.
- **Exhausted** (see 2.6): while the player is Exhausted, every shot adds **1.5x** its normal spread (`exhaustedBloomMultiplier` in `StaminaData`). The maximum spread and recovery do not change.
- **Worn weapon** (see 3.8): below 50 durability every shot also adds **1.5x** its normal spread (`wornBloomMultiplier` in `DurabilityData`).
- There is no other recoil: the weapon and the shared camera do not kick.
- **Spread marks:** two small marks in front of the player, in the player's colour (player 1 orange, player 2 teal), show the current spread. They move apart while firing and fade out when the player stops. They work the same for mouse and gamepad, and each player has their own.

| Weapon | Starting spread (`spread`) | Added per shot (`bloomPerShot`) | Maximum (`maxSpread`) | Recovery delay (s) (`bloomRecoveryDelay`) | Recovery per second (`bloomRecovery`) | Maximum reached on |
|---|---|---|---|---|---|---|
| Glock 17 | 0.005 | 0.015 | 0.08 | 0.1 | 0.3 | shot 6 (1.25 s) |
| M45A1 | 0.005 | 0.02 | 0.09 | 0.1 | 0.3 | shot 6 (1.5 s) |
| MP7 | 0.005 | 0.008 | 0.08 | 0.1 | 0.3 | shot 11 (0.8 s) |
| AK-12 | 0.005 | 0.012 | 0.12 | 0.1 | 0.3 | shot 11 (1.5 s) |
| M5 SCW | 0.005 | 0.01 | 0.12 | 0.1 | 0.3 | shot 13 (1.2 s) |
| Benelli M4 | 0.325 | 0.04 | 0.445 | 0.1 | 0.3 | shot 4 (3 s) |
| MP5 | 0.005 | 0.008 | 0.075 | 0.1 | 0.3 | shot 10 (0.81 s) |
| AR-15 | 0.005 | 0.01 | 0.11 | 0.1 | 0.3 | shot 12 (1.32 s) |
| AKM | 0.005 | 0.016 | 0.14 | 0.1 | 0.3 | shot 10 (1.53 s) |
| AS Val | 0.005 | 0.01 | 0.1 | 0.1 | 0.3 | shot 11 (0.9 s) |
| C14 Timberwolf | 0.002 | 0.04 | 0.1 | 0.1 | 0.3 | shot 4 (4.5 s) |
| TOZ-34 | 0.3 | 0.04 | 0.4 | 0.1 | 0.3 | not within one magazine |
| AA-12 | 0.4 | 0.03 | 0.6 | 0.1 | 0.3 | shot 8 (1.4 s) |

A spread of 0.05 means up to 0.5 m to either side at 10 m.

Data: bloom values are in `WeaponData`. Code: `Weapon.cs` (bloom), `SpreadIndicator.cs` (spread marks, on both player prefabs; color, distance and size are set there).

**Attachments that change bloom** [Planned]: see 3.7.

### 3.7 Weapon attachments [Implemented] (roadmap: January)
- **Status:** models, pickup prefabs and inventory icons exist for all attachments (see "Attachment models" below). Attachment items, fitting them in the inventory and their bonuses, attachments shown on the weapon, the Laser aim line and the Flashlight are [Implemented].
- Four slots, one attachment in each: **magazine**, **barrel**, **optic**, **handguard**. Every attachment has 3 levels. Any attachment fits every weapon that has its slot, except magazines: each ammo type (light, medium, heavy, shotgun shells) has its own magazines, and they only fit weapons that use that ammo.
- Attachments are fitted and removed in the inventory, and stay on the weapon when it is stored, dropped or picked up.
- **Inventory screen:** on each weapon's line, between its icon and its name, is one small slot per attachment slot of the weapon in it (magazine, barrel, optic, handguard). A weapon without a slot simply shows one fewer. An empty slot shows a dim symbol of what goes there, a filled slot shows the attachment's icon with a white line under it. Only weapons in the weapon slots can be changed, not weapons in the backpack.
- **Fitting:** move an attachment from the backpack onto the weapon or any of its small slots (mouse drag or gamepad pick-and-place). It always goes into its own slot. If that slot is taken, the two attachments swap places.
- **Which weapon fits:** while a player has an attachment grabbed (mouse drag or gamepad), all the small attachment slots of a weapon in their two weapon slots that cannot take it turn red. The weapon itself is not marked. It ends when the attachment is placed or put back. The same in the inventory (6.2) and in the stash (6.7). Weapons in the backpack or the stash are not marked. The layer is the `BlockedLayer` object in `Assets/UI/AttachmentSlot.prefab`.
- **Removing:** move the attachment to a backpack slot. Placed on an attachment that fits the same slot, the two swap. An attachment can also be moved straight to the other weapon.
- If a smaller magazine leaves too many rounds in the weapon, the extra rounds go back to the inventory.
- If there is no room in the backpack for the removed attachment or the extra rounds, nothing changes.
- Each attachment takes one backpack slot (stack size 1).

**Attachments on the weapon**
- A fitted attachment is shown on the weapon in the player's hands.
- It hides the original part it replaces: the magazine, the muzzle device, the iron sights, or the folding foregrip of the MP7. Parts that are one piece with the weapon stay.
- Optics sit on the top rail, grips under the handguard, the Laser and the Flashlight on the right side of the handguard. On the Benelli M4 the shell tube sits at the front end of the original tube and the spare shells on the right side of the receiver.
- Attachments can be a little bigger or smaller on each weapon, so they fit its size.
- **Barrel attachments** move the muzzle to their tip: shots, bullet trails, the muzzle flash and noise start at the new tip. The blocked muzzle rule (3.1) uses the new tip too.
- **Suppressors** shrink the muzzle flash and its light (3.1) to about 70%, 45% and 20% by level. It follows the loudness of the shot, so the AS Val always has the smallest one.
- **Laser:** a thin red line from the muzzle straight ahead. It ends at the first thing it hits, or after 1/3, 2/3 or the full `range` of the weapon (with bonuses). It shows where the weapon points, not the spread. It is hidden while the muzzle is blocked.
- **Flashlight:** makes the player's vision cone (see 7.1) wider: 60, 80 or 100 degrees by level, 45 without one. The length of the cone stays the same. It is always on while the weapon is in the player's hands and has no on/off key. Each player has their own cone. Enemies do not react to the light.
- Weapons lying on the ground show no attachments, because weapons cannot be dropped yet (see 4.3).
- Bonuses to the same stat add up. Ammo capacity rounds up. A bigger magazine is not filled by itself, the player has to reload (except at the start of a run, see 3.2).
- Maximum spread bonuses only reduce the growth above the starting spread, so the Benelli M4's first shot stays as wide as today.
- Move speed only counts while the weapon is in the player's hands, and multiplies with sprint (2.6).
- Found in the world at any level, level 3 being the rarest. Upgrading with materials comes with crafting (March, see 4.4).

**Slot roles**
- Magazine: ammo capacity and reload speed.
- Barrel: how fast spread climbs (spread added per shot, see 3.6).
- Handguard: maximum spread.
- Optic: how fast spread recovers and maximum spread.

**Slots per weapon**

| Weapon | Magazine | Barrel | Optic | Handguard |
|---|---|---|---|---|
| AK-12 | Yes | Yes | Yes | Yes |
| M5 SCW | Yes | Yes | Yes | Yes |
| MP7 | Yes | Yes | Yes | Yes |
| Benelli M4 | Yes (a longer shell tube) | Yes | Yes | Yes |
| Glock 17 | Yes | Yes | Yes | No |
| M45A1 | Yes | Yes | Yes | No |
| MP5, AR-15, AKM, C14 Timberwolf | Yes | Yes | Yes | Yes |
| AS Val | Yes | No (built-in suppressor) | Yes | Yes |
| TOZ-34 | No | No | No | Yes |
| AA-12 | No (shell tubes do not fit it) | Yes | Yes | Yes |

**Attachments**

| Slot | Attachment | Effect | Lvl 1 | Lvl 2 | Lvl 3 |
|---|---|---|---|---|---|
| Magazine | Extended mag | Ammo capacity | +25% | +50% | +75% |
| Magazine | Fast mag | Reload time | -15% | -25% | -35% |
| Magazine | Hybrid mag | Ammo capacity / reload time | +10% / -10% | +20% / -15% | +30% / -20% |
| Barrel | Compensator | Spread added per shot | -15% | -25% | -35% |
| Barrel | Long barrel | Spread added per shot / range | -8% / +10% | -12% / +20% | -16% / +30% |
| Barrel | Suppressor | Spread added per shot / noise | -5% / -20% | -8% / -35% | -10% / -50% |
| Handguard | Vertical grip | Maximum spread | -15% | -22% | -30% |
| Handguard | Horizontal grip | Maximum spread / move speed | -5% / +5% | -8% / +10% | -12% / +15% |
| Handguard | Laser | Maximum spread / aim line from the muzzle | -5% / 1/3 of range | -8% / 2/3 of range | -12% / full range |
| Handguard | Flashlight | Maximum spread / vision cone angle (45° without) | -5% / 60° | -8% / 80° | -12% / 100° |
| Optic | Red dot | Recovery per second | +30% | +60% | +100% |
| Optic | Scope | Maximum spread | -10% | -15% | -20% |
| Optic | Holographic | Recovery per second / maximum spread | +15% / -5% | +30% / -8% | +50% / -12% |

Notes: the Laser numbers are a suggestion. Range, noise and move speed are the weapon's `range`, its noise (see 5.3) and the player's move speed (see 2.2).

**Attachment models** [Implemented]: all 66 models.
- Every level of every attachment has its own model: stylized low-poly, dark metal and polymer, made in Blender, no real logos.
- Optic glass shows the level: light blue = level 1, green = level 2, orange = level 3.
- Barrel attachments have a thin green ring at level 2 and orange markings at level 3.
- The level 3 laser and flashlight have orange markings. Laser lenses are red.

| Optic | Lvl 1 | Lvl 2 | Lvl 3 |
|---|---|---|---|
| Red dot | Small open sight | Open sight with a hooded window | Tube sight on a raised mount |
| Holographic | Short sight | Long sight with a battery housing | Short sight with a magnifier flipped out 45 degrees |
| Scope | ACOG with a red light strip | Scope in a one-piece mount, with a magnification lever | Large scope with flip-up lens covers |

| Barrel | Lvl 1 | Lvl 2 | Lvl 3 |
|---|---|---|---|
| Compensator | Round, with slanted fins on top | Round, with three wide baffles | Angular, with side ports |
| Long barrel | Thin fluted barrel | Thick barrel that narrows to the front | Barrel in a vented shroud |
| Suppressor | Plain slim tube | Thick tube with slanted ridges and a toothed front | Large angular body with slots |

| Handguard | Lvl 1 | Lvl 2 | Lvl 3 |
|---|---|---|---|
| Vertical grip | Short round grip | Shaped grip with finger ridges and grey side panels | Tall curved grip with finger ridges and black side panels |
| Horizontal grip | Short angled hand stop | Angled grip with a triangular opening | Long skeleton grip with a toothed underside |
| Laser | Small single tube | Box-shaped unit with two lasers and adjustment dials | Large slanted unit with two tubes |
| Flashlight | Small light | Large light | Two lights side by side |

| Magazine | Lvl 1 | Lvl 2 | Lvl 3 |
|---|---|---|---|
| Light and medium, Extended | Ribbed magazine with a grey extension | Longer magazine with a narrow window showing the rounds | Drum magazine |
| Light and medium, Fast | Ribbed magazine with a green pull loop | Window magazine with a green pull loop | Two magazines joined by a green strap |
| Light and medium, Hybrid | As Fast, longer, with an orange loop | As Fast, longer, with an orange loop | Two longer magazines joined by two orange straps |
| Heavy, Extended | Tall smooth steel magazine | Tall ribbed steel magazine | Tall black polymer magazine |
| Heavy, Fast | Smooth steel with a green pull loop | Ribbed steel with a green pull loop | Two polymer magazines joined by a green strap |
| Heavy, Hybrid | Smooth steel with an orange pull loop | Ribbed steel with an orange pull loop | Two polymer magazines joined by two orange straps |
| Shotgun, Extended | Polymer shell tube with an orange cap | See-through shell tube | Metal shell tube with a clamp |
| Shotgun, Fast | Holder with five spare shells, orange clips | The same with black clips | The same on a metal plate with steel clips |
| Shotgun, Hybrid | Shorter level 1 tube and a holder with three shells | Shorter level 2 tube and a holder with three shells | Shorter level 3 tube and a holder with three shells |

- Light, medium and heavy magazines show one round on top. The medium ones are more curved than the light ones.
- Heavy magazines are for sniper rifles (C14 Timberwolf).

- Files: models in `Assets/Models/Attachments/<Category>/`, shared materials in `Assets/Models/Attachments/Materials/`, pickups in `Assets/Prefabs/Attachments/<Category>/`, icons in `Assets/UI/InventorySprites/`. The categories are `Optics`, `Barrel`, `Handguard` and `Magazines`. Names follow `RedDotLvl1`; magazines are `LightMag`, `MediumMag`, `HeavyMag` or `ShellTube` plus `Extended`, `Fast` or `Hybrid`, e.g. `LightMagFastLvl2`.
- 300 to 4,156 triangles each. The meshes are sized to match the weapons in the game. Pickups are single objects that lie on their side and are enlarged by the root scale (red dots 3.1, holographic 2.5, scopes 2.1, barrel attachments 2.7, handguard attachments 2.9, magazines 2.6) so they are easier to see.
- The pickups have their item data.

**Data and code:** one `AttachmentData` asset per attachment and level in `Assets/ScriptableObjects/Items/Attachments/<Category>/` (66 items), with its slot, level, bonuses and, for magazines, ammo type. Which slots a weapon has is `attachmentSlots` in its `WeaponData`. Fitted attachments are stored on the weapon's `InventoryItem`. Code: `AttachmentData.cs`, `WeaponData.cs`, `InventoryItem.cs` (attachments, ammo capacity), `InventoryManager.cs` (fitting, removing, extra rounds), `Weapon.cs` (bonuses), `WeaponController.cs`, `PlayerInput.cs` (move speed), `InventoryUI.cs` and `InventoryUISlot.cs` (slots, prefab `Assets/UI/AttachmentSlot.prefab`).

**On the weapon:** each weapon prefab has a `WeaponAttachmentView` with mount points (children of `AttachmentMounts`: position, angle and size of the attachment) and the original parts each one hides. The models to show, their mount, the point that touches the weapon and their roll (180 for the Flashlights, whose clamp is on top) are in `fittedParts` of each `AttachmentData`; the laser length is `laserLength`, the flashlight's cone is `flashlightConeAngle`. The shotgun Hybrid is shown as two models (tube and shell holder, `Assets/Models/Attachments/Magazines/Fitted/`). The laser line is `LaserSight` on each player prefab. Code: `WeaponAttachmentView.cs`, `LaserSight.cs`, `Weapon.cs` (`TryGetLaserLine`, `FlashlightConeAngle`), `PlayerVision.cs` (cone of the player).

### 3.8 Weapon durability [Partial]
- **Status:** everything except repairs is [Implemented]. Repairs are [Planned], as a later step of the stash (see 6.7).
- Only **weapons** have durability. Attachments, backpacks and other items do not.
- Durability goes from **100** (new) to **0**. It stays with the weapon when it is picked up, switched or moved to the backpack.
- **Wear:** every shot has a **25% chance** to take 1 durability point (about 400 shots from 100 to 0). A shotgun shot counts as one shot, not one per pellet.
- **Below 50:**
  - The weapon can **jam**. The chance grows evenly as durability drops: 0% at 50, up to 10% per shot near 0.
  - **Spread climbs faster:** every shot adds **1.5x** its normal spread (see 3.6). With Exhausted (2.6) the two multiply, to 2.25x. The maximum spread and recovery do not change.
- **Jam:** the shot that causes it is still fired, then the weapon cannot fire until the player does the **reload action**.
  - The reload action then **only clears the jam**. It adds no ammo; to reload, the player presses Reload again.
  - Clearing takes as long as the weapon's reload (with attachment bonuses). It works with a full magazine and without spare ammo.
  - Switching to the other weapon stops the clearing. The weapon stays jammed.
  - A weapon in the **stash** is never jammed. A jam is cleared when the weapon goes into the stash, and also on extraction.
- **At 0:** the weapon **stops working** until it is repaired: it cannot fire or reload.
- **Repairs** [Planned] only happen in the **stash** between runs, never during a run. The cost depends on the weapon's rarity (see 4.9) and how much durability is missing, paid in materials (see 4.4). Exact costs are decided later. Until repairs exist, a broken weapon stays broken.
- **Found weapons** spawn with a random durability from 30 to 100.
- **On screen:**
  - **Around the character:** the reload circle arrow with a crossed-out round inside. Full and red while the weapon in hand is jammed, white and filling while the jam is being cleared. Hidden while a consumable is being used.
  - **HUD:** a thin line under the weapon, white, red below 50. "Jammed" or "Broken" in red replaces the ammo numbers (see 6.1).
  - **Inventory and item tooltip:** durability in percent, red below 50 (see 6.2, 6.5).
- **Testing:** a weapon pickup can have a set durability instead of a random one (`Fixed Durability` on `WorldItem`, -1 = random). `TestingArea` has three such weapons: 100, 40 and 3, and one of each weapon added on 2026-12-21 (3.4) at 100.
- Data: one `DurabilityData` asset shared by all weapons (`Assets/ScriptableObjects/Items/Weapons/DurabilityData.asset`), set in each `WeaponData`. Code: `DurabilityData.cs`, `Weapon.cs` (wear, jams, spread), `InventoryItem.cs` (durability and jam of each weapon), `WorldItem.cs`, `JamIndicator.cs`, `PlayerHUD.cs`, `InventoryUI.cs`, `ItemTooltip.cs`. Icon: `Assets/UI/Icons/Jam.png`.

### 3.9 Calibrated weapons [Planned]
- Every weapon has a fixed base rarity (see 4.9). In the **stash**, a weapon can be upgraded into its **Calibrated** version.
- **Cost:** one **Balance matrix** artifact plus some epic materials (see 4.4). Exact amounts are decided later.
- A Calibrated weapon has **legendary** rarity, a **small flat bonus** to its stats and one **special ability** of its own.
- Ideas for the abilities (not decided yet):
  - Glock 17: every 5th shot in quick succession costs no ammo.
  - MP7: reloading an empty magazine is much faster.
  - M5 SCW: its shots are not heard by enemies past a set distance.
  - Benelli M4: pellets go through the first enemy.
  - AK-12: spread resets at once after a short pause in firing.
- Sizes of the flat bonus and the M45A1's ability are decided later.

---

## 4. Items and inventory

### 4.1 Item types
Defined in `ItemData.cs`: Consumable, Throwable, Weapon, Material, Ammo, Attachment.

| Type | Status |
|---|---|
| Weapon | [Implemented] |
| Ammo | [Implemented] |
| Material | [Partial]: can be collected, nothing uses them yet (crafting planned, see 4.4) |
| Consumable | [Implemented]: used from the consumable quick-use slot (see 4.5, 4.8). CPR machine not usable yet |
| Throwable | [Implemented]: frag grenade, noise-maker, molotov (see 4.7) |
| Attachment | [Implemented]: can be picked up and fitted, bonuses work, shown on the weapon (see 3.7) |
| Backpack | [Planned]: three tiers, each adds 4 backpack slots (see 4.10) |
| Artifact | [Planned]: rare legendary items, e.g. the Balance matrix used to calibrate weapons (see 3.9, 4.11) |

### 4.2 Item list
| Item | Type | Stack size | Spawns as a stack | Notes |
|---|---|---|---|---|
| Light ammo | Ammo | 50 | Yes | Pistols, MP7, MP5 |
| Medium ammo | Ammo | 30 | Yes | Rifles |
| Heavy ammo | Ammo | 20 | Yes | Sniper rifles (C14 Timberwolf) |
| Shotgun shells | Ammo | 20 | Yes | Shotguns (Benelli M4, TOZ-34, AA-12). Pickup is an open box of shells |
| Bandage | Consumable | 5 | No | Heals 2 HP per second for 10 s (20 HP in total), 2 s to use |
| Sterile bandage | Consumable | 5 | No | Heals 10 HP per second for 5 s (50 HP in total), 2 s to use |
| Basic medkit | Consumable | 4* (6) | Yes | +25 HP, 4 s* (2 s) to use |
| Advanced medkit | Consumable | 2* (4) | Yes | +100 HP* (75), 5 s* (4 s) to use |
| Chemicals | Material | 50* (20) | Yes | |
| Cloth | Material | 50* (20) | Yes | |
| Electronic components | Material | 10 | Yes | |
| Plastic parts | Material | 50* (40) | Yes | |
| Scrap metal | Material | 50* (30) | Yes | |
| New materials | Material | See 4.4 | Yes | The ten newer materials in 4.4 |
| Balance matrix | Artifact | 1 | No | [Planned] See 4.11 |
| Adrenaline shot | Consumable | 5* (3) | Yes | Sprinting costs no stamina for 8 s, and stamina refills to full (see 2.6). No speed boost. 1 s to use |
| CPR machine | Consumable | 1 | No | [Partial] Item, model and pickup exist; reviving needs downed players (2.4). 3 s to attach, then runs on its own for 10 s (see 4.5). Inventory only, not in the quick-use slot |
| Frag grenade | Throwable | 3 | No | 80 damage in a 4 m radius, 3 s fuse, heard 2x as far as a gunshot |
| Noise-maker | Throwable | 3 | No | After 1 s, a gunshot-loud noise every 1 s for 6 s where it lies |
| Molotov | Throwable | 3 | No | Breaks on impact: fire with a 2.5 m radius, 10 damage per second (ticks every 0.5 s) for 6 s. Breaking makes one noise as loud as a gunshot (half the frag grenade) |

"Spawns as a stack" is `canSpawnMultiple` on the item asset. Those pickups spawn with a random amount from 1 up to the item's stack size (for example 1 to 50 light ammo, 1 to 6 basic medkits); every other pickup (also weapons and attachments) holds one item.

\* [Planned] value change, decided 2026-12-21. The item assets still have the old value, shown in brackets, until the change is implemented.

### 4.3 Inventory [Implemented]
- **Backpack:** 12 slots (`inventorySize` on the player prefabs), items stack up to their stack size. Backpack items will add up to 12 more slots ([Planned], see 4.10).
- **Weapon slots:** 2, weapons only.
- Each player has their own inventory. Each player's inventory screen is controlled only by that player's own devices (the prefab's PlayerInput is linked to its own UI input module).
- Items can be moved/swapped between slots in the inventory screen (mouse drag or gamepad pick-and-place). An item moved to an empty slot goes to the first free slot of that list.
- Attachments are fitted to weapons here too (see 3.7).
- What a player carries at the start of a run is their **loadout**, prepared in the stash (see 6.7).
- The HUD shows the selected quick-use items (see 4.8 and 6.1). How the inventory looks: see 6.2.
- If the backpack is full, the leftover amount stays on the ground.
- Using a consumable or throwable takes it from the **smallest stack first**.
- No dropping items yet. Items can be put into loot containers (see 4.12).
- Code: `InventoryManager.cs`, `InventoryUI.cs`, `InventoryUISlot.cs`, `HotbarUI.cs`, `AmmoManager.cs`.

### 4.4 Crafting [Planned]
- Materials are crafted into weapon mods, medkits, grenades and similar items.
- Weapon **repairs** (see 3.8) and **calibration** (see 3.9) also happen in the stash and cost materials.
- Recipes and amounts are decided later.

**Materials** [Partial]: all of them exist in the game and can be picked up (rarities set on the material assets, see 4.9), but nothing uses them yet. All have an inventory icon. Stack sizes marked * are not in the assets yet (see 4.2). What each material is used for is a first idea; recipes are decided later.

| Material | Rarity | Stack size | Used for | Status |
|---|---|---|---|---|
| Cloth | Common | 50* | Crafting | In game |
| Scrap metal | Common | 50* | Crafting | In game |
| Plastic parts | Common | 50* | Crafting | In game |
| Chemicals | Uncommon | 50* | Crafting | In game |
| Electronic components | Rare | 10 | Crafting | In game |
| Duct tape | Common | 30 | Weapon repairs, grips and handguard attachments, bandages | In game |
| Light gun parts | Uncommon | 20 | Repairing light-ammo weapons (Glock 17, M45A1, MP7, MP5), light magazines | In game |
| Battery | Uncommon | 10 | Laser, flashlight, red dot and holographic sights, noise-maker, CPR machine | In game |
| Disinfectant | Uncommon | 20 | Sterile bandage, basic and advanced medkit | In game |
| Mechanical components | Uncommon | 20 | Weapon repairs, barrel attachments, scopes, CPR machine | In game |
| Steel spring | Uncommon | 20 | Magazines and shell tubes, weapon repairs, noise-maker | In game |
| Medium gun parts | Rare | 15 | Repairing medium-ammo weapons and shotguns (AK-12, M5 SCW, AR-15, AKM, AS Val, Benelli M4, TOZ-34, AA-12), medium magazines and shell tubes | In game |
| Explosive substance | Rare | 10 | Frag grenade | In game |
| Heavy gun parts | Epic | 10 | Repairing heavy-ammo weapons (C14 Timberwolf), heavy magazines | In game |
| Processor | Epic | 5 | Weapon calibration (epic material, with the Balance matrix), level 3 optics and lasers, CPR machine | In game |

- **Material models:** low-poly models made in Blender for the ten new materials and new ones for Scrap metal, Plastic parts and Electronic components (these three replace the old model, cylinder and cube). The three gun parts share one case with a gear on the lid: green for light, teal for medium, orange for heavy. Cloth and Chemicals keep their old models.
- **Material inventory icons:** renders of the same models (1920x1080, transparent background) in `Assets/UI/InventorySprites/`, named like the item asset (Scrap metal: `MetalScrap.png`, redone for the new model).
- Files: models and materials in `Assets/Models/<Name>/`, pickups in `Assets/Prefabs/Crafting_Mat/`, items in `Assets/ScriptableObjects/Items/Materials/`.

### 4.5 Consumables [Partial] (roadmap: January)
- Consumables: bandage, sterile bandage, basic medkit, advanced medkit, adrenaline shot (free sprinting, see 2.6) and CPR machine.
- **Bandages** [Implemented]: used from the consumable quick-use slot like medkits (2 s to use). Instead of healing at once, they heal over time: the bandage 2 HP per second for 10 s (20 HP), the sterile bandage 10 HP per second for 5 s (50 HP). Bandage is common, sterile bandage uncommon, stack size 5. Taking damage cancels the 2 s of applying, but does not stop the healing once it has started. A second bandage of either kind replaces the running one and starts its own time from the beginning; they do not add up.
- **New values** [Planned] (decided 2026-12-21, not in the assets yet): basic medkit stack 4, 4 s to use, rare; advanced medkit +100 HP, 5 s to use, stack 2, epic; adrenaline shot stack 5.
- **Consumable slot:** see 4.8. The consumable slot shows which consumable will be used.
- **Using a consumable** takes a short time and is interrupted if the player takes damage, so healing mid-fight is a risk.
- **CPR machine** [Partial]: item, model and icon exist, reviving is [Planned] (replaces the revive injection): a chest-compression machine that revives a downed partner (see 2.4) by itself.
  - **Inventory only:** [Implemented]. It never shows in the consumable quick-use slot and cannot be used from it.
  - **Applying:** go near the downed partner and press the "Revive" prompt (see 2.4).
  - **Attaching:** after pressing, stay next to the partner for 3 s. The player cannot shoot during this. Taking damage or moving away cancels it, and the machine is not used up.
  - **Running:** it then works on its own for 10 s. The other player is free to move and fight. A progress circle above the downed player shows the time left.
  - **Noise:** it makes noise that attracts nearby enemies, so the partner has to be defended.
  - **Interruption:** an enemy hit on the downed player pauses the machine for 2 s. Progress is never lost. The downed player cannot be dragged while it runs.
  - **Completion:** the player gets up with 30 HP and the machine is used up.
  - **Both down:** a machine that is already running keeps going, so it can still save the run.
  - **Stack size:** 1, because it is bulky and powerful.
- Some stack sizes will be configured later.
- **How it works now:**
  - Press UseConsumable to use the consumable selected in the quick-use slot. A progress circle fills while using: the same circle arrow as reloading, with a medical cross inside.
  - While using, the player **can move** but **cannot shoot**.
  - Taking any damage except poison (see 6.3) cancels the use; nothing is used up. One item is taken from the backpack only when the use finishes.
  - Medkits heal by `healthAdd`, up to max HP. A medkit cannot be used at full health.
  - Bandages (effect `HealOverTime`) heal `healPerSecond` for `effectDuration` seconds, in steps of 0.5 s, up to max HP. A bandage cannot be used at full health. The running healing is not shown as a status effect on the HUD.
  - **Bandage models:** stylized low-poly, made in Blender, pickups are single objects (mesh on the root, scale 4).
    - Bandage: white elastic roll with thin stripes, its loose end lying on the ground with two metal clips, about 0.55 m long, 552 triangles (`Assets/Models/Bandage/`, pickup `Bandage.prefab`).
    - Sterile bandage: white roll closed with two metal clips, under clear plastic on a blue hanging card with a white label, about 0.5 m long, 836 triangles (`Assets/Models/SterileBandage/`, pickup `SterileBandage.prefab`). The plastic uses a transparent material.
  - **Bandage inventory icons:** renders of the same models, `Bandage.png` and `SterileBandage.png` in `Assets/UI/InventorySprites/`.
  - **Medkit models:** stylized low-poly, made in Blender, both olive green with an orange zip pull or cords and no lettering. They lie on the ground with the symbol facing up and differ in size, shape and symbol. Pickups are single objects (mesh on the root, scale 4).
    - Basic medkit: small zip pouch with a white cross, about 0.65 m wide, 1,416 triangles (`Assets/Models/BasicMedkit/`, pickup `BasicMedkit.prefab`).
    - Advanced medkit: large paramedic pack with a slanted pocket, handle and a white six-pointed medical star, about 1.1 m long, 1,788 triangles (`Assets/Models/AdvancedMedkit/`, pickup `AdvancedMedkit.prefab`).
  - **Medkit inventory icons:** renders of the same models, `BasicMedkit.png` and `AdvancedMedkit.png` in `Assets/UI/InventorySprites/`, set as `icon` in `BasicMedkit.asset` and `AdvancedMedkit.asset`.
  - **Adrenaline** (effect `FreeSprint`): no speed boost. For `effectDuration` (8 s) sprinting costs no stamina, and using it refills stamina by `staminaAdd` (100, so to full) and ends Exhausted (see 2.6). Using another one restarts the timer.
  - CPR machine: can be picked up and carried, but reviving is [Planned] and needs 2.4 (co-op death). Item: `CprMachine.asset` (effect `Revive`).
  - **CPR machine model:** a low-poly chest-compression arch (made in Blender, 1072 triangles, `Assets/Models/CprMachine/`): dark back board with a grey pad, light grey arch with dark joints, orange feet and trim, control panel with a green screen, piston with a suction cup. One mesh, so the piston does not move yet. The pickup `CprMachine.prefab` is a standalone single object (mesh on the root, scale 1.4, about 0.9 m wide).
  - **CPR machine inventory icon:** a render of the same model: `Assets/UI/InventorySprites/CprMachine.png`.
  - Values (`effect`, `useTime`, `healthAdd`, `healPerSecond`, `staminaAdd`, `effectDuration`) live in the `ConsumableData` assets.
  - **Adrenaline model:** a low-poly auto-injector pen (made in Blender, 504 triangles, `Assets/Models/Adrenaline/`): light grey body, dark collar and clip, blue button, amber liquid window, orange band. The pickup `Adrenaline.prefab` is a standalone single object like the throwable pickups (mesh on the root, scale 4, about 0.6 m long) and lies on the ground with the window facing up.
  - **Adrenaline inventory icon:** a render of the same model: `Assets/UI/InventorySprites/Adrenaline.png`, set as `icon` in `Adrenaline.asset`. It is shown in the inventory and the consumable quick-use slot.
- Code: `ConsumableUser.cs`, `ConsumableUseIndicator.cs`, `ConsumableData.cs`, `PlayerInput.cs` (`Heal`, `OnDamaged`), `WeaponInput.cs` (no firing while using), `StatusEffects.cs` (adrenaline on the HUD, see 6.3).

### 4.6 Picking up [Implemented]
- The closest item within the interaction radius is highlighted with an outline.
- Press Interact to pick it up.
- An item hidden by the fog of war (for example behind a wall) cannot be highlighted or picked up (see 7.1).
- **Can't pick up:** [Implemented]. If the highlighted item cannot be picked up, its outline turns red. For now "cannot be picked up" means the inventory has no room for any of the item (for a weapon: weapon slots and inventory both full; for anything else: inventory full and no unfilled stack of the same item).
- **Item tooltip:** [Implemented]. The highlighted item also shows a tooltip next to it on screen, see 6.5.
- **Models:** every model used by a pickup has Read/Write on in its import settings, because the outline reads the mesh when the item appears. Without it the outline is missing or broken when the level is loaded from the menu, and in a built game.
- Code: `InteractionManager.cs`, `WorldItem.cs`.

### 4.7 Throwables [Implemented] (roadmap: January)
- Throwables: frag grenade, noise-maker and molotov.
- **Throwable slot:** see 4.8. The throwable slot shows which throwable will be thrown.
- Press the throw button to aim, move the landing point with the mouse or right stick, press Fire to throw; press the throw button again to cancel. The throw arc and the impact area are shown while aiming.
- The fuse starts when the throwable is thrown.
- Explosions and molotov fire hurt **both players** (friendly fire), not only enemies.
- Explosions alert enemies from farther away than gunshots (see 5.3).
- **How it works now:**
  - Press Throw to start aiming. While aiming, **Fire does not shoot**: pressing Fire (left mouse / RT) throws at once. After the throw the gun does not shoot until Fire is released and pressed again.
  - **Landing point, mouse:** it follows the cursor on the ground.
  - **Landing point, gamepad:** it starts in front of the player, halfway between the shortest and longest throw. The right stick moves it (12 m/s at full tilt) and it stays where it is on the ground when the stick is released. The player turns to face it.
  - The landing point always stays between `minThrowDistance` and `maxThrowDistance` from the player, also while the player walks.
  - **Arc and impact marker:** a green arc shows the flight, and an orange-red marker on the ground shows where it lands. The marker is a lightly filled circle with a small dot in the middle. Its outer ring is the real effect `radius`; the noise-maker has no radius and gets a small 0.5 m marker. If something (a wall, an enemy) is in the way, the arc stops there and the marker is shown on the ground below. Each player has their own arc and marker.
  - Press Throw again while aiming to **cancel**: nothing is thrown or used up.
  - **Landing:** throwables with a fuse (frag grenade, noise-maker) keep only `landingSpeedKept` (15%) of their speed at the first ground hit and roll only a little, so they go off close to the marker.
  - **Spin:** a thrown item tumbles end over end in the throw direction at `spin` degrees per second, randomly 20% faster or slower each throw (frag grenade and noise-maker 360, molotov 540).
  - It is thrown at a 45 degree angle (steeper if the landing point is higher than the player's hand) with exactly the speed needed to reach the landing point.
  - One item is taken from the backpack when it is thrown.
  - Cannot aim or throw while using a consumable, and cannot use a consumable while aiming.
  - Thrown items are physics objects (they bounce and roll) and do not collide with the player who threw them.
  - **Frag grenade:** after `fuseTime` it explodes: `damage` to everything with health within `radius` (players and enemies, full damage, walls do not block it), and a noise with `noiseLoudness`.
  - **Noise-maker:** after `fuseTime` it makes a noise with `noiseLoudness` every `effectInterval` seconds for `effectDuration` seconds, from where it lies, then disappears. Enemies that are not chasing go to investigate it (5.3).
  - **Molotov:** `triggerOnImpact`: it breaks on the first thing it hits (the fuse is not used) and leaves a fire on the ground below. Breaking makes one noise with `noiseLoudness` (1, half the frag grenade's 2); the fire itself is silent. The fire deals `damage` per second to everything with health within `radius` (players and enemies), in ticks every `effectInterval` seconds, for `effectDuration` seconds.
  - Placeholders: without a `projectilePrefab` a small sphere is thrown; the explosion is a short orange sphere the size of the blast; the fire is a flat orange disc.
  - **Molotov model:** a low-poly glass bottle with a rag stuffed in the neck and a label (made in Blender, 326 triangles, `Assets/Models/Molotov/Molotov.fbx`). Materials: semi-transparent green glass (URP Lit, transparent, both sides rendered), off-white rag, pale label (`Assets/Models/Molotov/Materials/`). It is shown at four times real size (1.2 m tall). It is used for the thrown molotov (`MolotovProjectile.prefab`, set as `projectilePrefab` in `Molotov.asset`, capsule collider) and for the molotov pickup lying in the world (`Molotov.prefab`, the bottle stands upright).
  - **Molotov inventory icon:** a render of the same model in the style of the other item icons (1920x1080, transparent background): `Assets/UI/InventorySprites/Molotov.png`, set as `icon` in `Molotov.asset`.
  - **Frag grenade model:** a low-poly olive egg-shaped grenade with a yellow band, a metal fuse, lever and pin ring (made in Blender, 320 triangles, `Assets/Models/FragGrenade/`). Thrown as `FragGrenadeProjectile.prefab` (sphere collider, so it rolls); the pickup `FragGrenade.prefab` shows the model upright. Icon: `Assets/UI/InventorySprites/FragGrenade.png`.
  - **Noise-maker model:** a low-poly olive canister with two light bands, a metal top, lever and pin ring (made in Blender, 396 triangles, `Assets/Models/NoiseMaker/`). Thrown as `NoiseMakerProjectile.prefab` (capsule collider); the pickup `NoiseMaker.prefab` shows the model upright. Icon: `Assets/UI/InventorySprites/NoiseMaker.png`.
  - Like the molotov, both are shown at four times real size (frag grenade about 0.34 m, noise-maker about 0.55 m tall) and set as `projectilePrefab` and `icon` in their `ThrowableData` assets.
  - The three throwable pickups (`Molotov.prefab`, `FragGrenade.prefab`, `NoiseMaker.prefab`) are standalone prefabs (no longer variants of `BasicMedkit`): an unrotated root on the Interact layer holding `WorldItem`, a trigger `BoxCollider` fitted to the model and `Outline`. Each is a single object: the mesh sits on the root, at scale 4. The thrown `<Name>Projectile.prefab` roots are also at scale 4.
  - Values live in the `ThrowableData` assets (`Assets/ScriptableObjects/Items/Throwable/`).
- Code: `ThrowController.cs`, `ImpactMarker.cs`, `Throwable.cs`, `AreaDamage.cs`, `FireArea.cs`, `ThrowableData.cs`, `QuickUseInput.cs`, `WeaponInput.cs` (Fire throws while aiming), `PlayerInput.cs` (mouse / right stick move the landing point).

### 4.8 Quick-use slots [Implemented] (roadmap: January)
- There are **two slots**: one for **throwables** and one for **consumables**.
- The **CPR machine** is a consumable but is left out of the consumable slot (see 4.5).
- The slots **do not hold items**. They only show an item type the player has in the inventory; using it takes one from the inventory.
- Each slot has its **own swap keybind** (cycles through the matching items in the inventory) and its **own use keybind**.
- That is four keybinds in total: swap throwable, use (throw) throwable, swap consumable, use consumable. All four need keyboard + mouse and gamepad bindings.
- Bindings: swap throwable **T / D-pad right**, throw **G / RB**, swap consumable **C / D-pad left**, use consumable **Q / Y** (see 2.5).
- The slot shows the selected item's icon and the **total amount** the player has across all stacks. A small triangle in the item's rarity colour sits in the bottom right corner of the icon (see 4.9).
- The selection stays while the player still has that item; when it runs out, the first matching item in the backpack is selected (backpack order). With none, the slot is empty.
- Swapping cycles through the different items of that type in backpack order.
- Code: `QuickUseSlots.cs` (selection, per player), `QuickUseInput.cs` (input), `HotbarUI.cs` / `HotbarUISlot.cs` (display), `InventoryManager.RemoveFromInventory` / `CountItem`.

### 4.9 Rarity [Partial]
- **Every item** has a rarity. There are five, each with its own colour:

| Rarity | Colour | Used for |
|---|---|---|
| Common | Gray | Common materials and basic usable items (e.g. the bandage) |
| Uncommon | Green | Usable items and materials |
| Rare | Blue | Usable items and materials |
| Epic | Purple | Usable items and materials |
| Legendary | Orange | Only a few artifacts and Calibrated weapons (see 3.9, 4.11) |

- Usable items (weapons, ammo, consumables, throwables, attachments, backpacks) can be any rarity from common up (changed 2026-12-21; before, they had to be uncommon or higher).
- **Where the colour shows:** [Implemented]. A small triangle in the bottom right corner of the item's inventory slot (see 6.2) and of the icon in the HUD quick-use slots (see 4.8, 6.1), and next to the item type in the pickup tooltip (see 6.5).
- **Colours:** [Implemented]. Common `#9A9A9A`, uncommon `#4CAF50`, rare `#3D8BF2`, epic `#A64DF0`, legendary `#F28C28`. Kept in one asset, `Assets/ScriptableObjects/UI/RarityColors.asset`, used by all slots and tooltips.
- **Data:** each item asset has a `rarity` field (`ItemData.rarity`). `None` means no rarity and no colour; nothing in the game is left on `None` now.

**Rarity per item** [Implemented] for every item already in the game (weapons, ammo, consumables, throwables, all 66 attachments by their level, materials). Calibrated weapons, backpacks and artifacts do not exist yet.

| Items | Rarity |
|---|---|
| Glock 17, M45A1, MP7, MP5, AR-15, TOZ-34 | Uncommon |
| M5 SCW, Benelli M4, AKM | Rare |
| AK-12, AS Val, C14 Timberwolf, AA-12 | Epic |
| Calibrated version of any weapon | Legendary |
| All ammo | Uncommon |
| Bandage | Common |
| Sterile bandage | Uncommon |
| Basic medkit | Rare [Planned] (asset: Uncommon) |
| Adrenaline shot | Rare |
| Advanced medkit | Epic [Planned] (asset: Rare) |
| CPR machine | Epic |
| Noise-maker, molotov | Uncommon |
| Frag grenade | Rare |
| Attachments level 1 / 2 / 3 | Uncommon / Rare / Epic |
| Backpack tier 1 / 2 / 3 | Uncommon / Rare / Epic |
| Materials | See the table in 4.4 |
| Artifacts | Legendary |

- Weapon rarities are fixed for now and may change. The M45A1 is put with the other pistol as uncommon (assumption). The test weapons (TestGun, TestRifle) were deleted.
- Code: `ItemData.cs` (`ItemRarity`, `rarity`), `RarityColors.cs` (colour per rarity, tint over a background), `InventoryUISlot.cs`, `HotbarUISlot.cs`, `ItemTooltip.cs`.

### 4.10 Backpacks [Planned]
- The backpack has **12 slots** without a backpack item.
- There are **three tiers** of backpack. Each tier gives **4 extra slots**, so the best backpack gives 24 slots in total.
- Rarity: tier 1 uncommon, tier 2 rare, tier 3 epic.
- How a backpack is worn, found or crafted, and what happens to it on death, is decided later. The inventory screen (6.2) must grow to show up to 24 slots.

### 4.11 Artifacts [Planned]
- A few rare, **legendary** items.
- Artifacts are their own item type, not materials.

| Artifact | Rarity | Stack size | Kind | Effect |
|---|---|---|---|---|
| Balance matrix | Legendary | 1 | Crafting | Used in the stash, together with some epic materials, to turn a weapon into its Calibrated version (see 3.9) |

- A few other artifacts give **passive bonuses**. Which ones and what they do is decided later.

### 4.12 Loot containers [Partial]
Containers placed in a level hold random loot that players search for. Six types to begin with. Everything below works in the game with its own models; it has not been playtested yet. All numbers are starting points to tune in playtests.

| Container | What is inside | Heard within |
|---|---|---|
| Small weapon case | 1 handgun or SMG, 1 stack of random ammo, 35% chance of an attachment | 5 m |
| Big weapon case | 1 rifle, sniper or shotgun, 1 stack of random ammo, 35% chance of an attachment | 10 m |
| Small medical cabinet | 1 to 2 kinds of bandages and adrenaline | Silent |
| Big medical cabinet | 2 to 3 kinds of medkits, bandages and adrenaline | Silent |
| Toolbox | 2 to 3 stacks of mechanical and electronic materials, sometimes gun parts | Silent |
| Supply box | 2 to 3 stacks of basic materials and ammo, sometimes a throwable | Silent |

**Searching**
- The closest container in interact range is highlighted like an item (see 4.6). If an item is closer, the item is highlighted instead. The tooltip (6.5) shows the container's name and what Interact does: `[E] Search`, or `[E] Open` once everything in it has been found.
- **Press Interact** and the loot window opens at once. Opening it cancels aiming a throwable.
- The slots are then searched **one by one**, from left to right. Every slot takes **1.5 s**, the same in all containers. Only slots with an item in them take time.
- The slot being searched shows a **loading circle** that fills up. Then the item takes its place. Slots that are still waiting show a dim `?`. A slot without an item looks empty.
- A revealed item stays visible for both players, also after the container is closed and opened again.
- Revealed items can be taken while the search goes on.
- Closing the window stops the search. Next time it goes on with the slot that was not finished, from the start of that slot.
- A weapon case makes **one noise** when it is opened for the first time (see 5.3): loudness 0.125 for the small case and 0.25 for the big case, which is 5 m and 10 m for enemies with a hearing range of 40 m. The other containers are silent.
- The contents are rolled once per container and do not change when it is closed and opened again.

**Loot window**
- The player's inventory screen opens (see 6.2) with an extra **container row** above the weapon lines: the container's name and **4 slots** with icon, amount and rarity corner.
- **Take one:** click a slot, or press South (A / Cross) on a gamepad, and the item goes to the first free place. With a mouse it can also be dragged to a chosen slot.
- **Take all:** R / West (X / Square). Only revealed items are taken, and what does not fit stays in the container.
- **Put back:** the player's own items can be moved into the container, also to make room in a full backpack. On an occupied slot the two items swap. A slot that is not searched yet cannot be used. An attachment fitted to a weapon has to go to the backpack first. A weapon keeps its rounds, durability and attachments.
- **Closing:** ToggleInventory (Tab / D-pad down) closes it. Taking damage (except poison) closes it too.
- The player cannot move or shoot while the window is open, as in the normal inventory.
- Taking an item does not move the others to different slots.
- An opened container stays visibly open. An empty one can still be opened to put items in; its tooltip says `EMPTY`.
- **Two players:** only one player can have a container open at a time. The other player's tooltip says `In use`. The other player can keep playing.

**Contents**
- No item is rolled twice in one container.
- Stacks are small and set per container, not the random 1 to full stack of pickups on the ground (see 4.2). They are never bigger than the item's stack size.
- A weapon has random rounds and durability, like any found weapon (see 3.2, 3.8).

*Weapon cases*

| Case | Weapon chances |
|---|---|
| Small | Glock 17, M45A1, MP7, MP5: 25% each (all uncommon) |
| Big | Uncommon 55% (AR-15, TOZ-34), rare 33% (M5 SCW, AKM, Benelli M4), epic 12% (AK-12, AS Val, C14 Timberwolf, AA-12). Weapons of the same rarity are equally likely |

- The ammo is a random kind, 25% each; it does not have to fit the weapon in the case. Light 10 to 25, medium 8 to 15, heavy 3 to 8, shotgun shells 4 to 10.
- The attachment can be any attachment; it does not have to fit the weapon in the case. Level 1 70%, level 2 25%, level 3 5%.

*Medical*

| Item | Small medical cabinet | Big medical cabinet | Amount |
|---|---|---|---|
| Bandage | 50% | 30% | 1 to 3 |
| Sterile bandage | 30% | 25% | 1 to 2 |
| Basic medkit | n/a | 25% | 1 |
| Adrenaline shot | 20% | 12% | 1 |
| Advanced medkit | n/a | 8% | 1 |

*Toolbox and supply box*

| Item | Toolbox | Supply box | Amount |
|---|---|---|---|
| Scrap metal | 22% | 18% | 3 to 8 |
| Duct tape | 18% | n/a | 2 to 5 |
| Mechanical components | 18% | n/a | 1 to 4 |
| Steel spring | 14% | n/a | 1 to 4 |
| Battery | 10% | n/a | 1 to 2 |
| Electronic components | 8% | n/a | 1 to 2 |
| Light gun parts | 6% | n/a | 1 to 2 |
| Medium gun parts | 3% | n/a | 1 |
| Heavy gun parts | 1% | n/a | 1 |
| Cloth | n/a | 20% | 3 to 8 |
| Plastic parts | n/a | 18% | 3 to 8 |
| Chemicals | n/a | 12% | 2 to 5 |
| Disinfectant | n/a | 8% | 1 to 3 |
| Ammo (any of the four kinds) | n/a | 18% | As in the weapon cases |
| Throwable (noise-maker 45%, molotov 40%, frag grenade 15%) | n/a | 6% | 1 |

- The chances are per roll. A container rolls once for each kind or stack it holds.
- **Not in any container for now:** processor, explosive substance, CPR machine and Balance matrix. Where they are found is decided later.

**Look and placing**
- Stylized low-poly. Each type has its own shape and accent colour, so it can be recognised from above.

| Container | Look | Opening | Size (width x depth x height) |
|---|---|---|---|
| Small weapon case | Black hard case, orange detail on the handle | Lid folds back; pistol and 2 magazines cut out of grey foam | 1.0 x 0.7 x 0.4 m |
| Big weapon case | Long black ribbed case, orange latches | Lid folds back; rifle and 3 magazines cut out of grey foam | 1.9 x 0.6 x 0.4 m |
| Small medical cabinet | White metal cabinet, green cross on top, plain door with a lock | One door | 0.75 x 0.3 x 1.0 m |
| Big medical cabinet | Tall white cabinet, green cross on top, two glass doors, the left one shattered | Two doors | 1.3 x 0.5 x 2.0 m |
| Toolbox | Red tool trolley on wheels, black frame and top | Six drawers slide out, the lower ones farther | 1.0 x 0.6 x 1.1 m |
| Supply box | Dark grey tote, orange latches and corners | Lid folds back | 1.2 x 0.8 x 0.8 m |

- The lid, doors or drawers move in 0.3 s when the container is opened for the first time. The loot window does not wait for them.
- Open weapon cases are empty, with only the cut-outs. The other containers show 3 items inside. These are decoration: they do not match the rolled loot and do not disappear when it is taken.
- Containers block bullets, and enemies walk around them. Open lids, doors and drawers do not block anything.
- Models and materials are in `Assets/Models/LootContainers/`, prefabs in `Assets/Prefabs/LootContainers/`. One of each stands in `TestingArea`, left of the spawn.
- Containers are solid objects placed by hand in a level. With the fog of war (see 7) they are hidden until a player sees them.
- The contents, chances, amounts and loudness are in one asset per container type in `Assets/ScriptableObjects/LootContainers/`. The time per slot is in `LootSearch.asset` in the same folder, shared by all containers.
- Code: `LootContainerData.cs` (settings and rolling the loot), `LootSearchData.cs` (time per slot), `LootContainer.cs` (on the container), `ContainerSearcher.cs` (on the players), `InteractionManager.cs`, `ItemTooltip.cs`, `InventoryManager.cs`, `InventoryUI.cs`, `InventoryUISlot.cs`, `PlayerInput.cs`.

---

## 5. Enemies

### 5.1 Enemy list
Values from `Assets/ScriptableObjects/Enemies/`.

| Enemy | HP | Speed | Damage | Attack range | Attack cooldown (s) | Detection range | Lose range | Hearing range | Wander radius | Wander wait (s) | Turn speed |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Walker (melee) | 200 | 5 (2.5 when wandering) | 25 | 1.5 | 2 | 20 | 22 | 40 | 30 | 2.5 | 1 |
| Runner (melee) | 150 | 9 (4.5 when wandering) | 10 | 1.5 | 1 | 20 | 22 | 40 | 30 | 2.5 | 8 |
| Spitter (ranged) | 120 | 4 (2 when wandering) | 15 | 12 | 2.5 | 20 | 22 | 40 | 30 | 2.5 | 8 |
| Screamer (no attack) | 100 | 6 (3 when wandering) | 0 | n/a | n/a | 20 | 22 | 40 | 30 | 2.5 | 8 |
| Brute (melee) | 800 | 3.5 (1.75 when wandering) | 30 (charge 50) | 2.5 | 2.5 | 20 | 22 | 40 | 30 | 2.5 | 8 |
| Bloater (bursts) | 150 | 3 (1.5 when wandering) | 40 (burst) | n/a | n/a | 20 | 22 | 40 | 30 | 2.5 | 8 |
| Dummy target | 100 | 0 | 0 | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a |

What the Runner, Spitter, Screamer, Brute and Bloater do is in 5.4. All their numbers are starting points to tune in playtests.

### 5.2 Enemy behaviour [Implemented]
State machine with 3 states (`EnemyAI.cs`):
- **Wander:** walk to a random point within `wanderRadius`, wait `wanderCooldown` seconds, repeat. Moves at half speed (`wanderMovementSpeedMultiplier`).
- **Investigate:** walk at half speed to the place a noise was heard, wait `wanderCooldown` seconds there, then go back to wandering.
- **Chase:** when a player enters the detection radius, run at the closest player and attack in melee range. The enemy keeps chasing a player until they are farther than `loseRange` (22 m for the Walker, 2 m more than its detection range), and returns to wandering when every player is that far away.
- Detection is a sphere of `detectionRange` around the enemy: it notices players **through walls**, there is no line-of-sight check yet. The range stays the same when an enemy's prefab is scaled.
- **Line of sight:** [Planned]. Enemies should only notice players they can see, to go with the fog of war and vision cones (see 7.1). Details are decided later.
- Enemies die (are destroyed) at 0 HP.
- Loot drops: [Planned]. What an enemy drops depends on its type.

### 5.3 Noise system [Implemented]
- Gunshots emit a noise at the shooter's position. A suppressor lowers its loudness by 20%, 35% or 50% (see 3.7). Each weapon has its own base loudness (`noiseLoudness` in `WeaponData`): 1 for all weapons except the AS Val, which has 0.5 because of its built-in suppressor (see 3.4).
- Every enemy within its hearing range that is not already chasing goes to investigate.
- **Explosions:** [Implemented]. Every noise has a loudness; an enemy hears it within `investigateRange x loudness`. Gunshots have loudness 1 without a suppressor (AS Val 0.5), the frag grenade 2, the molotov breaking 1 (see 4.7).
- **Weapon cases:** [Implemented]. A weapon case makes a quiet noise when it is opened for the first time (loudness 0.125 small, 0.25 big, see 4.12).
- Code: `NoiseSystem.cs`.

### 5.4 Runner, Spitter, Screamer, Brute and Bloater [Implemented]
All five wander, investigate noises and notice players like the Walker (5.2). They differ in what they do once they notice a player. All five have their own models.

- **Runner:** chases like the Walker, with less health and damage but much faster. It is as tall as the Walker (2 m). Its speed (9) is above walking (7) and below sprinting (10.5), so getting away from it costs stamina. It is placed in packs of about 3; there is no extra pack logic, the pack notices a player together because its members stand close to each other.
  - **Attack:** a slash with its right claw. The claw lands 0.2 s after the swipe starts (`attackHitDelay`). A player who is out of its reach (1.5 m) by then is not hit. It keeps up with the player during the swipe (`RunnerAI.cs`), so walking away does not dodge it, but sprinting does. It stops 1.3 m from a player who stands still.
  - **Death:** it collapses forward, and its vials and claws go dark. The body stays for 3 s (`corpseTime`), then disappears. It does not block players or bullets.
  - **Look:** a low, hunched creature under a dark armor shell that runs from its snout to a pointed tail. Red glowing eye slits, a red mouth with teeth, robot front arms with big hooked claws that have a glowing red edge, and natural back legs. Three glowing orange vials on each side feed its legs and arms through tubes.
  - **Model:** low-poly, made in Blender, about 6,300 triangles, about 2 m high and 3 m long, with a 21-bone skeleton (`Assets/Models/Runner/Runner.fbx`). Nine URP/Lit materials in `Assets/Models/Runner/Materials/`.
  - **Hitbox:** 13 low-poly pieces on the bones, like the Brute's (`Assets/Models/Runner/RunnerCage.fbx`, 651 triangles): head, chest, hips with tail, and on each side upper arm, forearm, claw, thigh and shin. The tubes and back feet do not count. Every part takes the same damage. It also blocks players, except for the head, arms and claws: they pass through players, so a swipe does not push its target out of reach.
  - **Animations:** idle, walk, run, attack and death (`Assets/Models/Runner/Runner_Animations.fbx`, played by `Runner.controller`). They are made for its current numbers (walk 4.5 m/s, run 9 m/s, 0.2 s claw hit), so big changes to those need the clips adjusted.
- **Spitter:** comes to about 10 m from the closest player (`preferredDistance`), backs away when the player is closer than 7 m (`retreatDistance`), and keeps facing the player.
  - Spits acid when the player is within its attack range (12 m) and nothing solid is in the way. Without a clear line it walks closer.
  - The acid flies straight at 16 m/s (`projectileSpeed`), aimed at where the player is when it spits, so it can be sidestepped. It damages and poisons the first player it hits (see Poison in 6.3), passes through other enemies without hurting them, and ends on walls.
  - There is no warning: the acid leaves the moment it attacks. In the same moment its mouth snaps wide open, its head jerks up and its acid glows up to four times brighter for half a second. It can spit while it walks or backs away. The acid starts at a fixed point in front of its mouth (about 2.2 m high).
  - **Acid model:** one wide green band wound like a drill around a glowing yellow core, about 1.8 m long and 0.5 m wide (`Assets/Models/Acid/Acid.fbx`, about 720 triangles, low-poly, made in Blender). It spins 2.5 times per second as it flies and sheds small droplets that fall, shrink and disappear within about half a second (`AcidDroplets.prefab` in `Assets/VFX/`). The spin and the droplets are only looks: droplets do no damage. The tail grows to full length in the first 0.1 s, so it does not stick through the Spitter's head.
  - It has no close attack; its claws are only for looks.
  - **Death:** it rears up and collapses onto its belly, and the glow goes out. The body stays for 3 s (`corpseTime`), then disappears. It does not block players or bullets.
  - **Look:** a thin, pale, hunched body with an open belly and very long arms with dark claws. Its head is a hollow shell without eyes, with one big round mouth full of teeth. Four small acid canisters are stuck into its back. Above them four glowing hoses come out of the flesh and run into its cheeks, two on each side. Below the knees its legs are mechanical, each with a glowing hose.
  - **Model:** low-poly, made in Blender, about 9,000 triangles, about 2.6 m high (the prefab is scaled by 1.5), with a 24-bone skeleton (`Assets/Models/Spitter/Spitter.fbx`). The lower half of the head opens like a jaw. Twelve URP/Lit materials in `Assets/Models/Spitter/Materials/`; the glowing parts have their own (`Spitter_Acid`).
  - **Hitbox:** 13 low-poly pieces on the bones, like the Brute's (`Assets/Models/Spitter/SpitterCage.fbx`, 678 triangles): head, torso, hips, and on each side upper arm, forearm, thigh, shin and foot. The pieces are 3 to 7 cm bigger than the model, most of all around the thin steel rods above the feet. The hoses, canisters and fingers do not count. Every part takes the same damage. It also blocks players, except for the head and arms.
  - **Animations:** idle, walk, walk backwards, spit and death (`Assets/Models/Spitter/Spitter_Animations.fbx`, played by `Spitter.controller`). The spit moves only the upper body. The walks are made for its current speed (4 m/s, and half of that when it wanders), so big changes to it need the clips adjusted.
- **Screamer:** does not attack. When it notices a player it stops and winds up for 3 s (`screamWindup`), then screams once with loudness 2 (`screamLoudness`), so enemies with the normal hearing range of 40 m hear it from 80 m and come to investigate (5.3).
  - Killing it during the windup, or getting out of its lose range, prevents the scream.
  - The noise goes out at the start of the scream. It then stands still for 1.2 s with its mask open (`screamDuration`), even if the player is already gone.
  - After the scream it runs away from the closest player. Once it has lost every player it wanders again, and it can scream again the next time it notices one.
  - Warning: during the windup it crouches, lowers its head and shakes harder and harder, while its chest speaker, eyes and other glowing parts get up to six times brighter. Its mask starts to crack open at the end. Then its head snaps up and the mask splits in two for the scream.
  - **Death:** its legs give way and it drops to the ground, and the glow goes out. The body stays for 3 s (`corpseTime`), then disappears. It does not block players or bullets.
  - **Look:** flesh and steel, like the Brute. A thin, hunched body on four long steel blades, a spiked back, a glowing yellow speaker in its chest, and a white mask with black eye sockets on a long neck. Under the mask is a glowing red throat with teeth, visible only when the mask is open.
  - **Model:** low-poly, made in Blender, about 7,500 triangles, about 3.3 m to the top of the mask, with a 22-bone skeleton (`Assets/Models/Screamer/Screamer.fbx`). Each half of the mask has its own bone. Nine URP/Lit materials in `Assets/Models/Screamer/Materials/`.
  - **Hitbox:** 15 low-poly pieces on the bones, like the Brute's (`Assets/Models/Screamer/ScreamerCage.fbx`, 742 triangles): head with mask, neck, chest, belly, hips, and on each side the two parts of the front leg and the three parts of the back leg. Because it is so thin, the pieces are 5 to 9 cm bigger than the model. The spikes and hoses do not count. Every part takes the same damage. It also blocks players.
  - Its NavMeshAgent radius is 0.7 m, so other enemies keep more distance from it. It uses the same NavMesh as all enemies, so it fits through the same gaps, and its legs can poke into walls it walks along.
  - **Animations:** idle, walk, run, windup, scream and death (`Assets/Models/Screamer/Screamer_Animations.fbx`, played by `Screamer.controller`). They are made for its current numbers (walk 3 m/s, run 6 m/s, 3 s windup, 1.2 s scream), so big changes to those need the clips adjusted.
- **Brute:** a slow tank, about 3 m tall. Up close it punches for 30, slower than the Walker.
  - **Punch:** the fist lands 0.4 s after the punch starts (`punchHitDelay`). A player who is out of its reach (2.5 m) by then is not hit. It stands still until the fist lands.
  - **Charge:** when the closest player is 5 to 12 m away (`chargeMinRange`, `chargeMaxRange`) with a straight walkable path between them, it stops and winds up for 1 s (`chargeWindup`) while turning to the player. Then it charges in a straight line at 12 m/s for up to 15 m. The direction is fixed when the charge starts, so it can be sidestepped.
  - The charge deals 50 (`chargeDamage`) to each player it runs into, once per charge, and carries on. It does not hurt other enemies.
  - Running into a wall (the edge of the NavMesh) stops it and stuns it for 2 s (`stunTime`). It can charge again 6 s after the charge or the stun ends.
  - Warning: during the windup it roars with raised fists, then crouches, while all its glowing parts (eyes, knuckles, vents) flare up to four times brighter. They stay bright during the charge.
  - **Death:** it falls on its face and the glow goes out. The body stays for 3 s (`corpseTime`), then disappears. It does not block players or bullets and does nothing.
  - **Look:** flesh and steel. A hunched, stitched flesh body with a steel head and five glowing yellow eyes sunk into it, steel fists with glowing yellow knuckles, steel legs, hoses, and two glowing vents on its back.
  - **Model:** low-poly, made in Blender, 8,328 triangles, about 3 m tall, with a 33-bone skeleton (`Assets/Models/Brute/Brute.fbx`). Six URP/Lit materials in `Assets/Models/Brute/Materials/`; the glowing parts have their own (`Brute_Glow`).
  - **Hitbox:** a cage of 17 low-poly pieces around the model (`Assets/Models/Brute/BruteCage.fbx`, 845 triangles): head, chest, belly, and on each side shoulder, upper arm, forearm, fist, thigh, shin and foot. Each is a convex `MeshCollider` on its bone, so the hitbox follows the animations. Shots through the gaps between the limbs miss, and the hoses do not count. Every part takes the same damage. The cage also blocks players, like the capsule did before, except for the arms and fists: they pass through players, so a punch does not push its target out of reach.
  - **Animations:** idle, walk, run, punch, charge windup, charge, stunned and death (`Assets/Models/Brute/Brute_Animations.fbx`, played by `Brute.controller`). Idle, walk and run blend by its speed. They are made for its current numbers (walk 1.75 m/s, run 3.5 m/s, 1 s windup, 0.4 s punch), so big changes to those need the clips adjusted.
- **Bloater:** a slow enemy with a huge swollen hump that bursts. When a player is within 2 m (`swellRange`) it stops, charges up for 0.6 s (`swellTime`) and bursts, even if the player gets away in the meantime. It also bursts at once when it is killed.
  - The burst deals 40 to every player and enemy within 3 m (`burstRadius`), walls do not block it (like the frag grenade), and it is as loud as a gunshot. One Bloater can set off another.
  - **Warning:** while it charges up, the hump swells and shakes, its pustules and valves glow brighter, and yellow gas pours out of the valves. The gas is only a warning and does no damage. When it is shot dead before that, it bursts without a warning.
  - **Burst:** a yellow gas cloud the size of the blast. No body stays behind.
  - **Poison cloud:** every burst leaves yellow gas behind for 5 s (`cloudDuration`), also when the Bloater is shot dead. It is as wide as the burst (3 m radius) and gets thinner in its last second. A player inside is poisoned (see 6.3): 4 HP per second, and for up to 2 s after leaving (`poisonDamagePerSecond`, `poisonDuration`). It does not hurt enemies, and like the burst it is not blocked by walls.
  - **Look:** a thin, crouched, pale purple corpse with a skull face and glowing orange eyes. The hump on its back is covered in steel plugs, canister valves and a few glowing orange pustules. Green hoses lead from the hump to its mouth, chest and back. A torn loincloth with a yellow biohazard tag.
  - **Model:** low-poly, made in Blender, about 7,500 triangles, about 3.2 m high to the top of the hump and 3.7 m with the valves (in the prefab the whole Bloater is scaled by 1.25 and its model by another 1.15), with an 18-bone skeleton plus 8 points at the valves where the gas comes out (`Assets/Models/Bloater/Bloater.fbx`). Twelve URP/Lit materials in `Assets/Models/Bloater/Materials/`; the glowing parts have their own (`Bloater_Pustules`, `Bloater_Valves`).
  - **Hitbox:** 11 low-poly pieces on the bones, like the Brute's (`Assets/Models/Bloater/BloaterCage.fbx`, 568 triangles): head, torso, hump, and on each side upper arm, forearm, thigh and shin. The hump piece grows with the hump. The hoses and the valves do not count. Every part takes the same damage. It also blocks players, except for the head and arms.
  - **Animations:** idle, walk and charge up (`Assets/Models/Bloater/Bloater_Animations.fbx`, played by `Bloater.controller`). They are made for its current numbers (walk 1.5 and 3 m/s, 0.6 s charge up), so big changes to those need the clips adjusted.
  - **Gas:** normal particle systems in `Assets/VFX/` (`BloaterValveGas.prefab`, `BloaterBurst.prefab`, `BloaterCloud.prefab`).
- Like the Walker, they notice players through walls until line of sight is added (5.2). Only the Spitter's attack needs a clear line.
- Loot drops for them: [Planned] (see 5.2).
- Data: `Runner.asset` (`RunnerData`), `Spitter.asset` (`RangeEnemyData`), `Screamer.asset` (`ScreamerData`), `Brute.asset` (`BruteData`), `Bloater.asset` (`BloaterData`) in `Assets/ScriptableObjects/Enemies/`. Prefabs: `Assets/Prefabs/Enemies/`.
- Code: `EnemyAI.cs` (shared states), `EnemyMelee.cs` (Walker), `RunnerAI.cs` (keeps up with its target, extends `EnemyAI.cs`), `EnemyRunner.cs` (claw attack and death, extends `EnemyMelee.cs`), `RunnerAnimator.cs`, `SpitterAI.cs`, `EnemyRanged.cs` (acid attack and death), `SpitterAnimator.cs`, `AcidProjectile.cs`, `ScreamerAI.cs`, `EnemyScreamer.cs` (death), `ScreamerAnimator.cs`, `BruteAI.cs`, `EnemyBrute.cs` (punch and death, extends `EnemyMelee.cs`), `BruteAnimator.cs`, `BloaterAI.cs`, `EnemyBloater.cs` (burst), `BloaterAnimator.cs` (animations, glow and gas), `PoisonCloud.cs`.

---

### 5.5 Blood [Implemented]
Enemies bleed when they are hit, so players can see that they hit something. It is only a visual effect.
- **Bullets:** dark red low-poly drops spray from the exact spot that was hit. Most fly on in the direction of the bullet, about a quarter back towards the shooter. They fall and disappear within about half a second. Every bullet or shotgun pellet makes its own spray, and a stronger one draws more blood: 9 drops for the Glock 17, 24 for the C14.
- **Explosions:** an enemy hit by a frag grenade or a Bloater's burst makes one big splash of 36 drops around its body.
- **Floor stains:** every bullet that hits leaves 1 to 4 stains (one per 30 damage) on the floor up to about 2 m behind the enemy, an explosion leaves 6 around it. They stay for 8 s and fade out in 1.5 s. There are at most 80 stains at a time; after that the oldest disappears. Blood does not land behind walls.
- Fire makes no blood, because it hurts enemies every half second.
- All enemies bleed the same dark red. Players do not bleed. The dummy target does not bleed either and keeps the impact particles.
- Enemies that bleed get no impact particles, and no enemy gets bullet holes (see 3.1).
- Data: `bloodEffect` in every enemy's `EnemyData` asset (empty = no blood). Numbers are on `BloodSpatter.prefab` and the `BloodStain*.prefab`s in `Assets/VFX/`. Meshes: `Assets/Models/Blood/Blood.fbx`.
- Code: `BloodSpatter.cs`, `BloodStain.cs`, `EnemyBase.cs`, `Weapon.cs`, `AreaDamage.cs`.

## 6. UI [Partial]
- **Style:** minimalist. No panels, thin lines, one font (Barlow Condensed) and our own icons. No default Unity or TextMesh Pro look. Items are shown with their real inventory icons.
- **Player colours:** player 1 is amber and sits on the left, player 2 is teal and sits on the right. Red means danger.
- **Scaling:** [Implemented]. The player UI is designed for 1920x1080 and scales by whichever screen side is tighter, so it always fits at any aspect ratio from 5:4 to 21:9. Set on the `PlayerCanvas` Canvas Scaler (Screen Match Mode: Expand) in `Player1.prefab` and `Player2.prefab`.
- **Around the character:** the reload circle, the consumable use circle (same circle arrow with a medical cross inside), the jam circle (with a crossed-out round inside, see 3.8) and the out-of-ammo icon. There is no health bar above players. Enemies keep theirs.
- Missing: pause menu (April), settings (May).

### 6.1 HUD [Implemented] (roadmap: February)
- One block per player in the bottom corner: player 1 left, player 2 right (mirrored).
- **Health:** a number with a thin line under it. At 35% or less both turn red.
- **Stamina:** a thin white line under the health line, the same width, shrinking as stamina drops (see 2.6). Hidden while stamina is full; it appears as soon as the player starts sprinting and fades out once it is full again. Red while Exhausted. Object `StaminaLine` under the health line in the player prefabs.
- **Weapon in hand:** a white silhouette, the rounds in the magazine and, smaller, the matching ammo in the backpack. The rounds turn red at 25% of the magazine or less. While reloading, "Reloading" with a progress line replaces the numbers. A thin line under the weapon shows its durability, red below 50; "Jammed" or "Broken" in red replaces the numbers when the weapon cannot fire (see 3.8). Hidden without a weapon.
- **Quick-use slots:** throwable and consumable (see 4.8) with the item's icon and a small triangle in its rarity colour in the icon's bottom right corner (see 4.9), total amount and the key that uses it. A line fills under the consumable while it is being used. An empty slot shows a dash and 0.
- **Status effects:** one ring per active effect next to the weapon. The ring empties as the effect runs out (see 6.3).
- **Extraction:** while the player stands in the extraction zone, "Extracting", the seconds left and a line that fills up are in the top corner on their side (see 1.1). The time left for the second player is at the top in the middle, red in the last 10 s.
- A player's whole HUD is hidden while their own inventory is open. The other player's HUD stays.
- Files: font in `Assets/UI/Fonts/` (Barlow Condensed, Open Font License), symbols in `Assets/UI/Icons/`, weapon silhouettes (`hudIcon`) and brighter weapon icons (`icon`) in `Assets/UI/InventorySprites/Hud/`. Both weapon pictures are made from the old weapon icons, which are kept.
- Code: `PlayerHUD.cs`, `HotbarUI.cs`, `HotbarUISlot.cs`, `KeyNames.cs` (key names of the player's device), `IconFitter.cs` (same visible size for all icons), `WeaponData.hudIcon`.

### 6.2 Inventory screen [Implemented] (roadmap: February)
- Opens on the player's own side over a soft dark fade, so the other player can keep playing.
- Two tabs: **Backpack** and **Status**. It always opens on Backpack.
- **Backpack tab:** 2 weapon lines (icon, attachment slots, name, ammo as `28/35` and durability as `72%`, red below 50), then the 12 backpack slots in rows of 4. The weapon in hand is bright, the other one dimmed.
- The selected slot has a line in the player's colour, and the item's name, type, stack (`4/6`, for a weapon its durability) and description are shown at the bottom. The type is smaller and right after the name, e.g. `Bandage  Consumable`. The rarity is shown only by the triangle on the slot. A line that is too long shrinks to fit. With a mouse, pointing at a slot selects it.
- **Rarity:** [Implemented]. A small triangle in the item's rarity colour (full strength, see 4.9) sits in the bottom right corner of the slot, just above the slot's line. The slot background stays as it is. The triangle is hidden while the slot is empty or the item has no rarity. This applies to backpack, weapon and attachment slots. The triangle is the `RarityCorner` object in `Assets/UI/ItemSlot.prefab`, `WeaponSlot.prefab` (21 px) and `AttachmentSlot.prefab` (13 px); the quick-use slots have a 12 px one. Sprite: `Assets/UI/Icons/RarityCorner.png`.
- While moving an item its old slot is dimmed. With a mouse the target slot gets a white line. The attachment slots of a weapon that cannot take a grabbed attachment turn red (see 3.7).
- **Loot window:** [Implemented]. When a player opens a loot container, the Backpack tab gets a container row with 4 slots above the weapon lines (see 4.12).
- **Status tab:** health and the list of active status effects (see 6.3).
- With a stick or keys: a weapon is left of its attachment slots, the backpack is below the weapons.
- The bottom line shows the controls for the player's own device.
- Code: `InventoryUI.cs`, `InventoryUISlot.cs`, `RarityColors.cs`.

### 6.3 Status effects on screen [Implemented]
- Each effect has a ring with an icon, a name, a short description and the time left. The effect that ends soonest is first.
- Holding InspectStatus shows these rows above the HUD, without stopping play. The same rows are in the Status tab.
- The time of a harmful effect turns red in its last 5 seconds.
- **Effects now:** adrenaline (blue), see 4.5. Using another shot restarts its time.
- **Exhausted:** harmful (red), shown while the player cannot sprint after running out of stamina (see 2.6). It has no fixed time; the ring fills as stamina gets back to 30%, and the detailed row shows no time. Asset: `ExhaustedEffect.asset`, icon `Assets/UI/Icons/Exhausted.png`.
- **Poison:** harmful (green). A Spitter's acid (see 5.4) poisons the player it hits: 4 HP per second for 5 s, 20 HP in total. Being hit again restarts its time and does not stack, and a shorter poison never cuts a longer one short. It can kill. A Bloater's poison cloud (5.4) also poisons: 4 HP per second while inside and up to 2 s after leaving.
  - Poison does not interrupt using a consumable, unlike all other damage (see 4.5), so a poisoned player can still heal. The acid hit itself does interrupt it. Medkits do not cure poison.
  - The damage and time are set on the enemy (`poisonDamagePerSecond`, `poisonDuration` in `Spitter.asset` and `Bloater.asset`). Asset: `PoisonEffect.asset`, icon `Assets/UI/Icons/Poison.png` (a skull with bubbles). Code: `PlayerPoison.cs` on both player prefabs.
- Data: one `StatusEffectData` asset per effect in `Assets/ScriptableObjects/StatusEffects/` (name, description, icon, colour, harmful or not). Rows: `Assets/UI/StatusRing.prefab`, `StatusRow.prefab`.
- Code: `StatusEffects.cs`, `StatusEffectData.cs`, `StatusEffectList.cs`, `StatusEffectRow.cs`.

### 6.4 Main menu [Partial] (roadmap: February)
- The game opens in the main menu (`MainMenu.unity`): title, **Start**, **Settings** and **Quit**.
- Works with mouse, keyboard and gamepad.
- Start opens the character creator (see 6.6).
- Settings is greyed out until its contents exist (May).
- **Background:** [Implemented]. A very dark grey metal wall in an industrial, dystopian style: large plates with screws and vents, and pipes and cables in the gaps between them. The plates behind the title and the buttons are plain, so the text stays readable. It is a still picture (`Assets/UI/Menu/MenuMetalWall.png`, 2560x1440). On screens that are not 16:9 it fills the screen and is cropped, never stretched. Only the main menu uses it: the character creator and the stash keep the plain dark gradient.
- **Sparks:** [Implemented]. A few small white sparks rise slowly from the bottom edge of the screen, sway a little, flicker and fade out. They are drawn in front of the wall and behind the text, and they are random, so there is no visible loop. About 40 at a time, each lives 6.5 to 9.5 seconds and rises 20 to 90% of the screen height (most stay low). Number, lifetime, height, size, sway and brightness are set on the `Sparks` object in `MainMenu.unity`.
- **Title:** THE and ABYSS are the same light colour as INTO but mostly see-through (opacity 21% and 6%), so the wall shows through them.
- Code: `MainMenu.cs`, `MenuButton.cs`, `MenuSparks.cs`.

### 6.5 Item tooltip [Implemented]
- When a player is in interact range of an item on the ground, the item they would pick up (the one with the outline, see 4.6) gets a small tooltip that floats next to it on screen. Each player has their own.
- **Shows:** the item's icon, its name, the amount (`x12` for a stack, rounds in the magazine and durability like `28/30 · 72%` for a weapon, see 3.8), the item's rarity and type in small capitals, and a pickup line with the player's own Interact key, e.g. `[E] Pick up`. Weapons show no other stats.
- **Rarity:** [Implemented]. The rarity word is written in its colour before the type, e.g. `RARE  ·  WEAPON` (types: Ammo, Weapon, Consumable, Throwable, Material, Attachment). An item without a rarity shows only the type. The tooltip **no longer shows the description** (its text object is turned off in `ItemTooltip.prefab`).
- **Can't pick up:** when the outline is red (no room, see 4.6), the pickup line is red and says `Inventory full`.
- **Look:** no panel. A thin line in the player's colour (player 1 amber, player 2 teal) runs down the left side, over the same soft dark fade as the inventory. The text uses the HUD font and colours.
- **Placement:** player 1's tooltip opens to the left of the item, player 2's to the right, so two tooltips on one item do not cover each other. It follows the item while the camera moves and is kept inside the screen. While the screen is split (see 2.7) it is placed in the player's own view.
- **Animation:** when the item changes, the colour line grows in first (about 0.1 s), then each text line is written in letter by letter from left to right, each starting a moment after the one above. The whole tooltip is written in about 0.3 s. When the player walks away it disappears at once.
- **Both players on one item:** the two tooltips merge into one. Player 1's tooltip shows it (on player 1's side) and player 2's hides. The colour line is split: the top half amber, the bottom half teal. Each player has their own pickup line in their colour (`[E] Pick up`, then `[A] Pick up`). A player with no room gets `Inventory full` in their own colour, not red, so it is clear whose it is. When the second player joins, only the line splits and their pickup line is written in; the rest is not written again. When one of them leaves, it goes back to a single tooltip. If player 1's inventory is open, player 2 gets their normal tooltip.
- Hidden while the player's own inventory is open, together with the rest of their HUD.
- Files: `Assets/UI/ItemTooltip.prefab`, placed in the HUD of `Player1.prefab` and `Player2.prefab`.
- Code: `ItemTooltip.cs` (keeps a list of all players' tooltips to find a shared item; the lower player number shows it); `InteractionManager.cs` tells it when the highlighted item changes (`OnTargetChanged`) and whether it can be picked up (`CanPickUpTarget`).

### 6.6 Character creator [Partial]
- Opens after Start in the main menu (`CharacterCreator.unity`). Each player has their own half of the screen, player 1 left and player 2 right, with their character standing next to the menu. Both halves work at the same time and each listens only to its own player's device.
- **Background:** [Implemented]. The same dark metal wall as in the main menu (see 6.4), without the sparks. It is a still picture behind the characters (`Assets/UI/Menu/MenuMetalWall.png`). On screens that are not 16:9 it fills the screen and is cropped, never stretched.
- **Steps of one player:** join (see 2.1), choose a saved character or create a new one, ready. When everyone who joined is ready, a 3 s countdown leads to the stash (see 6.7), not into the game. Going back cancels it.
- **Choosing:** the last used character is first. After creating or editing a character, the selection is on that character. The two players cannot use the same character at once. Edit changes the name and look. Holding Delete for 1.5 s deletes the character for good.
- **Name:** 1 to 12 characters: letters including Czech ones, digits, spaces and hyphens. Two characters cannot have the same name (upper and lower case do not matter). A keyboard player types it, a gamepad player picks letters on the screen.
- **Look:** hoodie and trousers have any colour from a **colour wheel** with a brightness bar under it. The darkest 20% of the brightness is not available, so the camo stays visible. Skin has 5 tones. The armbands stay amber and teal (see 2.8).
- **Saving:** up to 8 characters on one computer. Each is one JSON file in `Characters` in the game's save folder (`Application.persistentDataPath`, on Windows `AppData/LocalLow/<company>/<game>`), with a version, a permanent ID, the name, the colours and the last use. A file that cannot be read is skipped, never deleted.
- **Stash:** each character has its own stash and loadout, saved in the same file (see 6.7). Characters saved before the stash existed start with an empty one. It belongs to the ID, so renaming keeps it, and deleting the character deletes it too.

| Action | Keyboard + mouse | Gamepad |
|---|---|---|
| Move in the menu | WASD, arrows or mouse | Left stick or D-pad |
| Confirm, save | Space or Enter | South (A / Cross) |
| Back | Esc | East (B / Circle) |
| Edit a character | F | West (X / Square) |
| Delete a character | Hold X | Hold North (Y / Triangle) |
| Rename (while editing) | R | North (Y / Triangle) |
| Colour wheel, brightness | Mouse | Left stick, LT / RT (D-pad changes the part) |
| Writing a name | Keyboard, Backspace erases, Enter finishes | South types, West erases, North upper / lower case, LB Czech letters, RB space, Start finishes |

- Data: `Assets/ScriptableObjects/Player/CharacterOptions.asset` (`CharacterOptionsData`): limits, skin tones, speeds and times.
- Code: `CharacterMenu.cs` (joining, countdown), `CharacterMenuSlot.cs` (one player's half), `CharacterMenuInput.cs` (buttons), `CharacterMenuRow.cs`, `ColorWheel.cs`, `LetterGrid.cs`, `CharacterData.cs` and `CharacterStorage.cs` (saved characters), `GameSession.cs`, `PlayerAppearance.cs`.

### 6.7 Stash [Partial] (roadmap: March)
- Comes after the character creator (`Stash.unity`). Each player has their own half of the screen, player 1 left and player 2 right. Both halves work at the same time and each listens only to its own player's device. The run starts from here.
- **Stash:** 60 slots for each character (`stashSize` in `CharacterOptions.asset`), with the normal stack sizes (see 4.2). Materials take slots too. Everything in it is safe.
- **Loadout:** what the character takes into the run: 2 weapons and 12 backpack slots, the same as in the level (see 4.3).
- **Moving items:** an item can be moved to the other side (between the stash and the loadout) with one press, or grabbed and placed in a chosen slot. A weapon goes to a free weapon slot first. Attachments are fitted to and removed from the weapons of the loadout (see 3.7), and equal items join into one stack. Store all puts the whole loadout into the stash. What does not fit stays where it was.
- **Item details:** the selected item's name, type, stack and description are under the loadout, as in the inventory (6.2).
- **Filters:** All, Weapons, Ammo, Medical, Gear (throwables and attachments), Materials.
- **Item menu:** right click or Y on an item opens a small menu next to it. While it is open, the rest of that player's half does nothing. Options:
  - **Equip** (items in the stash): a weapon goes to a free weapon slot, an attachment onto the first weapon that can take it (an attachment already there goes to the stash), anything else to the backpack. Gray if there is no room or no weapon can take it. Items in the loadout have **Unequip** instead, which moves them to the stash.
  - **Repair** (weapons only): always gray for now, see 3.8.
  - **Give to (partner's name):** see below. Hidden when the player is alone, gray for a fitted attachment.
  - **Recycle:** always gray for now. What it gives is decided later.
- **Giving:** done from the item menu. Moves the item, from the stash or the loadout, into the partner's **stash**. If it is full, the item stays with the giver. A fitted attachment goes only together with its weapon.
- **Jams:** a weapon in the stash is never jammed (see 3.8).
- **Starting:** when everyone who joined is ready, a 3 s countdown leads to the `Game` scene (see section 7). A ready player cannot move items; Back takes Ready away and stops the countdown. Each player spawns with their loadout, which is at risk from then on (see 1.2). The two equipped weapons are filled with the player's own ammo, also from the stash (see 3.2).
- **Going back:** when a player presses Back, their whole half is replaced by a big back arrow in their colour. They cannot move items or get ready until they press Back again, which brings their half back. The other half keeps working. The character creator opens only when the other player presses Back too. A player who is alone goes back right away.
- **Saving:** every change is saved at once in the character's file, with the rounds, durability and attachments of weapons. Items are saved by their `itemId`. An `itemId` must never change, or saved items get lost. A saved item the game does not know is kept in the file but not shown.

| Action | Keyboard + mouse | Gamepad |
|---|---|---|
| Select a slot | Mouse, WASD or arrows | Left stick or D-pad |
| Move to the other side | Left mouse | Right stick press |
| Put into a chosen slot | Drag with the mouse | South (A / Cross) grabs, again places, East (B / Circle) puts it back |
| Store all | R | West (X / Square) |
| Open the item menu | Right mouse | North (Y / Triangle) |
| Choose in the item menu | Left mouse; click outside or Esc closes | Stick and South (A / Cross); East (B / Circle) or North closes |
| Change the filter | Click it | LB / RB |
| Scroll the stash | Mouse wheel | Follows the selected slot |
| Ready | Hold Space | Hold Start |
| Back (cancels Ready or a grabbed item, else shows the back arrow) | Esc | East (B / Circle) |

- **After a run** the stash opens again. The loadout holds what the player extracted with, or nothing if they were lost (see 1.2).
- **Missing [Planned]:** Repair and Recycle in the item menu, a **Workshop** tab with calibration (3.9) and crafting (4.4), and a **free loadout** for a player who has no weapons.
- **After adding a new item:** run **Tools > Into the Abyss > Update Item Database** in Unity. It gives the item an `itemId` and adds it to the list of all items.
- **For testing:** new stashes are empty. **Tools > Into the Abyss > Fill Empty Stashes (Test)** gives items to every saved character who has none.
- Data: `Assets/ScriptableObjects/Items/ItemDatabase.asset`.
- Code: `StashMenu.cs` (countdown, giving, saving), `StashUI.cs` (one player's half), `StashInput.cs` (buttons), `StashFilterTab.cs`, `StashItemMenu.cs` and `StashItemMenuOption.cs` (item menu), `SavedItem.cs`, `ItemDatabase.cs`, `IInventoryScreen.cs`, `InventoryManager.cs`, `InventoryUISlot.cs`, `CharacterData.cs`, `CharacterStorage.cs`, `InputManager.cs` (loadout in the level), `Editor/ItemDatabaseTools.cs` (Unity menu).

---

## 7. World and levels [Partial]
- `Game` scene is the future game level, where a run starts after the stash (see 6.7). For now it is an empty walled room of 40 x 40 m with the spawn points, camera, fog of war and a baked NavMesh, 4 extraction spots (see 1.1), and 8 pickups and 3 Walkers for testing.
- `TestingArea` scene is the current playground (NavMesh baked for enemies). It is no longer reached from the menu; open it directly in Unity.
- Build settings: `MainMenu` (opens first, see 6.4), `CharacterCreator` (6.6), `Stash` (6.7), `Game` and `TestingArea`. `SampleScene` is in the list but disabled.
- `PhotoRoom` is a scene for rendering item icons and model previews; it is not part of the game.
- No real levels or level progression yet. A run is won by extracting (see 1.1).
- **Setting:** underground structures, dark, with a fog-of-war shader using vision cones (see 7.1).

### 7.1 Fog of war [Implemented] (roadmap: February)
- **Sight:** each player sees in a cone in the direction they face (45 degrees wide, 20 m long; a Flashlight on the weapon in hand makes it 60, 80 or 100 degrees wide, see 3.7) and everything within 2 m around them. The edges are sharp, with only a thin fade.
- **Shared:** the players share one screen, so what one of them sees is shown to both. This stays the same while the screen is split (see 2.7): each view shows the sight of both players.
- **Walls block sight.** Only objects on the `Wall` layer do. Tables, barrels, boxes, enemies and players do not.
- **Outside sight** the world stays slightly visible: darkened with a cold tint, everywhere, whether or not the players have been there.
- **Hidden outside sight:** enemies (with their health bars and bodies, also the dummy targets), loot on the ground (including weapons and attachments) and loot boxes. They appear as soon as a part of them is in sight. A hidden item cannot be highlighted or picked up (see 4.6), so an item 2 to 4 m away can only be picked up while a player looks at it.
- Everything else outside sight is only darkened, also flying acid, bullet trails, blood and fire.
- The HUD, inventory and tooltips are never darkened.
- There is no fog until the first player joins. A dead player no longer sees anything; when nobody is left, everything is dark.
- Enemies do not use this sight yet, they still notice players through walls (see 5.2).
- **For new levels:** put the walls on the `Wall` layer and make them at least 0.5 m thick (thinner ones let light through, or lower `wallDepth`), add a `FogOfWarManager` with the `FogOfWar` settings to the scene, and add `HiddenInFog` to loot boxes. Enemies and items on the ground get it by themselves. A scene without the manager has no fog.
- **Data:** cone angle, distances, soft edges, ray count, darkness and tint are in `Assets/ScriptableObjects/Player/FogOfWar.asset` (`FogOfWarData`).
- **How it works:** every frame each player casts 720 rays all around against the walls. The distances go into a small texture, and a full-screen HLSL shader darkens every pixel that no player can see. The same distances decide which enemies and items are hidden.
- Code: `PlayerVision.cs` (on both player prefabs), `FogOfWarManager.cs`, `HiddenInFog.cs`, `FogOfWarData.cs`, `FogOfWarFeature.cs` (URP renderer feature, on the PC and Mobile renderers), `Assets/Shaders/FogOfWar.shader`; `EnemyBase.cs` and `WorldItem.cs` add `HiddenInFog`, `InteractionManager.cs` skips hidden items.

---

## 8. Art and audio
- 3D models: custom player model (2.8) and weapon models (Blender), free asset packs (KayKit Resource Bits, ammo/first-aid pack, plastic bottles).
- **Credits needed in the game** (license CC Attribution 4.0, https://creativecommons.org/licenses/by/4.0/): the MP5, AR-15, AKM, AS Val, C14 Timberwolf, TOZ-34 and AA-12 are based on models by **D_U (DU1701)** on Sketchfab, https://sketchfab.com/DU1701, changed for this game (repainted, parts removed, resized). Original names: low-poly HK MP5, low-poly UAR15 S1, low-poly AKM, low-poly ASM Val, low-poly C14 Timberwolf, low-poly TOZ-34, low-poly AA-12. There is no credits screen yet.
- UI: Wenrexa hologram UI and military icon packs.
- Placeholder materials in `Assets/TestingMaterials/`.
- Audio: none yet.

---

## 9. Must-have roadmap [Planned]
All items start as **[Planned]**. More features will be added later.

**January**
1. Grenade system and usable items (see 4.5, 4.7, 4.8)
2. Weapon attachment system (see 3.7)
   - 2.1 Magazine
   - 2.2 Barrel
   - 2.3 Optic
   - 2.4 Handguard

**February**
1. Replace greybox environment models
   - 1.1 Final 3D objects
   - 1.2 Textures
   - 1.3 Scene lighting setup
2. Fog-of-war shader
   - 2.1 Implemented for both players (done, see 7.1)
3. Main menu
   - 3.1 Start button
   - 3.2 Settings button
   - 3.3 Quit button
4. In-game HUD for both players

**March**
1. Main inventory (stash)
2. Crafting system using materials
3. Map exit zone
   - 3.1 Countdown starts when a player enters
   - 3.2 When it ends, the run finishes successfully
   - 3.3 Save the state of the collected inventory

**April**
1. Audio
   - 1.1 SFX
   - 1.2 Music
2. Script for procedural generation / assembling rooms
3. Pause menu
   - 3.1 Opens with Esc/Start

**May**
1. Graphics quality settings
2. Language switching (CZ / EN)
3. Turn the test room into a tutorial room

---

## 10. Open questions
- Story.

---

## 11. Changelog
- **2026-12-17:** First version, documenting the prototype as it exists in the code.
- **2026-12-17:** Genre set to extraction shooter; extraction added to the core loop as [Planned].
- **2026-12-17:** Aim assist (mouse and gamepad) added as [Planned] (section 2.2).
- **2026-12-17:** Added the must-have roadmap (January to May, section 9).
- **2026-12-17:** Answered open questions: extraction (1.1), loot and death (1.2), aim assist (2.2), co-op death (2.4), crafting (4.4), consumable slots (4.5), enemy loot (5.2), setting (7). All [Planned].
- **2026-12-17:** Red outline for items that cannot be picked up added as [Planned] (section 4.6).
- **2026-12-17:** Added throwables (4.7), consumables (4.5), quick-use slots for both (4.8) and explosion noise (5.3). All [Planned].
- **2026-12-17:** Red outline for items that cannot be picked up implemented (section 4.6): full inventory turns the outline red.
- **2026-12-17:** Code: item type `Trowable` renamed to `Throwable` (section 4.1); no behaviour change.
- **2026-12-17:** Quick-use slots implemented (section 4.8): four new input actions, selection and swapping per player, hotbar shows selection and total amount. Use keys are wired in 4.5 and 4.7.
- **2026-12-17:** Consumables implemented (section 4.5): medkits and adrenaline shot usable from the quick-use slot, use time interrupted by damage, no shooting while using. Revive injection added as an item, not usable until 2.4.
- **2026-12-17:** Throwing implemented (section 4.7) with the frag grenade; explosion noise loudness added (section 5.3).
- **2026-12-17:** Noise-maker and molotov implemented (section 4.7).
- **2026-12-17:** Fix (section 4.3): the second player to join could not control their inventory screen; each player prefab's PlayerInput now uses its own UI input module.
- **2026-12-17:** Molotov model (section 4.7): low-poly glass bottle from Blender, used for the thrown molotov and its pickup.
- **2026-12-17:** Molotov inventory icon (section 4.7).
- **2026-12-17:** Frag grenade and noise-maker models and inventory icons (section 4.7).
- **2026-12-17:** Throwable pickups are standalone prefabs instead of `SmallHeal` variants; test pickups in `TestingArea` re-placed (section 4.7).
- **2026-12-17:** Molotov, frag grenade and noise-maker models doubled in size (pickups and thrown projectiles) (section 4.7).
- **2026-12-18:** Molotov, noise-maker and frag grenade pickup prefabs are now a single object with the mesh on the root; same look and size (section 4.7).
- **2026-12-18:** Throwing changed to a toggle (section 4.7, 2.5): Throw starts/cancels aiming, Fire charges and throws. Thrown items spin in flight.
- **2026-12-18:** Fix (section 4.7): full-charge throws on gamepad were weak because releasing RT restarted the charge.
- **2026-12-18:** Shotguns implemented (section 3.5): the Benelli M4 fires 8 pellets per shot, 30 damage each, short range. New `Shotgun` and `ShotgunData` classes inherit from `Weapon` / `WeaponData`.
- **2026-12-18:** New ammo type: shotgun shells (sections 3.4, 3.5, 4.2) with its own model, pickup and icon. The Benelli M4 uses shells instead of Heavy ammo; Heavy ammo is currently unused. Code: `AmmoData.cs`, `AmmoManager.cs`.
- **2026-12-19:** Throwable aiming redesigned (sections 2.5, 4.7): the mouse or right stick moves the landing point, Fire throws at once (no more charging, `chargeTime` removed), green arc and impact marker. Frag grenade and noise-maker roll much less after landing.
- **2026-12-19:** Impact marker simplified (section 4.7): middle dot half as wide, lines around it removed.
- **2026-12-19:** Fix (section 3.1, all weapons): shots no longer go through walls when the muzzle pokes into or past them, and the trail of a missed shot ends at the weapon's range instead of 100 m. Code: `Weapon.cs`.
- **2026-12-19:** New models, pickups and inventory icons for the basic and advanced medkit (section 4.5). Healing values unchanged.
- **2026-12-19:** Adrenaline shot model, pickup and inventory icon (section 4.5); it no longer uses the basic medkit's model and icon.
- **2026-12-19:** Fix (section 6): the hotbar and inventory overlapped on screens wider than 16:9; the player UI now scales by the tighter screen side.
- **2026-12-19:** CPR machine replaces the revive injection (sections 2.4, 4.1, 4.2, 4.5), [Planned]: attached to a downed partner, revives them on its own while the other player defends. No code or assets changed yet.
- **2026-12-19:** CPR machine item, model, pickup and icon added, replacing the revive injection (sections 4.2, 4.5). It stays in the inventory and is left out of the quick-use slot (section 4.8, `QuickUseSlots.cs`). Reviving through a "Revive" prompt is [Planned] (section 2.4).
- **2026-12-19:** Bloom added as [Planned] (section 3.6): spread starts almost at zero, grows with every shot and recovers after firing stops; spread marks in front of the player; foregrip, compensator and red dot effects. No code or assets changed yet.
- **2026-12-19:** Bloom implemented (sections 3.1, 3.4, 3.6): all weapons have bloom values, and all except the Benelli M4 now start at a spread of 0.005; spread marks on both players. The attachment effects stay [Planned].
- **2026-12-19:** MP7 fires faster: delay between shots 0.3 -> 0.08 s (sections 3.4, 3.6). Player 1's spread marks are a deeper orange instead of amber (section 3.6).
- **2026-12-19:** Weapon attachments added as [Planned] (section 3.7): four slots (magazine, barrel, optic, handguard), 13 attachments with 3 levels each, slots per weapon. The old planned attachment table in 3.6 (foregrip, compensator, red dot) is replaced by a link to 3.7. No code or assets changed yet.
- **2026-12-20:** Optic attachment models added (section 3.7): 9 models (red dot, holographic and scope, 3 levels each) with materials, pickup prefabs and inventory icons. No items, code or bonuses yet.
- **2026-12-20:** Barrel attachment models added (section 3.7): 9 models (compensator, long barrel and suppressor, 3 levels each) with pickup prefabs and inventory icons. No items, code or bonuses yet.
- **2026-12-20:** Handguard attachment models added (section 3.7): 12 models (vertical grip, horizontal grip, laser and flashlight, 3 levels each) with pickup prefabs and inventory icons. No items, code or bonuses yet.
- **2026-12-20:** Magazine attachment models added (section 3.7): 36 models (light, medium, heavy and shotgun; Extended, Fast and Hybrid; 3 levels each) with pickup prefabs and inventory icons. Each ammo type has its own magazines. All 66 attachment models are done. No items, code or bonuses yet.
- **2026-12-20:** Attachments can be picked up and fitted in the inventory, and their bonuses work (sections 3.1, 3.7, 4.1, 4.3, 5.3): 63 items, small attachment slots under each weapon slot, quieter shots with a suppressor. Items can now be moved to an empty inventory slot. Backpack size corrected to 12.
- **2026-12-20:** Fitted attachments are shown on all 6 weapons and hide the parts they replace, barrel attachments move the muzzle to their tip, and the Laser has its aim line (sections 3.7, 4.1). Only the Flashlight is left.
- **2026-12-20:** Attachment pickups are bigger, about the size of the ammo boxes (section 3.7): optics 1.4x, barrel 1.7x, handguard 1.6x, magazines 2x. Attachments on the weapons keep their size.
- **2026-12-20:** New HUD, inventory screen with Backpack and Status tabs, status effects on screen and main menu implemented (sections 2.3, 2.5, 3.7, 4.3, 4.5, 6). The health bar above players is gone, using a consumable shows a medical cross in the circle arrow, all items have readable names and descriptions. Settings in the main menu is greyed out until May.
- **2026-12-20:** Item tooltip implemented (sections 4.6, 6.5): the highlighted item on the ground shows its icon, name, amount, type, description and the player's pickup key next to it, written in from left to right; red `Inventory full` when there is no room.
- **2026-12-20:** Item tooltip (section 6.5): when both players are on the same item, one tooltip shows both, with the colour line split amber/teal and a pickup line per player.
- **2026-12-20:** Stamina and sprint added as [Planned] (sections 2.2, 2.5, 2.6, 3.7, 4.2, 4.5, 6.1, 6.3): hold Sprint (left Shift / LT) for 1.5x speed, 100 stamina, 20/s drain, 25/s regen, Exhausted below 30%, no shooting while sprinting, stamina line on the HUD. Walk speed 10 -> 7. Adrenaline gives free sprinting and a full stamina refill instead of a speed boost. InspectStatus on gamepad moves from LT to D-pad up. No dodge roll. No code or assets changed yet.
- **2026-12-20:** Exhausted also makes spread grow 1.5x faster per shot (sections 2.6, 3.6, 6.3).
- **2026-12-20:** Stamina and sprint implemented (sections 2.2, 2.5, 2.6, 3.6, 4.2, 4.5, 6.1, 6.3): `PlayerStamina` on both players, `Stamina.asset`, Sprint action (left Shift / LT), InspectStatus on D-pad up, walk speed 7, stamina line on the HUD, Exhausted status effect with 1.5x spread growth, adrenaline gives free sprinting and a refill. Not playtested yet.
- **2026-12-21:** Added as [Planned]: five item rarities with colours and a rarity for every item (4.9), rarities of the materials (4.4), backpack tiers (4.10), artifacts (4.11), weapon durability with jams and stash repairs (3.8), Calibrated weapons (3.9), rarity colour on inventory slots (6.2) and in the pickup tooltip, which drops the description (6.5). No code or assets changed yet.
- **2026-12-21:** Item rarity colours implemented (sections 3.4, 4.4, 4.8, 4.9, 6.1, 6.2, 6.5): every item in the game has its rarity, inventory slots and the HUD quick-use slots show the rarity colour, the pickup tooltip shows the rarity in colour before the type and no longer shows the description. Colours in `RarityColors.asset`. Test weapons TestGun and TestRifle deleted.
- **2026-12-21:** Rarity on slots (sections 4.8, 4.9, 6.1, 6.2): instead of colouring the whole slot background, inventory and quick-use slots show a small triangle in the rarity colour in their bottom right corner. The pickup tooltip is unchanged.
- **2026-12-21:** Added as [Planned] (sections 4.2, 4.4, 4.5, 4.9, 4.11): bandage and sterile bandage (heal over time), ten new materials with rarity, stack size and use, Plastic renamed to Plastic parts, new stack sizes (materials 50, adrenaline 5, medkits 4 and 2), basic medkit 4 s and rare, advanced medkit 100 HP, 5 s and epic, usable items may now be common, artifacts table with the Balance matrix (stack 1). No code or assets changed yet.
- **2026-12-21:** GDD brought in line with the project (sections 2.5, 2.6, 3.1, 3.2, 4.2, 4.3, 4.5, 5.1, 5.2, 7): full key list, guns hurt the other player too (friendly fire), "spawns as a stack" column, Walker wander values, investigate speed and wait, detection through walls and a [Planned] line-of-sight check, smallest stacks used first, build scenes and PhotoRoom. Section 2.6 moved after 2.5. No code or assets changed.
- **2026-12-21:** Fix (section 2.2): a gamepad player's character no longer turns toward the mouse cursor until the right stick is first moved; it aims with the stick from the moment the player joins. Code: `PlayerInput.cs`.
- **2026-12-21:** Pickup amounts (sections 3.2, 4.2): stacks on the ground hold 1 up to the item's stack size instead of 1 to 19, and weapons on the ground have a random number of rounds (empty to full) instead of an empty magazine. Code: `WorldItem.cs`.
- **2026-12-21:** Enemies use their lose range (sections 5.1, 5.2): they notice players within 20 m but keep chasing until the player is farther than 22 m. `loseRange` is now a normal field in `EnemyData` (it was hidden and recalculated). Code: `EnemyData.cs`, `EnemyAI.cs`.
- **2026-12-21:** Molotov noise (sections 4.2, 4.7, 5.3): the bottle breaking makes one noise with loudness 1, half the frag grenade, so nearby enemies come to investigate. Code: `Throwable.cs`; `noiseLoudness` 0 -> 1 in `Molotov.asset`.
- **2026-12-21:** Naming cleanup (sections 2.5, 4.2, 4.4, 4.5, 4.6, 5.1): assets and pickup prefabs renamed to the in-game names (BasicMedkit, AdvancedMedkit, Chemicals, ScrapMetal, ElectronicComponents, PlasticParts), weapon prefabs named like their assets, Plastic is shown as Plastic parts, dummy enemyName DummyTarget, itemId emptied, unused GetInteractionPrompt, input bindings and debug logs removed. No gameplay change.
- **2026-12-21:** Fix (sections 4.4, 4.6): the Electronic components and Plastic parts pickups are rebuilt as standard pickups (trigger collider, outline, Interact layer), so they get the white or red outline and no longer block players or bullets. Moved to `Assets/Prefabs/Crafting_Mat/`.
- **2026-12-21:** Crafting material models (sections 4.2, 4.4): ten new material items (duct tape, light, medium and heavy gun parts, battery, disinfectant, mechanical components, steel spring, explosive substance, processor) with models and pickups, spawning as stacks; new models for the Scrap metal, Plastic parts and Electronic components pickups. No inventory icons yet, nothing uses the materials yet. Not playtested yet.
- **2026-12-21:** Crafting material inventory icons (sections 4.2, 4.4): icons for the ten new materials, Plastic parts and Electronic components, and a new Scrap metal icon that matches its new model. The `prefab` field of Plastic parts and Electronic components is filled in.
- **2026-12-21:** Three new enemies (sections 5.1, 5.4): Runner, Spitter and Screamer, with placeholder shapes and test instances in `TestingArea`. `EnemyAI` lets enemy types override the chase; the Walker is unchanged. Not playtested yet.
- **2026-12-22:** Brute and Bloater added (5.1, 5.4), new status effect Poison from the Spitter's acid (4.5, 6.3). Runner 75 -> 150 HP and as tall as the Walker, Spitter acid 10 -> 16 m/s, Screamer windup 1.5 -> 3 s. Fixes: enemies walk again after killing a player, and the Walker stops 1 m from the player instead of 2 m, so its attack (1.5 m) reaches. Not playtested yet.
- **2026-12-21:** Weapon durability implemented except repairs (sections 3.6, 3.8, 6, 6.1, 6.2, 6.5): wear, jams cleared by the reload action (without reloading), 1.5x spread growth below 50, broken weapons, found weapons with 30 to 100 durability, jam circle, durability in the HUD, inventory and item tooltip. Not playtested yet.
- **2026-12-21:** Seven new weapons (sections 3.4 to 3.7, 4.2, 4.4, 4.9, 5.3, 8): MP5, AR-15, AKM, AS Val, C14 Timberwolf, TOZ-34 and AA-12, with models, data, prefabs, icons, attachment mounts and test pickups in `TestingArea`. Heavy ammo is now used by the C14. New `noiseLoudness` in `WeaponData` for the AS Val's built-in suppressor. Code: `WeaponData.cs`, `Weapon.cs`. Not playtested yet.
- **2026-12-23:** Bullet hole decals (section 3.1): three new decals by ammo type replace the placeholder ball, and enemies and players no longer get bullet holes. Not playtested yet.
- **2026-12-23:** Blood (new section 5.5, 3.1): enemies hit by bullets and explosions spray blood and leave stains on the floor for 8 s. It replaces the impact particles on enemies. Not playtested yet.
- **2026-12-22:** Brute model (section 5.4): rigged flesh and steel model in the Brute prefab instead of the placeholder shapes. No animations yet and no change to how it plays.
- **2026-12-22:** Brute animations and detailed hitbox (section 5.4): eight animations, a hitbox of 17 pieces that follows the limbs instead of the capsule, the punch lands after 0.4 s, the body stays for 3 s, and the glow flares during the charge windup. Bullets now also damage a target whose colliders are on its child objects (`Weapon.cs`). Not playtested yet.
- **2026-12-23:** Screamer model, animations and hitbox (section 5.4): rigged flesh and steel model with a mask that splits open for the scream, six animations, a hitbox of 15 pieces that follows the limbs, a glow that builds up during the windup, it stands still for 1.2 s while it screams, and the body stays for 3 s. Its NavMeshAgent radius is 0.7 m instead of 0.3 m. Not playtested yet.
- **2026-12-23:** Runner model, animations and hitbox (section 5.4): rigged creature with a dark shell, orange vials and glowing claws, five animations, a hitbox of 13 pieces that follows its body, the claw lands after 0.2 s, and the body stays for 3 s. Not playtested yet.
- **2026-12-23:** The arms of the Runner and the Brute, and the Runner's head, no longer push players (section 5.4): they pushed the target out of reach before the hit counted. The Runner now keeps moving while it swipes.
- **2026-12-23:** Bloater model, animations, gas and hitbox (section 5.4): rigged corpse with a swollen hump full of valves and pustules, three animations, yellow gas from the valves while it charges up, a yellow burst cloud instead of the green placeholder sphere, and a hitbox of 11 pieces. The charge up takes 1 s instead of 0.5 s. Not playtested yet.
- **2026-12-23:** Bloater changes (sections 5.4, 6.3): 15% bigger, it charges up for 0.6 s instead of 1 s, and every burst leaves a poison cloud for 5 s. A shorter poison no longer cuts a longer one short.
- **2026-12-23:** Fix (section 5.2): an enemy whose prefab is scaled up notices players again. Its detection sphere grew beyond `loseRange`, so it forgot every player at once.
- **2026-12-23:** Bloater scaled up again (section 5.4): the prefab is scaled by 1.25, so it is now about 3.2 m high, 3.7 m with the valves.
- **2026-12-23:** Spitter model, animations and hitbox (section 5.4): rigged creature with a hollow head that is one big mouth, acid canisters and hoses, and mechanical lower legs, five animations, a hitbox of 13 pieces that follows its body, a trail behind the acid, and the body stays for 3 s. The acid still leaves at once, without a warning. Not playtested yet.
- **2026-12-23:** Spitter scaled up (section 5.4): the prefab is scaled by 1.5, so it is now about 2.6 m high instead of 1.7 m and spits from about 2.2 m.
- **2026-12-23:** Spitter acid (section 5.4): its own model instead of a ball with a trail. It spins as it flies and sheds droplets. Speed, damage, poison and hit size are unchanged. Not playtested yet.
- **2026-12-24:** Bandage and sterile bandage added (sections 4.2, 4.5, 4.9): items, models, pickups, icons and healing over time. Damage does not stop healing that has started, a second bandage replaces the running one. Test pickups in `TestingArea`. Not playtested yet. Code: `ConsumableData.cs`, `ConsumableUser.cs`.
- **2026-12-24:** Loot containers added as [Planned] (new section 4.12, also 4.3, 5.3, 6.2): small and big weapon case, medical bag, medical cabinet, toolbox and supply box, with search times, noise, loot chances and a loot window in the inventory screen.
- **2026-12-24:** Loot containers implemented (sections 4.12, 2.5, 4.3, 5.3, 6.2) with placeholder boxes: press to search, random loot, noise from weapon cases and the loot window with take, take all and put back. Six test containers in `TestingArea`. Not playtested yet.
- **2026-12-24:** Loot containers (section 4.12): they open at once and their slots are searched one by one, 1.5 s each in every container, with a loading circle on the slot. Weapon cases make their noise when first opened. The circle above the player is gone.
- **2026-12-24:** Loot container models (4.12): the coloured placeholders are replaced by real models with moving lids, doors and drawers. The medical bag is now the small medical cabinet and the medical cabinet is the big medical cabinet, with the same loot.
- **2026-12-24:** Loot containers (4.12): the ammo in a weapon case is a random kind and does not have to fit the weapon.
- **2026-12-24:** Fog of war (new section 7.1, 4.6, 5.2): players see in a 100 degree cone and 4 m around them, walls block sight, the rest of the world is darkened, and enemies, loot and loot boxes outside sight are hidden. Items that are hidden cannot be picked up. Not playtested yet.
- **2026-12-24:** Fog of war tuned after the first playtest (section 7.1): cone 100 -> 45 degrees and 25 -> 20 m, circle 4 -> 2 m, sharp edges instead of wide soft ones, and no dark notch where the circle meets the cone.
- **2026-12-24:** Flashlight (sections 3.7, 4.1, 4.9, 7.1): three handguard attachments that widen the player's vision cone to 60, 80 or 100 degrees and lower the maximum spread by 5%, 8% or 12%. All attachments are done. Not playtested yet.
- **2026-12-24:** Dynamic split screen (new section 2.7; 1, 2.2, 6.5, 7.1): the shared camera no longer zooms out when the players separate, the screen splits into two views with a turning line instead. Not playtested yet.
- **2026-12-24:** Player model (new section 2.8): a hooded character with animations replaces the capsule, the hoodie colour can be changed, the armbands stay in the player's colour, both hands hold every weapon, and weapons in the hands are about half the size they have on the ground. Not playtested yet.
- **2026-12-25:** Players scaled up (section 2.8): the model is scaled by 1.5, so the players are about 3 m tall instead of 2 m. The collider is as tall as the model and as wide as before, weapons in the hands are 0.78 times their size on the ground, and bullets of every weapon fly at 1.8 m instead of about 1.3 m. Not playtested yet.
- **2026-12-25:** Muzzle flash (sections 3.1, 3.7): every shot shows a low-poly flash with a short light, a different one for each ammo type, and smaller with a suppressor. Code: `MuzzleFlash.cs`, `Weapon.cs`, `WeaponData.cs`. Not playtested yet.
- **2026-12-25:** Character creator (new section 6.6; 2.1, 2.8, 6.4): after Start each player creates, names and saves characters, with a colour wheel for the hoodie and trousers and 5 skin tones. Players join there instead of in the level. Ready leads to the stash, for now a placeholder screen that starts the run (new section 6.7). Not playtested yet.
- **2026-12-25:** Fix (section 4.6): the outline of items on the ground works again when the level is loaded through the menu, character creator and stash. All pickup models now have Read/Write on. Cloth uses its own copy of the model (`Assets/Models/Cloth/`), because the KayKit folder is not ours to change. Not playtested yet.
- **2026-12-25:** Stash, first step (sections 6.7, 1.2, 2.1, 3.8, 4.3, 6.6, 7): each character has a saved stash of 60 slots and a loadout, with moving, filters, store all, giving items to the partner and Ready with a countdown. Weapons in the stash are never jammed. The run starts in the new `Game` scene with the loadout, for now a copy. Rules for extraction, death and quitting are written down as [Planned]. Every item has an `itemId`. Not playtested yet.
- **2026-12-25:** Stash changes after the first test (section 6.7): both players have to agree to go back, A on a gamepad grabs and places items, the right stick press moves them to the other side, filters are on LB / RB. Long weapon names shrink so they do not cover the attachments, also in the inventory (6.2). Not playtested yet.
- **2026-12-25:** Stash (section 6.7): a player who wants to go back sees a big back arrow instead of their half of the screen. Icon: `Assets/UI/Icons/BackArrow.png`. Not playtested yet.
- **2026-12-25:** While a player has an attachment grabbed, the attachment slots of a weapon that cannot take it turn red, in the inventory and the stash (sections 3.7, 6.2, 6.7). Code: `InventoryManager.cs`, `InventoryUISlot.cs`, `InventoryUI.cs`, `StashUI.cs`, `IInventoryScreen.cs`. Not playtested yet.
- **2026-12-25:** Item menu in the stash (section 6.7): right click or Y opens Equip / Unequip, Repair, Give and Recycle. Repair and Recycle are gray for now. Giving moved from the G and Y buttons into the menu. Not playtested yet.
- **2026-12-25:** Item type after the item name in the inventory and the stash, and bigger rarity triangles on their slots (sections 6.2, 6.7). Code: `InventoryUI.cs`, `StashUI.cs`. Not playtested yet.
- **2026-12-25:** Main menu background (section 6.4): dark grey metal wall with a few slow white sparks rising from the bottom. Code: `MenuSparks.cs`. Not playtested yet.
- **2026-12-25:** Character creator background (section 6.6): the metal wall from the main menu, without sparks. Not playtested yet.
- **2026-12-26:** Extraction (sections 1.1, 1.2, 2.3, 3.8, 6.1, 6.7, 7): a zone at one of 4 random spots in the `Game` scene, a 10 s countdown in it, 60 s for the partner, a result screen and the way back to the stash. What a player carries is now kept on extraction and lost on death or quitting. New code: `RunManager.cs`, `ExtractionZone.cs`, `RunPlayer.cs`, `RunState.cs`, `RunUI.cs`, `ExtractionData.cs`. Not playtested yet.
- **2026-12-26:** A partner who is in the extraction zone when the 60 s run out can still finish extracting (section 1.1). Code: `RunManager.cs`. Not playtested yet.
- **2026-12-26:** Extracting unloads all carried weapons into ammo, and a run starts with the two equipped weapons filled from the player's own ammo (sections 1.2, 3.2, 3.7, 6.7). Code: `RunManager.cs`, `InventoryManager.cs`, `SavedItem.cs`. Not playtested yet.
