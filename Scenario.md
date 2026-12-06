# FPS Cover Shooter - Scenario: Round Goals (2 Zones x 20 Rounds)

Every round has its own **goal**: a short mission briefing, the exact win condition, and an optional bonus challenge.

- **Goal text** = what the player reads on the mission card at the start of the round (it goes into `RoundEntry.description`,
  shown as `MISSION <zone>-<round>`). Keep it to 1-3 short lines.
- **Win condition** = what the game actually checks (see section 1).
- **Bonus challenge** = optional extra objective for players who want more. The game does **not** enforce these yet;
  they are ideas for a future star / medal system (the game already tracks kills, health, round time and score).
- **Threats** = the enemy setup for that round, in the same fields as Round Tools (technical table in section 5).

---

## 1. How rounds are won (the only two win types the game has)

| Type | `hasBoss` | The player wins when... | The player loses when... |
|---|---|---|---|
| **Clear** (quota) | false | the full quota of `enemySpawnCount` enemies has been spawned **and** none are alive any more | health reaches 0 |
| **Commander** (boss) | true | the player survives `timeLimitSeconds`, the Obliterator commander arrives, and it takes 5 hits to destroy | health reaches 0 |

Goal texts below are written around those two win types.
Story: a rogue robot army has taken over two production sites. **Zone 1** is the factory, **Zone 2** is the industrial supply yard.
The player is a lone defender behind cover and must retake both.

Boss colours: **Orange**, **Crimson**, **Blue**, **Lime** (the four Obliterator prefabs).
Robot short names: **AC** ACS17 AutoCannon, **AL** ACS17 LightningGun, **LG** LGT LightningGun, **RL** RLV LightningGun,
**TC** Tank Cannon, **TG** Tank Gauss Gun. **SD** = Ironclad ground kamikaze.

---

## 2. Zone 1 - Factory (ConcreteBlock cover)

Story arc: *Retake the factory floor by floor, from the loading bay to the control tower where the Warden commander waits.*

---

### Round 1 - Loading Bay
- **Goal:** Secure the loading bay. Destroy all 8 hostile robots.
- **Win:** Clear 8 enemies.
- **Bonus:** Finish without taking damage.
- **Threats:** 8 grunts. No kamikaze, no drones. Clear weather.

### Round 2 - Cover Line
- **Goal:** They are rushing your cover. Destroy 10 robots, and shoot the Ironclads before they reach you.
- **Win:** Clear 10 enemies.
- **Bonus:** Kill every Ironclad before it gets within 6 m of cover.
- **Threats:** 10 grunts, Ironclad kamikaze enabled. Clear.

### Round 3 - First Drones
- **Goal:** Enemy drones are inbound. Destroy 12 robots and keep the drones off your cover.
- **Win:** Clear 12 enemies.
- **Bonus:** Shoot down both drones before they explode.
- **Threats:** 12 grunts, 2 drones, Ironclads. Clouds 0.50.

### Round 4 - The Commander Arrives
- **Goal:** Hold for 45 seconds. Then destroy the Orange Obliterator.
- **Win:** Survive 45 s, then kill the Orange boss.
- **Bonus:** Kill the boss within 20 s of its arrival.
- **Threats:** Grunts + Ironclads until the boss spawns. Clouds 0.50.

### Round 5 - Autocannon Debut
- **Goal:** A heavy autocannon unit has joined the push. Destroy all 14 hostiles, including the AutoCannon.
- **Win:** Clear 14 enemies.
- **Bonus:** Destroy the AutoCannon within 10 s of seeing it.
- **Threats:** 14 grunts, 2 drones, AC x1. Clear.

### Round 6 - Hold the Line
- **Goal:** Two autocannons cover the commander's advance. Hold 50 seconds, then destroy the Orange Obliterator.
- **Win:** Survive 50 s, then kill the Orange boss.
- **Bonus:** Destroy both autocannons before the boss arrives.
- **Threats:** 14 grunts, 2 drones, AC x2. Clear.

### Round 7 - Lightning Strikes
- **Goal:** Lightning guns are targeting your position through the fog. Destroy 16 hostiles.
- **Win:** Clear 16 enemies.
- **Bonus:** Destroy both lightning guns before the quota is half done.
- **Threats:** 16 grunts, 3 drones, AL x2. Fog 0.40.

### Round 8 - The Crimson Commander
- **Goal:** A stronger commander is leading the assault. Hold 55 seconds, then destroy the Crimson Obliterator.
- **Win:** Survive 55 s, then kill the Crimson boss.
- **Bonus:** Clear the AC and AL escort before the boss shoots for the first time.
- **Threats:** 14 grunts, AC x1, AL x1. Fog 0.40.

### Round 9 - Drone Swarm
- **Goal:** A drone swarm is attacking from above. Destroy 18 hostiles and stop the kamikaze flyers.
- **Win:** Clear 18 enemies.
- **Bonus:** Let at most 1 drone reach the cover.
- **Threats:** 18 grunts, 4 drones, AL x2. Clear.

### Round 10 - Midpoint Blitz
- **Goal:** The factory's main force is pushing through the rain. Destroy all 20 hostiles. The tower is halfway cleared.
- **Win:** Clear 20 enemies.
- **Bonus:** Finish with more than half your health.
- **Threats:** 20 grunts, 4 drones, AC x2, AL x2. Rain 0.40, Clouds 0.60.

### Round 11 - Long-Range Menace
- **Goal:** Long-range lightning guns are pinning you down. Hold 60 seconds, then destroy the Crimson Obliterator.
- **Win:** Survive 60 s, then kill the Crimson boss.
- **Bonus:** Destroy both LGT guns before they fire 10 bursts.
- **Threats:** 16 grunts, 4 drones, LG x2. Rain 0.40, Clouds 0.60.

### Round 12 - Grunt Flood
- **Goal:** The assembly line is dumping robots at you. Destroy all 22 of them.
- **Win:** Clear 22 enemies.
- **Bonus:** Clear the quota in under 3 minutes.
- **Threats:** 22 grunts, AC x1. No drones. Clear.

### Round 13 - Heavy Armor
- **Goal:** Armored tanks roll in behind the Blue Obliterator. Hold 63 seconds, then destroy the commander.
- **Win:** Survive 63 s, then kill the Blue boss.
- **Bonus:** Destroy both Tank Cannons before the boss arrives.
- **Threats:** 18 grunts, 4 drones, TC x2. Clouds 0.60.

### Round 14 - Drone Storm
- **Goal:** Drones and long-range guns swarm from every side. Destroy 20 hostiles.
- **Win:** Clear 20 enemies.
- **Bonus:** Shoot down at least 4 of the 5 drones.
- **Threats:** 20 grunts, 5 drones, LG x2, RL x2. Fog 0.50, Clouds 0.60.

### Round 15 - The Long Hold
- **Goal:** Dig in for 70 seconds while tanks and lightning guns grind you down. Then destroy the Blue Obliterator.
- **Win:** Survive 70 s, then kill the Blue boss.
- **Bonus:** Kill the boss without being hit during its first burst.
- **Threats:** 18 grunts, 5 drones, RL x2, TC x1. Fog 0.50.

### Round 16 - Gauss Line
- **Goal:** Gauss tanks fire fast rounds across the yard. Destroy all 24 hostiles.
- **Win:** Clear 24 enemies.
- **Bonus:** Destroy both Gauss tanks before any autocannon.
- **Threats:** 24 grunts, 5 drones, TG x2, AC x2. Clear.

### Round 17 - The Warden's Lieutenant
- **Goal:** The Crimson commander returns with a heavy escort. Hold 75 seconds, then destroy it.
- **Win:** Survive 75 s, then kill the Crimson boss.
- **Bonus:** Destroy at least 3 of the 4 escort robots before the boss arrives.
- **Threats:** 20 grunts, 5 drones, TC x2, TG x1, LG x1. Rain 0.50.

### Round 18 - Purge
- **Goal:** Purge the control tower approach. Destroy all 26 hostiles in the downpour.
- **Win:** Clear 26 enemies.
- **Bonus:** Finish with no more than 2 drones reaching the cover.
- **Threats:** 26 grunts, 6 drones, AC x2, AL x2, TG x2. Rain 0.60, Clouds 0.80 (min 10 m).

### Round 19 - The Commander's Guard
- **Goal:** The Warden's elite guard holds the tower door. Hold 80 seconds, then destroy the Blue Obliterator.
- **Win:** Survive 80 s, then kill the Blue boss.
- **Bonus:** Destroy all 4 guard robots (TC, TG, LG, RL) before the boss arrives.
- **Threats:** 22 grunts, 6 drones, TC x1, TG x1, LG x1, RL x1. Rain 0.60, Clouds 0.80 (min 10 m).

### Round 20 - Final Factory Assault
- **Goal:** This is the factory's last stand. Survive 90 seconds of full assault, then destroy the Lime Obliterator.
- **Win:** Survive 90 s, then kill the Lime boss. This completes Zone 1.
- **Bonus:** Finish with at least 50 health and kill the boss in under 30 s.
- **Threats:** 24 grunts, 8 drones, all six robot types x2. Rain 0.70, Clouds 0.90 (min 8 m), Fog 0.40.

---

## 3. Zone 2 - Industrial (Road-block cover)

Story arc: *The enemy's supply yard feeds their army. Cut it off through the winter storm, ending at the main gate.*
Difficulty starts near Zone 1 round 10.

---

### Round 1 - Industrial Entry
- **Goal:** You are at the yard gate. Destroy all 14 robots, with an autocannon behind them.
- **Win:** Clear 14 enemies.
- **Bonus:** Finish without letting any Ironclad reach cover.
- **Threats:** 14 grunts, 2 drones, AC x1. Clear.

### Round 2 - Roadblock Push
- **Goal:** They are pushing the road block through the fog. Destroy 16 hostiles.
- **Win:** Clear 16 enemies.
- **Bonus:** Destroy the AC and AL units in the first minute.
- **Threats:** 16 grunts, 2 drones, AC x1, AL x1. Fog 0.30.

### Round 3 - Aerial Raid
- **Goal:** Four drones are targeting your cover. Destroy all 16 hostiles and protect the road block.
- **Win:** Clear 16 enemies.
- **Bonus:** Shoot down all 4 drones.
- **Threats:** 16 grunts, 4 drones, no robots. Clouds 0.50.

### Round 4 - Commander Crossing
- **Goal:** The Crimson commander crosses the yard under snow. Hold 50 seconds, then destroy it.
- **Win:** Survive 50 s, then kill the Crimson boss.
- **Bonus:** Destroy the LGT gun and Tank Cannon escorts first.
- **Threats:** 14 grunts, 2 drones, LG x1, TC x1. Snow 0.30.

### Round 5 - Tank Column
- **Goal:** A tank column is moving down the road. Destroy all 18 hostiles, tanks included.
- **Win:** Clear 18 enemies.
- **Bonus:** Destroy all 3 tanks without taking damage from them.
- **Threats:** 18 grunts, 2 drones, TC x2, TG x1. Snow 0.30.

### Round 6 - Gauss Line
- **Goal:** Gauss tanks hold the far side of the yard. Hold 55 seconds, then destroy the Crimson Obliterator.
- **Win:** Survive 55 s, then kill the Crimson boss.
- **Bonus:** Destroy both Gauss tanks before the boss arrives.
- **Threats:** 16 grunts, 3 drones, TG x2, RL x1. Snow 0.40.

### Round 7 - Whiteout
- **Goal:** A whiteout hides the enemy. Destroy all 20 hostiles by sound and muzzle flash.
- **Win:** Clear 20 enemies.
- **Bonus:** Finish with at least half your health.
- **Threats:** 20 grunts, 4 drones, AC x2, AL x2. Snow 0.50, Fog 0.70.

### Round 8 - The Blue Commander
- **Goal:** Lightning guns cross-fire from both sides. Hold 60 seconds, then destroy the Blue Obliterator.
- **Win:** Survive 60 s, then kill the Blue boss.
- **Bonus:** Destroy all 4 lightning guns before the boss arrives.
- **Threats:** 16 grunts, 4 drones, LG x2, RL x2. Snow 0.50.

### Round 9 - Drone Corridor
- **Goal:** Six drones fly the corridor toward you in the rain. Destroy all 20 hostiles.
- **Win:** Clear 20 enemies.
- **Bonus:** Let no more than 1 drone reach the cover.
- **Threats:** 20 grunts, 6 drones, AL x2, RL x1. Rain 0.50.

### Round 10 - Midpoint Siege
- **Goal:** The yard's first Lime commander leads a tank siege. Hold 65 seconds, then destroy it. The yard is half cleared.
- **Win:** Survive 65 s, then kill the Lime boss.
- **Bonus:** Destroy all 4 tanks before the boss arrives.
- **Threats:** 18 grunts, 5 drones, TC x2, TG x2, AC x1. Rain 0.50, Clouds 0.60.

### Round 11 - Grunt Wave
- **Goal:** A shift change floods the yard with robots. Destroy all 24.
- **Win:** Clear 24 enemies.
- **Bonus:** Clear the quota in under 3 minutes.
- **Threats:** 24 grunts, AC x2. No drones. Clear.

### Round 12 - Steel Rain
- **Goal:** Cannon fire falls in the storm. Destroy all 22 hostiles under the low clouds.
- **Win:** Clear 22 enemies.
- **Bonus:** Destroy both Tank Cannons before any LGT gun.
- **Threats:** 22 grunts, 5 drones, LG x2, TC x2. Rain 0.70, Clouds 0.80 (min 10 m).

### Round 13 - Double Armor
- **Goal:** The Blue commander arrives behind a wall of armor. Hold 70 seconds, then destroy it.
- **Win:** Survive 70 s, then kill the Blue boss.
- **Bonus:** Destroy at least 3 of the 4 tanks before the boss arrives.
- **Threats:** 20 grunts, 5 drones, TC x2, TG x2, AL x1. Clouds 0.70.

### Round 14 - Skyfall
- **Goal:** Eight drones dive at your cover. Destroy all 22 hostiles.
- **Win:** Clear 22 enemies.
- **Bonus:** Let no more than 2 drones reach the cover.
- **Threats:** 22 grunts, 8 drones, RL x2, AL x2. Fog 0.50.

### Round 15 - The Winter Hold
- **Goal:** Snow hides the approach. Hold 75 seconds, then destroy the Lime Obliterator.
- **Win:** Survive 75 s, then kill the Lime boss.
- **Bonus:** Keep your health above 50% through the entire hold.
- **Threats:** 20 grunts, 6 drones, AC x2, LG x2, TG x2. Snow 0.70, Fog 0.50.

### Round 16 - Overload
- **Goal:** Every robot type is here at once. Destroy all 26 hostiles.
- **Win:** Clear 26 enemies.
- **Bonus:** Destroy one robot of every type within the first 90 seconds.
- **Threats:** 26 grunts, 6 drones, AC, AL, LG, RL, TC, TG x1 each. Snow 0.60.

### Round 17 - Crimson Return
- **Goal:** The Crimson commander returns for revenge. Hold 80 seconds, then destroy it.
- **Win:** Survive 80 s, then kill the Crimson boss.
- **Bonus:** Destroy the 2 Gauss tanks before they fire 8 bursts.
- **Threats:** 22 grunts, 6 drones, TC x2, TG x2, RL x2. Snow 0.70, Fog 0.60.

### Round 18 - The Last Quota
- **Goal:** The last supply convoy rolls through the storm. Destroy all 28 hostiles.
- **Win:** Clear 28 enemies.
- **Bonus:** Finish with no more than 2 drones reaching the cover.
- **Threats:** 28 grunts, 8 drones, AC x2, AL x2, LG x2, RL x2. Snow 0.80, Clouds 0.80 (min 10 m).

### Round 19 - Elite Escort
- **Goal:** The Blue commander is escorted by elite robots. Hold 85 seconds, then destroy it.
- **Win:** Survive 85 s, then kill the Blue boss.
- **Bonus:** Destroy at least 6 of the 8 escort robots before the boss arrives.
- **Threats:** 24 grunts, 8 drones, LG x2, RL x2, TC x2, TG x2. Snow 0.80, Clouds 0.85 (min 9 m), Fog 0.50.

### Round 20 - Final Industrial Assault
- **Goal:** The main gate is the last line. Survive 95 seconds of full assault in the snowstorm, then destroy the Lime Obliterator.
- **Win:** Survive 95 s, then kill the Lime boss. This completes Zone 2 and the campaign.
- **Bonus:** Finish with at least 50 health and shoot down at least 8 of the 10 drones.
- **Threats:** 26 grunts, 10 drones, all six robot types x2. Snow 0.80, Clouds 0.90 (min 8 m), Fog 0.60.

---

## 4. Goal overview (quick view)

| Zone | Clear rounds (quota) | Commander rounds (boss) | Bosses |
|---|---|---|---|
| Zone 1 | 1, 2, 3, 5, 7, 9, 10, 12, 14, 16, 18 (quotas 8 -> 26) | 4, 6, 8, 11, 13, 15, 17, 19, 20 (hold 45 s -> 90 s) | Orange (4, 6), Crimson (8, 11, 17), Blue (13, 15, 19), Lime (20) |
| Zone 2 | 1, 2, 3, 5, 7, 9, 11, 12, 14, 16, 18 (quotas 14 -> 28) | 4, 6, 8, 10, 13, 15, 17, 19, 20 (hold 50 s -> 95 s) | Crimson (4, 6, 17), Blue (8, 13, 19), Lime (10, 15, 20) |

Design rules used for the goals:

1. A round either asks the player to **clear a quota** or to **hold out and kill the commander**, and the goal says which.
2. Each robot type has a **debut round** where the goal names it, so the player knows what to watch for.
3. A goal never asks for something the game cannot check: bonus challenges are clearly separate.
4. Boss rounds always give the hold time in seconds; quota rounds always give the kill count.
5. The last round of each zone is a boss round with the full robot roster.

---

## 5. Technical setup per round (Round Tools fields)

`Grunts` = `enemySpawnCount`; `Timer` = `timeLimitSeconds`; `Drones` = `droneSpawnCount` with `spawnDrones` on (0 = off);
`SD` = `spawnSelfDestruct`; weather = `weatherSnow / Rain / DarkClouds / Fog` and `weatherCloudMinHeight` (default 14 m).

### Zone 1 - Factory

| # | Mode | Boss | Timer | Grunts | SD | Drones | Robots | Weather |
|---|---|---|---|---|---|---|---|---|
| 1 | Clear | - | - | 8 | N | 0 | - | Clear |
| 2 | Clear | - | - | 10 | Y | 0 | - | Clear |
| 3 | Clear | - | - | 12 | Y | 2 | - | Clouds 0.50 |
| 4 | Boss | Orange | 45 | 12 | Y | 0 | - | Clouds 0.50 |
| 5 | Clear | - | - | 14 | Y | 2 | AC x1 | Clear |
| 6 | Boss | Orange | 50 | 14 | Y | 2 | AC x2 | Clear |
| 7 | Clear | - | - | 16 | Y | 3 | AL x2 | Fog 0.40 |
| 8 | Boss | Crimson | 55 | 14 | Y | 0 | AC x1, AL x1 | Fog 0.40 |
| 9 | Clear | - | - | 18 | Y | 4 | AL x2 | Clear |
| 10 | Clear | - | - | 20 | Y | 4 | AC x2, AL x2 | Rain 0.40, Clouds 0.60 |
| 11 | Boss | Crimson | 60 | 16 | Y | 4 | LG x2 | Rain 0.40, Clouds 0.60 |
| 12 | Clear | - | - | 22 | Y | 0 | AC x1 | Clear |
| 13 | Boss | Blue | 63 | 18 | Y | 4 | TC x2 | Clouds 0.60 |
| 14 | Clear | - | - | 20 | Y | 5 | LG x2, RL x2 | Fog 0.50, Clouds 0.60 |
| 15 | Boss | Blue | 70 | 18 | Y | 5 | RL x2, TC x1 | Fog 0.50 |
| 16 | Clear | - | - | 24 | Y | 5 | TG x2, AC x2 | Clear |
| 17 | Boss | Crimson | 75 | 20 | Y | 5 | TC x2, TG x1, LG x1 | Rain 0.50 |
| 18 | Clear | - | - | 26 | Y | 6 | AC x2, AL x2, TG x2 | Rain 0.60, Clouds 0.80 (min 10 m) |
| 19 | Boss | Blue | 80 | 22 | Y | 6 | TC, TG, LG, RL x1 each | Rain 0.60, Clouds 0.80 (min 10 m) |
| 20 | Boss | Lime | 90 | 24 | Y | 8 | AC, AL, LG, RL, TC, TG x2 each | Rain 0.70, Clouds 0.90 (min 8 m), Fog 0.40 |

### Zone 2 - Industrial

| # | Mode | Boss | Timer | Grunts | SD | Drones | Robots | Weather |
|---|---|---|---|---|---|---|---|---|
| 1 | Clear | - | - | 14 | Y | 2 | AC x1 | Clear |
| 2 | Clear | - | - | 16 | Y | 2 | AC x1, AL x1 | Fog 0.30 |
| 3 | Clear | - | - | 16 | Y | 4 | - | Clouds 0.50 |
| 4 | Boss | Crimson | 50 | 14 | Y | 2 | LG x1, TC x1 | Snow 0.30 |
| 5 | Clear | - | - | 18 | Y | 2 | TC x2, TG x1 | Snow 0.30 |
| 6 | Boss | Crimson | 55 | 16 | Y | 3 | TG x2, RL x1 | Snow 0.40 |
| 7 | Clear | - | - | 20 | Y | 4 | AC x2, AL x2 | Snow 0.50, Fog 0.70 |
| 8 | Boss | Blue | 60 | 16 | Y | 4 | LG x2, RL x2 | Snow 0.50 |
| 9 | Clear | - | - | 20 | Y | 6 | AL x2, RL x1 | Rain 0.50 |
| 10 | Boss | Lime | 65 | 18 | Y | 5 | TC x2, TG x2, AC x1 | Rain 0.50, Clouds 0.60 |
| 11 | Clear | - | - | 24 | Y | 0 | AC x2 | Clear |
| 12 | Clear | - | - | 22 | Y | 5 | LG x2, TC x2 | Rain 0.70, Clouds 0.80 (min 10 m) |
| 13 | Boss | Blue | 70 | 20 | Y | 5 | TC x2, TG x2, AL x1 | Clouds 0.70 |
| 14 | Clear | - | - | 22 | Y | 8 | RL x2, AL x2 | Fog 0.50 |
| 15 | Boss | Lime | 75 | 20 | Y | 6 | AC x2, LG x2, TG x2 | Snow 0.70, Fog 0.50 |
| 16 | Clear | - | - | 26 | Y | 6 | AC, AL, LG, RL, TC, TG x1 each | Snow 0.60 |
| 17 | Boss | Crimson | 80 | 22 | Y | 6 | TC x2, TG x2, RL x2 | Snow 0.70, Fog 0.60 |
| 18 | Clear | - | - | 28 | Y | 8 | AC x2, AL x2, LG x2, RL x2 | Snow 0.80, Clouds 0.80 (min 10 m) |
| 19 | Boss | Blue | 85 | 24 | Y | 8 | LG x2, RL x2, TC x2, TG x2 | Snow 0.80, Clouds 0.85 (min 9 m), Fog 0.50 |
| 20 | Boss | Lime | 95 | 26 | Y | 10 | AC, AL, LG, RL, TC, TG x2 each | Snow 0.80, Clouds 0.90 (min 8 m), Fog 0.60 |

Notes:

- Boss rounds ignore `Grunts` for the win condition; the number only paces the grunt waves.
- `config.json` has `enemySpawn.stopSpawningAfterSeconds = 60`. For hold times above 60 s, grunts stop after 60 s unless you raise it.
- Scheduled robots arrive evenly across the round and only 2 are alive at once.
- Existing scenes: `Round 1-1`...`1-5` and `Round 2-1`...`2-6`. The others still need a scene (duplicate a round of the same zone, then run
  **Setup Active Scene Gameplay** and **Rebake Enemy NavMesh**).
- The catalog currently holds older values; this file has not been applied to it.
