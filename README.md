# Medieval Life (working title)

A single-player 3D medieval RPG. It mixes **MMO-style progression** (levels, use-based skills, respawning mobs, daily bounties), a **life sim** (villagers with routines and needs, friendship, marriage, owning houses, jobs) and a **morality system** (good and evil choices that change your title, your aura and how the world treats you).

Built with **Godot 4.7.2 (.NET) and C#**. Everything is made from primitives in code, so it runs without any imported art. Replace pieces with real models as you go.

## Running it

1. Install the **.NET 8 SDK** (or newer) and **Godot 4.7.2 .NET edition**.
2. Open this folder in Godot (Import → `project.godot`).
3. Press **Build** (hammer icon), then **Play** (F5).

You can also build from the command line:

```bash
dotnet build
```

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Camera |
| Shift | Sprint (uses stamina) |
| Space | Jump |
| Left mouse | Attack |
| Right mouse | Block (costs stamina, cuts damage by 80%) |
| E | Interact / talk |
| Tab | Character sheet (stats, skills, quests, relationships, inventory) |
| Esc | Close menus / release the mouse |
| F5 / F9 | Quick save / quick load (also autosaves at every dawn) |

## What's in this first version

**MMO layer**
- XP and levels. Health scales with level.
- Use-based skills that level up as you use them: Swordplay, Endurance, Labor, Trade, Charm.
- Wolves (east, in Wolfwood) and a bandit camp with a chief (north-west). Mobs aggro, chase, leash back home and respawn. Their level shows on a coloured nameplate.
- Daily bounties on the notice board that reset at dawn.

**Life sim**
- A 24-minute day/night cycle with seasons. Torches light up at night.
- Seven villagers with schedules: sleep, work, stroll, then the tavern. Their needs (energy, hunger, social) change what they do and their mood.
- Friendship through chatting and gifts. Everyone has a favourite gift.
- Romance and marriage: reach 80 affection, buy a Gold Ring from Elowen, then propose. Your spouse moves into your home, bakes for you, and grows distant if neglected.
- Property: buy the Hillside Cottage as a home with a bed, or buy the Mill House or Market Stall for daily rent.
- Jobs: chop wood, work Tomas's fields, and trade with shops. Prices improve with Trade skill and friendship.

**Morality**
- Alignment from -100 to 100 and Renown from 0 up, combined into a title such as "Famed Paragon" or "Local Tyrant".
- Good and evil choices: give to or kick the beggar, threaten villagers for gold, pray at the shrine, and moral choices when handing in quests (see *The Stolen Harvest*).
- Villagers greet or fear you based on your alignment, your fame and how much they like you.
- Your aura shifts from blood red to gold as your alignment changes.

## Project layout

```
scripts/
  Core/      Game (autoload singleton), Clock, SaveSystem, InputSetup
  Player/    Player controller, PlayerStats (levels/skills), Morality
  Items/     ItemDatabase (all item definitions), Inventory
  Quests/    QuestDatabase (all quest content), QuestManager
  Npc/       Npc (schedule/needs/barks), NpcRegistry (villager definitions),
             NpcDialogue (all conversation menus), Relationships
  Combat/    Enemy AI, EnemySpawner, EnemyDefs, IDamageable
  World/     Main (scene root + day/night), WorldBuilder (builds the map),
             Interactable, PropertyManager, LifeActions
  UI/        Hud (bars, clock, log, dialogue box, character sheet)
scenes/Main.tscn   One node that runs Main.cs
```

**How it fits together:** `Game` is an autoload that owns all persistent state (clock, stats, morality, inventory, quests, relationships, property). Gameplay nodes call into it, for example `Game.I.Quests.OnEnemyKilled("wolf")`. The HUD reads from it every frame. Saving serializes each system into `SaveData`, stored as JSON at `user://savegame.json`.

### Adding content

- **Item:** add a line in `ItemDatabase`.
- **Quest:** add a `QuestDef` in `QuestDatabase`. The giver NPC offers it automatically. Set `Good`/`Evil` to add a moral choice at turn-in.
- **Villager:** add an `NpcDef` in `NpcRegistry`, then call `SpawnNpc(...)` in `WorldBuilder.BuildVillage`.
- **Enemy:** add an `EnemyDef`, then place an `EnemySpawner` in `WorldBuilder`.
- **Interactive object:** use `WorldBuilder.Prop(...)` with a prompt and a lambda.

## Suggested next steps

1. **Art pass:** swap the capsules and boxes for `.glb` models (Kenney, Quaternius and Synty make good medieval packs) and add an `AnimationTree` for the player.
2. **Navigation:** bake a `NavigationRegion3D` and give NPCs and enemies a `NavigationAgent3D`. NPCs currently steer in straight lines with a sidestep fallback.
3. **Data-driven content:** move items, quests and NPCs from code into JSON or Godot `Resource` files.
4. **Combat depth:** combos, a dodge roll, ranged weapons, spells and hit reactions.
5. **Life-sim depth:** children, house decoration, more jobs, festivals, villager-to-villager relationships.
6. **Appearance changes:** make morality and age visibly change the character model over time.
7. **Main menu and settings:** right now the game autoloads an existing save on start.
