# SoulForest

**English** · [Türkçe](README.tr.md)

[Download for Windows x64](https://github.com/mert-bayram/SoulForest/releases/latest) · [Controls](#controls) · [Development](#development)

SoulForest is a first-person survival game for 1–4 players, designed around online co-op and incremental progression. We built the original game in two days at **Bursa Game Jam 2026**, where it received the **Best Music** award.

## Side Effect

In a moonlit forest clearing, your team faces endless waves of enemies and a boss every fifth wave. Choose from **3 classes, 9 weapons, and 63 augments**. You can play solo or team up with up to three friends.

The jam theme, *Side Effect*, shapes the deals you make between waves. Spend gold at the Devil’s Eye to choose one of three augments. Some choices affect the whole team. Take *Wolf’s Call* (*Kurt Çağrısı*) and you deal 20% more damage, but the team faces an extra elite enemy on every non-boss wave.

- **During a wave**, everyone shares gold and XP regardless of who lands the final hit. Revive fallen teammates to keep the run alive. The run ends when everyone is down.
- **Between waves**, spend skill points, upgrade weapons, and place turrets. Deposit spare gold in the shared bank to help a teammate afford an upgrade.
- **Between runs**, spend permanent XP on upgrades that carry over to your next attempt. The game saves this progress locally.

## Play on Windows

Download the Windows x64 ZIP under **Assets** on the [releases page](https://github.com/mert-bayram/SoulForest/releases/latest). Extract the entire archive and run `SoulForest.exe`. Keep the executable and its accompanying files together.

SoulForest starts in Turkish on Turkish systems and in English elsewhere. Open **Settings → Language** to switch languages or return to **System language**. The game remembers your choice on this computer.

Enter a **Player name** and select **Play → Play**.

| Mode | Menu path |
| --- | --- |
| Solo | Pick a class and select **Single player**. |
| Host | Select **Multiplayer → Host game**. Choose a public or private room, select **Create lobby**, and share the code. |
| Join | Select **Multiplayer → Join game**. Pick a public room or enter a code and select **Join**. |

For online play, use the same release as your teammates. Choose a class and select **Ready**. The match starts when everyone is ready.

## Controls

| Input | Action |
| --- | --- |
| WASD / Space | Move / Jump |
| Left Ctrl / Left Shift | Dash / Crouch or slide |
| Left mouse button | Attack. With a bow, hold to draw and release to shoot. |
| Right mouse button | Aim with a bow |
| Q / E | Class ability / Weapon ability |
| F | Interact, revive a teammate, or repair a turret |
| H | Move a turret |
| B / R | Toggle the shop / Toggle ready between waves |

Open the shop and select the gear icon to change settings or return to the main menu.

## Development

SoulForest uses **C#**, **Unity 6000.6.12f1**, and the **Universal Render Pipeline**. The Windows build targets x86-64.

| System | Implementation |
| --- | --- |
| [Networking](Assets/_Game/Network) | One player hosts the match. Netcode for GameObjects synchronizes gameplay, and Unity Multiplayer Services connects players through Relay. If the host leaves, another player can take over and the current wave may restart. |
| [Wave management](Assets/_Game/Enemies/WaveDirector.cs) | The host manages enemy spawning, boss waves, and the effect of team augments on upcoming waves. |
| [Progression](Assets/_Game/Economy) | Weapons, augments, and the shared bank belong to the current run. Permanent upgrades persist on the local machine. |

### Run from source

1. Install the [project’s Unity Editor version](ProjectSettings/ProjectVersion.txt) and [Git LFS](https://git-lfs.com/).
2. Clone the repository and download the binary assets.

   ```sh
   git lfs install
   git clone https://github.com/mert-bayram/SoulForest.git
   cd SoulForest
   git lfs pull
   ```

3. Open the project in Unity Hub and wait for package resolution and asset import to finish.
4. Open [MainMenu](Assets/_Game/Scenes/MainMenu.unity) and press **Play**. Starting a match loads [ForestArena](Assets/_Game/Scenes/ForestArena.unity).

For a Windows build, open **File → Build Profiles** and select **Windows** with **x86-64** architecture. Keep **MainMenu** first and **ForestArena** second in the scene list.

## Audio and typography

The soundtrack was composed for SoulForest. Sound effects include assets from [Kenney](https://kenney.nl/assets) and the [80 CC0 RPG sound effects pack](https://opengameart.org/content/80-cc0-rpg-sfx). [MedievalSharp](Assets/_Game/Fonts/MedievalSharp/OFL.txt) is distributed under the SIL Open Font License.
