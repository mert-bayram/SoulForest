# SoulForest

**English** · [Türkçe](README.tr.md)

[Watch the trailer](https://www.youtube.com/watch?v=g9hA5-JIu0Q) · [Download for Windows x64](https://github.com/mert-bayram/SoulForest/releases/latest) · [Development](#development)

SoulForest is a first-person survival game for 1–4 players, designed around online co-op and incremental progression. We built the original game in two days at **Bursa Game Jam 2026**, where it received the **Best Music** award.

SoulForest is available in English and Turkish.

[![Watch the SoulForest trailer on YouTube. A mage fights the sixth wave in the forest clearing.](docs/screenshots/mage.png)](https://www.youtube.com/watch?v=g9hA5-JIu0Q)

## Side Effect

In a moonlit forest clearing, your team faces endless waves of enemies and a boss every fifth wave. Choose from **3 classes, 9 weapons, and 63 augments**. You can play solo or team up with up to three friends.

The jam theme, *Side Effect*, shapes how you grow stronger. An augment that gives you an advantage can also make the next wave harder for your whole team.

- **During a wave**, fight off enemies and stay alive.
- **Between waves**, upgrade your gear and prepare for the next fight.
- **Between runs**, build on your progress to push further next time.

<p align="center">
  <a href="docs/screenshots/knight.png"><img src="docs/screenshots/knight.png" width="49%" alt="A knight faces the boss at close range with a scythe"></a>
  <a href="docs/screenshots/archer.png"><img src="docs/screenshots/archer.png" width="49%" alt="An archer aims at the boss from across the clearing"></a>
</p>

## Play on Windows

Download the Windows x64 ZIP under **Assets** on the [releases page](https://github.com/mert-bayram/SoulForest/releases/latest). Extract the entire archive and run `SoulForest.exe`. Keep the executable and its accompanying files together.

## Development

SoulForest is written in **C#** and runs on **Unity 6000.6.12f1** with the **Universal Render Pipeline**. The Windows build targets x86-64.

### Multiplayer and recovery

[GameSession](Assets/_Game/Network/GameSession.cs) connects players through Unity Multiplayer Services and Relay. One player hosts the match. [WaveDirector](Assets/_Game/Enemies/WaveDirector.cs) uses Netcode for GameObjects to keep wave progression in sync across clients.

The host shares [compressed checkpoints](Assets/_Game/Network/GameSession.Recovery.cs) with clients. If another player takes over as host, they can [restore the match](Assets/_Game/Enemies/WaveDirector.Recovery.cs) from the latest checkpoint.

### Combat and animation

The host [validates attacks and calculates damage](Assets/_Game/Combat/KnightCombat.cs). Each client uses shared timing data to play weapon animations locally. The [character animation system](Assets/_Game/Player/MaviMotion.cs) combines movement and combat state to pose the character in real time, so attacks blend with ongoing movement.

### Persistence and localization

- [Permanent progression](Assets/_Game/Economy/PersistentProgress.cs) stores upgrades as JSON in Unity PlayerPrefs, separate from the multiplayer checkpoint.
- [GameLocaleSelector](Assets/_Game/UI/GameLocaleSelector.cs) resolves the language on each device. The interface reads text from [English and Turkish string tables](Assets/_Game/Localization) through Unity Localization.
- [Editor tests](Assets/_Game/Tests/Editor) verify core gameplay systems and how they interact.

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
