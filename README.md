# SoulForest

**First-person wave survival · Solo or 2–4 player online co-op · Windows x64**

[**Download for Windows**](https://github.com/mert-bayram/SoulForest/releases/latest) · [Controls](#default-controls) · [Open in Unity](#open-in-unity)

Hold a moonlit forest clearing against endless waves of enemies. Every fifth wave brings a boss. Between fights, spend gold on weapons, place turrets, or take a deal that could make the next wave harder for everyone.

SoulForest was made for a game jam with the theme **Side Effect**. At the Devil’s Eye, you pay to choose one of three deals. Take *Wolf’s Call* (*Kurt Çağrısı*) and you’ll deal 20% more damage, but an extra elite will hunt your team on every non-boss wave.

## Start a match

Download the **Windows x64 ZIP** under **Assets** on the [latest release](https://github.com/mert-bayram/SoulForest/releases/latest). Extract the entire archive and run `SoulForest.exe`. Keep `SoulForest_Data` and the other files beside the executable.

The game interface is in **Turkish**. Enter a name in **Oyuncu adı**, select **Oyna**, then choose **Oyna** again to see the game modes.

| To play | Choose |
| --- | --- |
| Solo | Pick a class and select **Tek oyunculu**. |
| Host | Select **Çok oyunculu → Maç oluştur**. Choose a public or private room, select **Lobiyi oluştur**, and share the code. |
| Join | Select **Çok oyunculu → Maça gir**. Enter a room code and select **Katıl**, or choose a public room. |

For online play, everyone should use the same release. Choose a class and select **Hazırım**. The match starts when the whole lobby is ready.

## Choose a loadout

Each class starts with one weapon. Buy the other two in the shop during a run. Your class ability stays on **Q** when you switch weapons. **E** uses the equipped weapon’s ability.

| Class | Starting weapon | Class ability and side effect | Other weapons |
| --- | --- | --- | --- |
| **Knight** | <img src="https://media.githubusercontent.com/media/mert-bayram/SoulForest/main/Assets/_Game/UI/Resources/WeaponIcons/Greatsword.png" width="56" alt=""><br>Greatsword | Take 80% less damage, but deal 20% less in return. | Katana, Death Scythe |
| **Archer** | <img src="https://media.githubusercontent.com/media/mert-bayram/SoulForest/main/Assets/_Game/UI/Resources/WeaponIcons/Ice%20Bow.png" width="56" alt=""><br>Ice Bow | Refill your dashes and run faster. When the boost ends, you slow down for five seconds. | Infernal Bow, Void Bow |
| **Mage** | <img src="https://media.githubusercontent.com/media/mert-bayram/SoulForest/main/Assets/_Game/UI/Resources/WeaponIcons/Blazing%20Wand.png" width="56" alt=""><br>Blazing Wand | Deal 50% more damage while spending 30% more mana. | Magic Book, Starwand |

## Survive together

- **During a wave**, the team shares gold and XP regardless of who lands the final hit. Hold **F** near a fallen teammate to revive them. The run ends when everyone is down.
- **Between waves**, open the shop with **B** to spend skill points, upgrade weapons, or buy turrets. Deposit spare gold in the shared bank to help a teammate. Everyone starts the next wave at full health.
- **After a run**, spend permanent XP under **Kalıcı gelişim**. Progress is saved on the computer you played on.

## Default controls

| Input | Action |
| --- | --- |
| WASD / Space | Move / Jump |
| Left Ctrl / Left Shift | Dash / Crouch or slide |
| Left mouse button | Attack. With a bow, hold to draw and release to fire. A longer draw increases range and damage. |
| Right mouse button | Aim with a bow |
| Q / E | Class ability / Weapon ability |
| F | Interact, revive a teammate, or repair a turret |
| H | Move a turret |
| B / R | Open or close the shop / Toggle ready between waves |

Select the gear in the shop to change settings or return to the main menu.

## Open in Unity

The project uses **Unity 6000.6.12f1**, the Universal Render Pipeline, Netcode for GameObjects, and Unity Multiplayer Services with Relay.

1. Install the [pinned Unity Editor version](ProjectSettings/ProjectVersion.txt) and [Git LFS](https://git-lfs.com/).
2. Clone the project and fetch the binary assets.

   ```sh
   git lfs install
   git clone https://github.com/mert-bayram/SoulForest.git
   cd SoulForest
   git lfs pull
   ```

3. Add the project folder in Unity Hub. Wait for package resolution and asset import to finish.
4. Open [MainMenu](Assets/_Game/Scenes/MainMenu.unity) and press **Play**. Starting a match loads [ForestArena](Assets/_Game/Scenes/ForestArena.unity).

For a Windows build, open **File → Build Profiles**, select **Windows** and **x86-64**, and keep **MainMenu** first and **ForestArena** second in the scene list.

## Audio and font credits

The soundtrack was composed for SoulForest. Sound effects include [Kenney assets](https://kenney.nl/assets) and [80 CC0 RPG sound effects](https://opengameart.org/content/80-cc0-rpg-sfx). [MedievalSharp](Assets/_Game/Fonts/MedievalSharp/OFL.txt) is distributed under the SIL Open Font License.
