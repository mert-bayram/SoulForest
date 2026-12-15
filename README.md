# SoulForest

**First-person survival for 1–4 players on Windows**

Survive waves of creatures in a moonlit forest clearing. Play solo or share the fight with up to three friends. Every fifth wave brings a boss. A run ends when the last player falls.

SoulForest was built for a game jam around the theme **Side Effect**. Between waves, you can spend gold at the Devil's Eye to choose one of three deals. Each grants a benefit at a cost. A faster attack might leave you with less health for the next wave.

## Choose a class

| Class | Starting weapon | Play style |
| --- | --- | --- |
| Knight | Greatsword | Fight at close range, reduce incoming damage with your shield and sweep through groups of enemies. |
| Mage | Blazing Wand | Launch explosive fireballs and trade higher mana costs for extra damage. |
| Archer | Ice Bow | Slow enemies with quick shots or draw the bow fully for greater range and damage. |

## Play a run

Choose a solo match, host a room or join a friend with a room code. Public rooms also appear in the game browser. In online matches, one player hosts the session.

1. **Survive the wave.** Collect gold and experience as a team. Hold the interact key near a fallen teammate to revive them.
2. **Prepare for the next fight.** Spend skill points, upgrade weapons, place turrets or make a deal. Use the shared bank to help teammates afford upgrades.
3. **Ready up.** The break ends early when everyone is ready. Each player starts the next wave at full health.
4. **Improve between runs.** Spend permanent experience on upgrades before starting another match.

## Default controls

| Input | Action |
| --- | --- |
| WASD / Space | Move / Jump |
| Left Ctrl / Left Shift | Dash / Crouch or slide |
| Left mouse button | Attack. Hold and release to draw and fire a bow. |
| Right mouse button | Aim with a bow |
| Q / E | Class ability / Weapon ability |
| F / H | Interact / Move a turret |
| B / R | Toggle the shop / Toggle ready status |

Open the shop between waves and select the gear icon to adjust settings or return to the main menu.

## Run in Unity

Use **Unity 6000.6.12f1** and **Git LFS**. The project uses the Universal Render Pipeline, Netcode for GameObjects and Unity Relay.

1. Install Git LFS with `git lfs install`.
2. Clone the repository using the URL from the **Code** menu. Run `git lfs pull` in the project directory.
3. Open the project in Unity Hub and wait for package resolution and asset import to finish.
4. Open [MainMenu](Assets/_Game/Scenes/MainMenu.unity) and press **Play**. The game loads [ForestArena](Assets/_Game/Scenes/ForestArena.unity) when a match starts.

## Assets and licenses

The soundtrack was composed for the game. Sound effects include [CC0 audio assets](https://kenney.nl/assets) and the [80 CC0 RPG sound effects pack](https://opengameart.org/content/80-cc0-rpg-sfx). The [MedievalSharp font](Assets/_Game/Fonts/MedievalSharp/OFL.txt) is distributed under the SIL Open Font License.
