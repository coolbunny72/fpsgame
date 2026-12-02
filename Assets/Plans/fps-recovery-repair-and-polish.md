# Project Overview
- Game Title: FPS WAREHOUSE (existing menu title).
- High-Level Concept: Single-player sci-fi warehouse cover shooter. Survive escalating handgun-robot assaults, defeat a commander, review round results, and select or continue missions within a zone.
- Players: Single player versus AI.
- Inspiration / Reference Games: Existing project's tactical cover-shooter presentation; no external reference specified. Preserve established design rather than introduce a new genre.
- Tone / Art Direction: Dark navy tactical interface, cyan player/status accents, gold commander accents, readable type, original-scale robots, restrained layered 3D energy particles.
- Target Platform: StandaloneWindows64.
- Screen Orientation / Resolution: Landscape; existing Canvas reference is 1920x1080. Validate 1280x720, 1920x1080, 2560x1440, 16:10 and ultrawide.
- Render Pipeline: URP, PC_RPAsset; Unity 6000.6.7f1.
- Selected approach: Repair and polish, explicitly selected by the user. Preserve completed work and modify only unfinished, broken, or regression-prone parts. Alternative full visual redesign was rejected for this recovery pass.
- Recovery context: No Assets/Plans directory or previous approved plan file exists on disk. This document establishes the recovered plan from actual saved assets. No gameplay assets have been edited during investigation.
- Save policy: Automatically save changed scenes/assets during approved implementation. This is not permission to execute before plan approval.

# Game Mechanics
## Core Gameplay Loop
1. Choose a zone, choose a playable round, inspect its brief/best score, and deploy.
2. Alternate safe cover with exposed firing while fighting four weighted enemy types. Normal spawning currently lasts 60 seconds and boss arrival delay is 3 seconds.
3. Defeat the original-scale temporary Handgun01 commander, or lose all player health.
4. Review score, eliminations, duration, and remaining health. Retry on failure; explicitly continue on victory. Round 1 continues to Round 2; finishing Zone 1 returns to selection rather than entering unfinished Zone 2.
5. ESC returns to MainMenu at any gameplay stage. New zones are exposed through catalog registration, not hard-coded screen changes.

Preserve normal-enemy one-shot kills and the boss's 20-hit durability. Existing kill score is 100, victory bonus 1000, and remaining-health bonus 10 per point. Feedback should communicate threat identity and success clearly (SDT competence); particle silhouettes should communicate attack identity without obstructing aim (MDA mechanics-to-aesthetic coherence).

## Controls and Input Methods
- Confirmed Project Settings activeInputHandler=1: New Input System.
- Existing mouse-controlled free crosshair, left-button hold to expose/fire, right-button hold to expose, automatic cover return after inactivity.
- Existing GameManager uses event-driven InputActions for Escape and failure restart with Space. Retain these controls.
- Preserve InputSystemUIInputModule; validate mouse and keyboard UI selection/navigation.
- Correct displayed instructions to reflect cover timing and right-button peek. Do not add movement or controller support in this pass.

# UI
Retain runtime-built uGUI via TacticalUI, MainMenuController and GameHUD. Do not migrate frameworks or rebuild completed screens from scratch.

## Wireframes
```text
MAIN MENU
+----------------------------------+--------------------------+
| FPS WAREHOUSE / OPERATIONS        | ENEMY INTELLIGENCE       |
| Select Zone                      |                          |
| [Zone 1 / 2 rounds]               | Original-scale Handgun01 |
| [Zone 2 / coming soon]            | Animated visual model    |
| Select Round (scrollable)         | Stage / energy particles |
| [Round 1 / best score]            |                          |
| [Round 2 / best score]            |                          |
| Mission brief                    | COMMANDER                |
| [DEPLOY]              [QUIT]      |                          |
| Fire / Peek / Cover hints         |                          |
+----------------------------------+--------------------------+

GAMEPLAY
[Assault countdown] [Zone / Round / Objective + progress] [Kills Threats Score]
                         [Boss hits bar when active]
                       (unobstructed play / crosshair)
[Player health and cover/exposed state]                     [ESC / Menu]

ROUND RESULTS
               +-------------------------------------+
               | Round complete / Operation failed   |
               | Zone / Round                        |
               | Score / Kills / Time / Health / Best |
               | [Next / Zone complete / Retry] [Menu]|
               +-------------------------------------+
```

## Polish requirements
- Preserve dark tactical palette and existing font asset; no new font generation is planned.
- Make selected/hovered/disabled zone and round states distinguishable, including non-color cues.
- Zone 2 remains selectable for a clear coming-soon brief, but Deploy is disabled without a playable round. Never create fake Zone 2 rounds.
- Labels should not silently truncate critical scores or control instructions at supported resolutions. Use layout adjustments and concise wording rather than globally enabling font AutoSize.
- HUD explicitly distinguishes remaining assault time from elapsed progress and commander phase. Keep boss health expressed as hits remaining, not misleading conventional HP.
- Use a readable exposed/covered indicator and maintain a clear firing area. Decorative flashes must not block UI clicks.
- Results remain visible until an explicit action. Verify failure retry, Round 1 next, Round 2 zone complete, and ESC.
- Main menu robot must retain original authored scale. Adjust framing, camera distance, or stage placement, never robot scale.
- Visual quality is accepted through screenshots/manual inspection at representative resolutions, not a claim of objectively perfect design.

# Key Asset & Context
## Verified saved work to preserve
- Assets/Game/Scenes/Round 1.unity and Round 2.unity: serialized four-prefab enemy lists, Boss_Handgun01, GameManager/player/spawner/catalog, GameHUD font and damage effect.
- Assets/Game/Prefabs/Enemies/Handgun01.prefab through Handgun04.prefab: correct enemy IDs, authored handgun muzzles, handgun animation states, separate projectiles/muzzle/impact/death effects and health bars.
- Assets/Game/Prefabs/Enemies/Boss_Handgun01.prefab: isBoss=true, enemyTypeId=Boss, authored handgun muzzle, scale=(1,1,1). EnemySpawner already does not scale boss instances.
- Assets/StreamingAssets/config.json: Handgun01 damage 4/fire rate 2; Handgun02 damage 3/fire rate 3.5; Handgun03 damage 7/fire rate 1.4; Handgun04 damage 5/fire rate 2.5; boss damage 8/fire rate 2.5, 20 hits, animation speed 1, turn speed 180, acceleration 6. These fulfill the previous attack/config changes; retain unless gameplay verification demonstrates a concrete defect.
- Assets/Game/Resources/RoundCatalog.asset: Zone 1 and Zone 2; Round 1 and Round 2 belong to Zone 1. Build settings enable MainMenu then both rounds.
- GameManager.cs: scoring/best scores, Escape InputAction, explicit continuation and same-zone progression.
- MainMenuController.cs/GameHUD.cs/TacticalUI.cs: new tactical menu, HUD and score panel already exist.
- MainMenu.unity: source Handgun01 visual-only model, plinth, two energy rings, particle system and lighting. No gameplay EnemyAI in the showcase.
- Distinct cyan/green/violet/orange enemy effects and gold boss effects already exist. FX shape structures are mostly shared and need differentiation.
- Initial Console query had no warnings/errors. Dependency inspection surfaced an old warehouse lighting-data serialization warning; do not trigger a lighting rebuild as part of recovery.

## Confirmed gaps and targeted assets
1. Assets/Game/Scripts/UI/MenuShowcase.cs and MainMenu.unity: `_commander` is null although the visual model exists, so the scripted turn animation does not run.
2. Assets/Game/Prefabs/Effects/FX_Player_Death.prefab exists but PlayerController/GameHUD do not use it. HUD damage effect currently references FX_Player_Impact; preserve damage feedback and add a separate death assignment.
3. Assets/Game/Editor/FPSGameSetup.cs still creates/adds Enemy_PBRRobot, defaults to Boss_PBRRobot, and can reassign player impact to the old FX_PlayerEnemyImpact (whose renderer materials are missing). Old documentation mentions boss.scale. Must prevent this setup path from undoing completed work.
4. Assets/Game/Editor/RoundToolsWindow.cs has no zone picker; AddRound constructs a default Zone 1 entry. It cannot conveniently register future Zone 2 content correctly.
5. Assets/Game/Scripts/Effects/CombatVfx.cs retains stale comments claiming only one particle effect, despite newer effects. Its burst helpers largely share the same silhouettes.
6. Assets/Game/Scripts/UI/SceneFader.cs: while busy, FadeToScene calls synchronous LoadScene. Repeated Escape/clicks can conflict with an in-flight asynchronous transition; repair this transition edge case.

Assets likely modified: the scripts above, MainMenuController.cs, GameHUD.cs, RoundCatalog.cs for validated zone handling, PlayerController.cs for death hookup, and the existing FX_Handgun*/FX_Boss*/FX_Player* prefabs as necessary. Modify config defaults only to avoid obsolete PBRRobot fallback; preserve the actual balanced JSON values. EnemySpawner changes are restricted to validation if needed, not a spawner rewrite. Update Round 1/Round 2 only for necessary serialized effect/UI assignments. Preserve source/vendor character prefabs, level geometry, spawn locations, camera combat architecture and baked navigation.

Dependency graph was read through AssetDatabase.GetDependencies for game scenes/prefabs/catalog. Before each implementation edit, refresh dependencies and reverse references, including editor string-path references that asset dependencies do not reveal. Do not delete legacy enemy/effect assets automatically: remove them from active setup/spawn workflows and leave unused assets unless deletion is separately requested.

# Implementation Steps
1. **Recovery baseline and impact check.** Recheck Console, loaded-scene dirty state, script compilation, dependencies/dependents, and saved scene wiring. Inspect round components in actual scenes before changing individual values. Save existing edits automatically if needed after approval. Record baseline and limit changes to gaps above. Dependencies: approved plan.
2. **Make setup regression-safe.** In FPSGameSetup.cs, use the four completed game-owned handgun prefabs and Boss_Handgun01 instead of the original enemy factories. Ensure missing/invalid references produce actionable validation rather than silently resurrecting old assets. Make setup idempotent, keep deliberate boss replacement assignments, and preserve authored scale. Assign valid current player effects without resetting configured ones. Remove stale boss.scale/one-effect documentation and align default normal enemy ID where relevant. Avoid unnecessary geometry/navmesh rebuilds in verification of the setup changes. Dependencies: Step 1.
3. **Complete future-zone authoring.** In RoundToolsWindow.cs, add explicit existing-zone selection/new-zone entry, description editing, and zone assignment editing for registered rounds. Add a zone-aware AddActiveRound overload while keeping existing API callers compatible. Validate/normalize blank zone IDs, duplicate scene entries and invalid paths; retain existing RoundCatalog data. Keep build settings ordered with MainMenu first. Retain dynamic GetZones/GetRounds and same-zone continuation, validating their edge cases. Dependencies: Steps 1–2.
4. **Complete particle integration and distinct identities.** Preserve existing prefabs/material references. Differentiate cyan Handgun01 with compact ion flashes/rings; green Handgun02 with short rapid streaks; violet Handgun03 with focused pulses and tighter sparks; orange Handgun04 with broader ember-like bursts. Use gold layered commander impacts/death effects without scaling its model. Tune burst count, direction, life and size independently of color; differentiate muzzle vs impact vs death. Add player death VFX assignment/subscription, fire it exactly once on death, and keep muzzle/world impacts and damage feedback. Verify handgun muzzle alignment and player weapon-camera layer visibility. Bound transient lifetimes and particle counts; no unrequested VFX Graph/package additions. Dependencies: Steps 1–2.
5. **Repair and polish main menu.** Assign MenuShowcase._commander to the existing visual robot. Preserve visual-only character, original scale, existing stage/lighting and particles. Polish selection/disabled states, brief, best scores and controls in MainMenuController/TacticalUI. Adjust camera framing to supported aspect ratios if necessary. Use bounded scroll areas that support more zones/rounds without hard-coded buttons. Dependencies: Steps 3–4.
6. **Polish HUD/results and transition safety.** In GameHUD/TacticalUI, improve score/stat readability, cover-state feedback, assault/boss labels, and result hierarchy, keeping existing game rules. Ensure score panel blocks gameplay clicks and selects a valid button without null EventSystem assumptions. Keep kill/boss counting consistent and results/best score accurate. Repair SceneFader's busy behavior by coalescing duplicate requests and safely sequencing a pending different destination, so Escape can request MainMenu during another transition without simultaneous loads. Dependencies: Steps 3–5.
7. **Save and validate incrementally.** Save only touched scenes/assets; preserve GUIDs. Verify each repaired subsystem before proceeding to the next and stop to fix any new compiler/runtime errors. Leave MainMenu open in Edit Mode when finished and provide a completed/preserved/remaining checklist. Dependencies: Steps 1–6.

# Verification & Testing
- Compilation and Console: zero new errors, no missing-script/null-reference warnings introduced. Distinguish pre-existing vendor lighting warnings from changes.
- Enemy configuration: both rounds spawn exactly Handgun01–04, no original PBRRobot; IDs resolve to JSON stats, each VFX/projectile assignment is valid; verify animation states and authored muzzle follow handgun shots.
- Boss: exactly one Boss_Handgun01 spawns after assault; 20 successful player hits kill it, normal enemies retain one-shot behavior; actual instance and menu visual match authored scale. No code/config/setup writes boss scale.
- Effects: observe every enemy type firing, receiving hits and dying; shapes visibly differ as well as colors. Observe boss/player muzzle, impacts, player damage and death. No magenta materials, opaque particle rectangles, lingering effects, duplicate player death effects or viewmodel-layer invisibility. Do not claim rendered validation without observing it.
- Gameplay outcomes: test victory and failure in both rounds, score/best-score persistence, boss elimination count, frozen result presentation, retry, explicit next round, Zone 1 completion, and absence of silent auto-advance.
- ESC: during assault, boss phase, results, deploy fade and repeated presses. Return to a usable menu with visible cursor, enabled inputs and timeScale=1; no parallel scene loads or duplicate persistent faders/EventSystems.
- Zone authoring: in temporary test data/scenes, register several Zone 2 rounds and a new Zone 3, edit assignment, remove a round, and verify menu lists/scrolling and same-zone next-round behavior. Restore production catalog to Zone 1's two rounds plus empty Zone 2 after testing; do not invent production levels.
- Catalog edge cases: blank IDs, duplicates, empty catalog/zone, missing/unbuilt scenes, null entries, duplicate short scene names. Prefer scene paths for loading to avoid ambiguity; disable invalid deploy/continuation gracefully.
- UI: inspect screenshots at 720p/1080p/1440p, 16:10 and ultrawide, including long round names and large scores. Check health/timer fill bounds, legible critical text, selection cues, scroll behavior, button hits and menu character framing.
- Setup regression: inspect and test the enemy/effect assignment path twice in a disposable scene; ensure no old enemy is appended and no chosen boss/effects/scale are overwritten. Do not run a destructive full level regeneration on production scenes to prove idempotence.
- Performance: test maximum configured simultaneous threats and rapid firing; effects stay bounded and promptly clean up. Introduce pooling only if measured transient-object churn is problematic, not as an unrelated rewrite.
- Windows smoke build if build execution is available: boot MainMenu, deploy both rounds, verify config.json inclusion and shader/effect visibility, complete/retry/ESC flows. Report any validation unavailable in the environment explicitly.
