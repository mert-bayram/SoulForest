# Ses ekleme rehberi

2026-12-13'ten beri bütün `SoundId` slotları ve `MainMenu`/`Match` müzikleri dolu; `BossWave` ve `Defeat` bilerek boş (aşağıdaki tablolar). Bütün sesler ve müzikler tek bir katalogdan çalar. Kod değiştirmeden sesi eklemek veya değiştirmek yeterli.

## Nereye?

1. Ses dosyalarını `Assets/_Game/Audio/Clips/` altına koyun (alt klasör serbest). WAV, OGG veya MP3 uygundur; kısa efektler için import'ta **Load Type: Decompress On Load**, müzik için **Streaming** önerilir.
2. `Assets/_Game/Audio/Resources/SoundLibrary.asset` dosyasını seçin. Inspector'da her olay için bir satır vardır (`Sounds`), müzik için dört satır vardır (`Music`).
3. İlgili satırın `Clips` listesine dosyayı sürükleyin. Birden fazla klip verilirse her seferinde rastgele biri çalar.
4. Play Mode'da deneyin. Boş satır sessizdir, hata vermez.

Dosyanın adı veya yeri önemli değildir. Önemli olan, kataloğun doğru satırına atanmasıdır. Kaynak/lisans bilgisini bu dosyadaki **Atanmış sesler** tablosuna yazın (2026-12-13 kullanıcı isteği; önceki kural CONTENT_CATALOG idi).

## Satır ayarları

| Alan | Anlamı |
| --- | --- |
| `Volume` | 0–1 ses seviyesi (oyuncunun Efektler ayarıyla çarpılır) |
| `Pitch` | Rastgele perde aralığı (x–y). Tekrar eden seslerin aynı duyulmasını önler; 1–1 sabit |
| `Spatial` | Açık: olayın yerinden gelir, uzaklaştıkça azalır. Kapalı: her yerde aynı (UI, dalga, level) |
| `Min/Max Distance` | Spatial seste bu mesafeye kadar tam ses, `Max`'tan sonra sessiz (metre) |
| `Min Interval` | Aynı ses bu süreden (sn) sık başlamaz; aynı anda düşen 20 altın tek tek patlamaz |

Müzik satırlarında `Clip` (tek parça, döngüde çalar), `Clips` (çalma listesi: sırayla çalar, bitince başa döner; doluysa `Clip` yerine kullanılır), ses seviyesi ve `End Silence` vardır. `End Silence`, parçaların sonundaki sessizliğin saniyesidir; sıradaki parçaya cross-fade bu kadar erken başlar ve geçişte boşluk duyulmaz. `Music Fade Seconds` geçiş süresidir. Satırlar: `MainMenu` (menü ve lobi), `Match` (maç), `BossWave` (boss dalgası sürerken; boşsa `Match` listesi kesintisiz devam eder), `Defeat` (yenilgi ve sonuç ekranı; boşsa müzik söner). Parça kendiliğinden biterse de sıradakine geçilir; pencere odağını kaybedince parça atlanmaz.

## Olaylar

| Grup | Satırlar |
| --- | --- |
| Silah saldırısı | `DoubleswordAttack`, `KatanaAttack`, `ShortbowShot`, `StarwandBolt`, `GrimoireStarFall` (yıldızın düşeceği yerde), `GrimoireStarImpact`, `StaffBolt` (Asa) |
| Yetenekler | `KnightQ/E`, `MageQ/E`, `ArcherQ/E` (yetenek kullanılıp bekleme süresi başlayınca) |
| Düşman | `Melee/Ranged/Elite/Boss` + `Hit` (ölümcül olmayan vuruş), `Death`, `Warning` (saldırı uyarısı başlarken), `Move` (hareket ederken 1,4 sn'de bir), `Attack` (vuruş anı); Uçan Göz: `FlyingEyeMove/Warning/Attack/Hit/Death` |
| Oyuncu | `PlayerHurt`, `PlayerDown`, `PlayerRevive` |
| Ekonomi | `GoldPickup`, `XpPickup` (küre oyuncuya ulaşınca), `LevelUp` (yalnız kendi level'in), `ShopBuy` (dükkân silah/yükseltme/taret satın alma) |
| Şeytanın Gözü | `SlotSpin` (makaralar dönmeye başlarken), `SlotStop` (her makara durunca), `SlotTake` (kart alınınca), `SlotReroll` (slot yenilenince); hepsi 2D, yalnız kendi ekranında |
| Dalga | `WaveStart`, `WaveEnd`, `BossIntro` (boss dalgası başlarken `WaveStart` yerine) |
| Taret | `TurretFire`, `TurretBreak` |
| Arayüz | `UiClick` (UI Toolkit düğmeleri ve toggle'ları: ana menü, lobi, ayarlar, oturum paneli; IMGUI dükkân düğmeleri tık sesi çalmaz) |

Ağ olayları her istemcide çalar; diğer oyuncuların, düşmanların ve taretlerin sesleri konumludur.

## Geliştiriciler için

- Çalma: `AudioManager.Play(SoundId, konum)` veya `AudioManager.Play2D(SoundId)`. Yalnız o bilgisayarda çalar. Bütün oyuncuların duyması için her peer'de çalışan koddan çağırın (`ClientsAndHost` RPC, NetworkVariable değişimi). Nesne despawn olurken: `WaveDirector.Instance.BroadcastSound(id, konum)` (host).
- Yeni olay: `SoundId` enum'unun sonuna ekleyin (düşman grubunun sırası `Hit, Death, Warning` kalmalı). Katalog açılınca satır kendiliğinden eklenir.
- Ses seviyeleri `GameSettings.MasterVolume/MusicVolume/SfxVolume` (Ayarlar menüsü). AudioMixer kullanılmıyor.
- Eklenti olayları (2026-12-12, boş slot): `AugmentMiss` (ISKA), `AugmentEvade` (KAÇINDI), `AugmentSwap` (Ruh Değişimi yer değiştirme, yalnız yer değiştiren oyuncuda 2D).
- Altın otomatik yetenek ve ok eklentisi olayları (2026-12-12, boş slot): `LightningFlash`, `Thunder`, `FireballHit`, `ArrowNova`, `StarCall`, `TornadoStart`, `ArrowBlast`, `ArrowBounce`.

## Atanmış sesler (2026-12-13)

Ses efektleri için ekip CC0 paketleri proje kökündeki `SesPaketleri/` klasörüne indirdi (`.gitignore`'da, repoya girmez). Yalnız seçilen dosyalar `Assets/_Game/Audio/Clips/<Kategori>/<Slot>_NN` adıyla kopyalandı. Bir slotta 2–3 varyant varsa her seferinde biri rastgele çalar ve perde ±%5 oynar; tek varyantlı slotlarda perde ±%8 oynar. Jingle'ların perdesi sabittir. “+N dB”, sessiz kaynağa kopyalarken uygulanan kazançtır (tepe ≤ −1 dBFS, OGG Vorbis olarak yeniden yazıldı). `SlotSpin` Kenney `tick_001/002/004` seslerinden derlendi: 1,9 sn boyunca giderek yavaşlayan tıkırtılar.

**Ses düzeyi:** Her dosyanın en yüksek 400 ms'lik RMS değeri ölçüldü. Slot `Volume`, bu değeri gruba göre şu hedeflere getirir:

| Grup | Hedef |
| --- | --- |
| Efekt | −18 dBFS |
| Düşman vuruş/uyarı/saldırı | −20 dBFS |
| Hareket | −33 dBFS (`minInterval` 0,25 sn, en çok 22 m) |
| Arayüz | −28 dBFS |
| Toplama | −25 dBFS |
| Yumuşak (Şeytanın Gözü, eklenti) | −24 dBFS |
| Jingle | −19 dBFS |

**Import ayarları:**
- Kısa efektler: Decompress On Load, Vorbis kalite 0,7.
- 3D (spatial) slotların klipleri: Force To Mono.
- Müzik: Streaming, Load In Background, Vorbis 0,7.
- Hareket sesleri dosyada döngü değildir. `EnemyBase` bunları havuzdaki tek seferlik kaynaktan 1,4 sn'de bir çalar; döngüye alınan bir klip hiç durmazdı.

**Lisanslar (yalnız ses efektleri; müzikler ekip yapımı, aşağıda):**
- Kenney paketlerinin lisansı (CC0) zip içindeki `License.txt` dosyasında yazar.
- rubberduck paketleri OpenGameArt'ta CC0 olarak listelenir.

| Slot | Dosya(lar) | Kaynak dosya | Paket | Yazar | Lisans | Link | Volume |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `DoubleswordAttack` | `Weapons/DoubleswordAttack_01.ogg`, `Weapons/DoubleswordAttack_02.ogg`, `Weapons/DoubleswordAttack_03.ogg` | blade_01.ogg, blade_02.ogg, blade_03.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `KatanaAttack` | `Weapons/KatanaAttack_01.ogg`, `Weapons/KatanaAttack_02.ogg` | knifeSlice.ogg, knifeSlice2.ogg | Kenney RPG Audio | Kenney | CC0 | https://kenney.nl/assets/rpg-audio | 1.00 |
| `ShortbowShot` | `Weapons/ShortbowShot_01.ogg`, `Weapons/ShortbowShot_02.ogg` | cloth1.ogg (+3.0 dB), creak3.ogg (+3.8 dB) | Kenney RPG Audio | Kenney | CC0 | https://kenney.nl/assets/rpg-audio | 1.00 |
| `StarwandBolt` | `Weapons/StarwandBolt_01.ogg` | spell_01.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 0.87 |
| `GrimoireStarFall` | `Weapons/GrimoireStarFall_01.ogg`, `Weapons/GrimoireStarFall_02.ogg` | book_01.ogg, book_03.ogg (+5.2 dB) | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `GrimoireStarImpact` | `Weapons/GrimoireStarImpact_01.ogg`, `Weapons/GrimoireStarImpact_02.ogg` | impactMining_000.ogg, impactMining_004.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 0.87 |
| `StaffBolt` | `Weapons/StaffBolt_01.ogg`, `Weapons/StaffBolt_02.ogg` | spell_fire_06.ogg (+10.5 dB), spell_fire_07.ogg (+11.8 dB) | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `KnightQ` | `Abilities/KnightQ_01.ogg`, `Abilities/KnightQ_02.ogg` | impactPlate_medium_000.ogg, impactPlate_medium_001.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 1.00 |
| `KnightE` | `Abilities/KnightE_01.ogg`, `Abilities/KnightE_02.ogg` | metal_02.ogg, metal_03.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `MageQ` | `Abilities/MageQ_01.ogg` | spell_02.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `MageE` | `Abilities/MageE_01.ogg`, `Abilities/MageE_02.ogg` | bookFlip1.ogg, book_02.ogg (+5.1 dB) | Kenney RPG Audio; 80 CC0 RPG SFX | Kenney, rubberduck | CC0 | https://kenney.nl/assets/rpg-audio https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `ArcherQ` | `Abilities/ArcherQ_01.ogg`, `Abilities/ArcherQ_02.ogg` | clothBelt.ogg (+3.4 dB), clothBelt2.ogg (+6.0 dB) | Kenney RPG Audio | Kenney | CC0 | https://kenney.nl/assets/rpg-audio | 1.00 |
| `ArcherE` | `Abilities/ArcherE_01.ogg`, `Abilities/ArcherE_02.ogg` | creak1.ogg (+6.6 dB), creak2.ogg (+7.0 dB) | Kenney RPG Audio | Kenney | CC0 | https://kenney.nl/assets/rpg-audio | 1.00 |
| `MeleeMove` | `Enemies/MeleeMove_01.ogg`, `Enemies/MeleeMove_02.ogg`, `Enemies/MeleeMove_03.ogg` | footstep_grass_000.ogg, footstep_grass_001.ogg, footstep_grass_002.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 0.50 |
| `MeleeWarning` | `Enemies/MeleeWarning_01.ogg`, `Enemies/MeleeWarning_02.ogg` | grunt_01.ogg, grunt_03.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.89 |
| `MeleeAttack` | `Enemies/MeleeAttack_01.ogg`, `Enemies/MeleeAttack_02.ogg`, `Enemies/MeleeAttack_03.ogg` | grunt_02.ogg, grunt_04.ogg, grunt_05.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.71 |
| `MeleeHit` | `Enemies/MeleeHit_01.ogg`, `Enemies/MeleeHit_02.ogg` | hurt_01.ogg, hurt_02.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.70 |
| `MeleeDeath` | `Enemies/MeleeDeath_01.ogg`, `Enemies/MeleeDeath_02.ogg` | die_01.ogg, die_02.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.81 |
| `RangedMove` | `Enemies/RangedMove_01.ogg`, `Enemies/RangedMove_02.ogg` | footstep_grass_003.ogg, footstep_grass_004.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 0.50 |
| `RangedWarning` | `Enemies/RangedWarning_01.ogg`, `Enemies/RangedWarning_02.ogg` | troll_01.ogg, troll_03.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.60 |
| `RangedAttack` | `Enemies/RangedAttack_01.ogg`, `Enemies/RangedAttack_02.ogg`, `Enemies/RangedAttack_03.ogg` | spit_01.ogg, spit_02.ogg, spit_03.ogg (+4.5 dB) | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 1.00 |
| `RangedHit` | `Enemies/RangedHit_01.ogg`, `Enemies/RangedHit_02.ogg` | hurt_04.ogg, hurt_05.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.44 |
| `RangedDeath` | `Enemies/RangedDeath_01.ogg`, `Enemies/RangedDeath_02.ogg` | die_03.ogg, die_04.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.77 |
| `FlyingEyeMove` | `Enemies/FlyingEyeMove_01.ogg`, `Enemies/FlyingEyeMove_02.ogg`, `Enemies/FlyingEyeMove_03.ogg` | slime_01.ogg, slime_03.ogg, slime_04.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.40 |
| `FlyingEyeWarning` | `Enemies/FlyingEyeWarning_01.ogg`, `Enemies/FlyingEyeWarning_02.ogg` | weird_01.ogg, weird_02.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.97 |
| `FlyingEyeAttack` | `Enemies/FlyingEyeAttack_01.ogg`, `Enemies/FlyingEyeAttack_02.ogg` | weird_07.ogg, weird_09.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.62 |
| `FlyingEyeHit` | `Enemies/FlyingEyeHit_01.ogg`, `Enemies/FlyingEyeHit_02.ogg` | slime_02.ogg, slime_06.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 1.00 |
| `FlyingEyeDeath` | `Enemies/FlyingEyeDeath_01.ogg`, `Enemies/FlyingEyeDeath_02.ogg` | burble_01.ogg (+3.5 dB), burble_02.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 1.00 |
| `EliteMove` | `Enemies/EliteMove_01.ogg`, `Enemies/EliteMove_02.ogg` | breath.ogg, breath_02.ogg | 80 CC0 creature SFX; 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.25 |
| `EliteWarning` | `Enemies/EliteWarning_01.ogg` | howl.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.47 |
| `EliteAttack` | `Enemies/EliteAttack_01.ogg`, `Enemies/EliteAttack_02.ogg` | scream_01.ogg, scream_02.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.44 |
| `EliteHit` | `Enemies/EliteHit_01.ogg`, `Enemies/EliteHit_02.ogg` | monster_13.ogg, monster_16.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.95 |
| `EliteDeath` | `Enemies/EliteDeath_01.ogg`, `Enemies/EliteDeath_02.ogg` | monster_04.ogg, monster_07.ogg | 80 CC0 creature SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | 0.48 |
| `BossMove` | `Enemies/BossMove_01.ogg` | stomp_01.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.22 |
| `BossWarning` | `Enemies/BossWarning_01.ogg`, `Enemies/BossWarning_02.ogg` | roar_02.ogg, roar_04.ogg | 80 CC0 creature SFX; 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creature-sfx https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.59 |
| `BossAttack` | `Enemies/BossAttack_01.ogg`, `Enemies/BossAttack_02.ogg` | creature_roar_01.ogg, creature_roar_03.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 0.42 |
| `BossHit` | `Enemies/BossHit_01.ogg`, `Enemies/BossHit_02.ogg` | creature_hurt_01.ogg, creature_hurt_02.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 0.81 |
| `BossDeath` | `Enemies/BossDeath_01.ogg`, `Enemies/BossDeath_02.ogg` | roar_05.ogg, creature_die_01.ogg | 80 CC0 creature SFX #2; 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 https://opengameart.org/content/80-cc0-rpg-sfx | 0.67 |
| `PlayerHurt` | `Player/PlayerHurt_01.ogg`, `Player/PlayerHurt_02.ogg`, `Player/PlayerHurt_03.ogg` | human_01.ogg, human_02.ogg, human_04.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.72 |
| `PlayerDown` | `Player/PlayerDown_01.ogg`, `Player/PlayerDown_02.ogg` | human_03.ogg, human_07.ogg | 80 CC0 creature SFX #2 | rubberduck | CC0 | https://opengameart.org/content/80-cc0-creture-sfx-2 | 0.59 |
| `PlayerRevive` | `Player/PlayerRevive_01.ogg` | item_gem_04.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `GoldPickup` | `Economy/GoldPickup_01.ogg`, `Economy/GoldPickup_02.ogg`, `Economy/GoldPickup_03.ogg` | item_coins_01.ogg, item_coins_02.ogg, item_coins_03.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `XpPickup` | `Economy/XpPickup_01.ogg`, `Economy/XpPickup_02.ogg` | item_gem_01.ogg, item_gem_03.ogg | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 0.94 |
| `LevelUp` | `Economy/LevelUp_01.ogg` | jingles_PIZZI12.ogg | Kenney Music Jingles | Kenney | CC0 | https://kenney.nl/assets/music-jingles | 0.45 |
| `ShopBuy` | `Shop/ShopBuy_01.ogg`, `Shop/ShopBuy_02.ogg` | chips-handle-5.ogg, chips-stack-3.ogg | Kenney Casino Audio | Kenney | CC0 | https://kenney.nl/assets/casino-audio | 1.00 |
| `WaveStart` | `Waves/WaveStart_01.ogg` | jingles_HIT11.ogg | Kenney Music Jingles | Kenney | CC0 | https://kenney.nl/assets/music-jingles | 0.59 |
| `WaveEnd` | `Waves/WaveEnd_01.ogg` | jingles_PIZZI07.ogg | Kenney Music Jingles | Kenney | CC0 | https://kenney.nl/assets/music-jingles | 0.62 |
| `BossIntro` | `Waves/BossIntro_01.ogg` | jingles_HIT15.ogg | Kenney Music Jingles | Kenney | CC0 | https://kenney.nl/assets/music-jingles | 0.99 |
| `TurretFire` | `Turrets/TurretFire_01.ogg`, `Turrets/TurretFire_02.ogg` | metalLatch.ogg, wood_03.ogg | Kenney RPG Audio; 80 CC0 RPG SFX | Kenney, rubberduck | CC0 | https://kenney.nl/assets/rpg-audio https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `TurretBreak` | `Turrets/TurretBreak_01.ogg`, `Turrets/TurretBreak_02.ogg` | impactPlank_medium_001.ogg, impactPlank_medium_002.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 0.99 |
| `UiClick` | `UI/UiClick_01.ogg`, `UI/UiClick_02.ogg` | click_001.ogg, click_003.ogg | Kenney Interface Sounds | Kenney | CC0 | https://kenney.nl/assets/interface-sounds | 0.34 |
| `AugmentMiss` | `Augments/AugmentMiss_01.ogg` | cloth3.ogg (+5.9 dB) | Kenney RPG Audio | Kenney | CC0 | https://kenney.nl/assets/rpg-audio | 1.00 |
| `AugmentEvade` | `Augments/AugmentEvade_01.ogg` | glass_002.ogg | Kenney Interface Sounds | Kenney | CC0 | https://kenney.nl/assets/interface-sounds | 0.56 |
| `AugmentSwap` | `Augments/AugmentSwap_01.ogg` | maximize_001.ogg | Kenney Interface Sounds | Kenney | CC0 | https://kenney.nl/assets/interface-sounds | 0.28 |
| `LightningFlash` | `Augments/LightningFlash_01.ogg`, `Augments/LightningFlash_02.ogg` | glitch_001.ogg, glitch_002.ogg | Kenney Interface Sounds | Kenney | CC0 | https://kenney.nl/assets/interface-sounds | 0.24 |
| `Thunder` | `Augments/Thunder_01.ogg`, `Augments/Thunder_02.ogg` | impactMining_002.ogg, impactMining_003.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 1.00 |
| `FireballHit` | `Augments/FireballHit_01.ogg`, `Augments/FireballHit_02.ogg` | spell_fire_04.ogg (+14.1 dB), impactSoft_heavy_000.ogg | Kenney Impact Sounds; 80 CC0 RPG SFX | Kenney, rubberduck | CC0 | https://kenney.nl/assets/impact-sounds https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `ArrowNova` | `Augments/ArrowNova_01.ogg` | spell_fire_01.ogg (+16.5 dB) | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `StarCall` | `Augments/StarCall_01.ogg` | confirmation_004.ogg | Kenney Interface Sounds | Kenney | CC0 | https://kenney.nl/assets/interface-sounds | 0.22 |
| `TornadoStart` | `Augments/TornadoStart_01.ogg` | spell_fire_05.ogg (+15.1 dB) | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx | 1.00 |
| `ArrowBlast` | `Augments/ArrowBlast_01.ogg`, `Augments/ArrowBlast_02.ogg` | impactSoft_heavy_001.ogg, impactSoft_heavy_002.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 0.77 |
| `ArrowBounce` | `Augments/ArrowBounce_01.ogg`, `Augments/ArrowBounce_02.ogg`, `Augments/ArrowBounce_03.ogg` | impactWood_light_000.ogg, impactWood_light_001.ogg, impactWood_light_002.ogg | Kenney Impact Sounds | Kenney | CC0 | https://kenney.nl/assets/impact-sounds | 1.00 |
| `SlotSpin` | `Shop/SlotSpin_01.ogg`, `Shop/SlotSpin_02.ogg` | tick_001/002/004 (derleme), tick_001/002/004 (derleme) | Kenney Interface Sounds | Kenney | CC0 | https://kenney.nl/assets/interface-sounds | 0.65 |
| `SlotStop` | `Shop/SlotStop_01.ogg`, `Shop/SlotStop_02.ogg` | chip-lay-1.ogg, chip-lay-3.ogg | Kenney Casino Audio | Kenney | CC0 | https://kenney.nl/assets/casino-audio | 1.00 |
| `SlotTake` | `Shop/SlotTake_01.ogg`, `Shop/SlotTake_02.ogg` | card-place-1.ogg, cards-pack-take-out-1.ogg | Kenney Casino Audio | Kenney | CC0 | https://kenney.nl/assets/casino-audio | 0.66 |
| `SlotReroll` | `Shop/SlotReroll_01.ogg`, `Shop/SlotReroll_02.ogg` | card-slide-2.ogg, card-slide-3.ogg | Kenney Casino Audio | Kenney | CC0 | https://kenney.nl/assets/casino-audio | 1.00 |

### Müzik (2026-12-13): ekip yapımı

**Ekip yapımı, FL Studio, insan eseri.** CC0 müzik kullanılmıyor. Daha önce eklenen Juhani Junkala ve Kenney jingle müzikleri slotlardan çıkarıldı, dosyaları silindi. Kaynak dosyalar `SesPaketleri/Müzik/` klasöründe (`.mp3.mpeg` uzantılı MP3); `.mp3` adıyla kopyalandı. Import: Streaming, Load In Background, Vorbis 0,7.

| Slot | Dosya | Süre | Volume | Not |
| --- | --- | --- | --- | --- |
| `MainMenu` | `Music/gamejammenumusic.mp3` (`Clip`) | 3:16 | 0,55 | Döngüde çalar (menü ve lobi) |
| `Match` | `Music/gamejammusic1.mp3` → `gamejammusic2.mp3` → `gamejammusic4.mp3` (`Clips`) | 0:46 / 0:49 / 1:18 | 0,55 | Sırayla çalar, bitince başa döner. `End Silence` 1,1 sn: sondaki sessizlikler 1,07 / 0,48 / 1,07 sn, music1'in başında 0,64 sn sessizlik var (cross-fade örter) |
| `BossWave` | — | | | Boş: boss dalgasında `Match` listesi sürer; klip eklenince otomatik ona geçer |
| `Defeat` | — | | | Boş: yenilgide müzik söner |

Ses düzeyi farkı: music2, music1'den yaklaşık 6 dB yüksek (ortalama RMS −9,6 / −15,5 dBFS). Gerekirse parçalar ayrı ayrı seviyelenmeli.

### Yakın eşleşmeler (pakette tam karşılığı yok)

- `ShortbowShot`: Paketlerde yay/ok sesi yok: kumaş hışırtısı (whoosh) + kısa gerilme gıcırtısı.
- `GrimoireStarFall`: Kitap kuralı: sayfa çevirme; yıldızın düşüş “vınlaması” değil.
- `GrimoireStarImpact`: Yıldız çarpması için büyü patlaması yok: ağır kaya darbesi.
- `KnightE`: Dönüş/dalga için ayrı “whoosh” yok: metal sesi.
- `ArcherQ`: Hız güçlenmesi için uygun ses yok: deri/kumaş hareketi.
- `ArcherE`: Seri atış için yay sesi yok: gerilme gıcırtısı.
- `PlayerRevive`: Diriltme için özel ses yok: parlak mücevher/kristal sesi.
- `TurretFire`: Tatar yayı/atış sesi yok: metal mandal + kısa tahta tıkırtısı.
- `AugmentMiss`: ISKA için “boşa savurma” sesi yok: hafif kumaş hışırtısı.
- `AugmentEvade`: Kaçınma için özel ses yok: kısa cam parıltısı.
- `AugmentSwap`: Yer değiştirme/ışınlanma için büyü sesi yok: arayüz “yükselme” sesi (sentetik).
- `LightningFlash`: Şimşek çakması yok: çok kısa elektrik “glitch” sesi.
- `Thunder`: Gök gürültüsü yok: ağır kaya darbesi.
- `ArrowNova`: Ok halkası için ses yok: ateş büyüsü vınlaması.
- `StarCall`: Yıldız çağrısı için büyü sesi yok: arayüz zil sesi.
- `TornadoStart`: Rüzgâr/kasırga sesi yok: uzun ateş büyüsü vınlaması.
- `SlotSpin`: Makara sesi yok: Kenney tick_001/002/004 tıkırtılarından derlenmiş, 1,9 sn yavaşlayan dizi.
