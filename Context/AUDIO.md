# Ses ekleme rehberi

Oyunda henüz ses dosyası yok. Bütün sesler ve müzikler tek bir katalogdan çalar. Kod değiştirmeden sesi eklemek yeterli.

## Nereye?

1. Ses dosyalarını `Assets/_Game/Audio/Clips/` altına koyun (alt klasör serbest). WAV veya OGG uygundur; kısa efektler için import'ta **Load Type: Decompress On Load**, müzik için **Streaming** önerilir.
2. `Assets/_Game/Audio/Resources/SoundLibrary.asset` dosyasını seçin. Inspector'da her olay için bir satır vardır (`Sounds`), müzik için dört satır vardır (`Music`).
3. İlgili satırın `Clips` listesine dosyayı sürükleyin. Birden fazla klip verilirse her seferinde rastgele biri çalar.
4. Play Mode'da deneyin. Boş satır sessizdir, hata vermez.

Dosyanın adı veya yeri önemli değildir. Önemli olan, kataloğun doğru satırına atanmasıdır. Kaynak/lisans bilgisini `CONTENT_CATALOG.md` içine yazın.

## Satır ayarları

| Alan | Anlamı |
| --- | --- |
| `Volume` | 0–1 ses seviyesi (oyuncunun Efektler ayarıyla çarpılır) |
| `Pitch` | Rastgele perde aralığı (x–y). Tekrar eden seslerin aynı duyulmasını önler; 1–1 sabit |
| `Spatial` | Açık: olayın yerinden gelir, uzaklaştıkça azalır. Kapalı: her yerde aynı (UI, dalga, level) |
| `Min/Max Distance` | Spatial seste bu mesafeye kadar tam ses, `Max`'tan sonra sessiz (metre) |
| `Min Interval` | Aynı ses bu süreden (sn) sık başlamaz; aynı anda düşen 20 altın tek tek patlamaz |

Müzik satırlarında klip ve ses seviyesi vardır; `Music Fade Seconds` geçiş süresidir. Müzik döngüde çalar: `MainMenu` (menü ve lobi), `Match` (maç), `BossWave` (boss dalgası sürerken), `Defeat` (yenilgi ve sonuç ekranı).

## Olaylar

| Grup | Satırlar |
| --- | --- |
| Silah saldırısı | `DoubleswordAttack`, `KatanaAttack`, `ShortbowShot`, `StarwandBolt`, `GrimoireStarFall` (yıldızın düşeceği yerde), `GrimoireStarImpact`, `StaffBolt` (Asa) |
| Yetenekler | `KnightQ/E`, `MageQ/E`, `ArcherQ/E` (yetenek kullanılıp bekleme süresi başlayınca) |
| Düşman | `Melee/Ranged/Elite/Boss` + `Hit` (ölümcül olmayan vuruş), `Death`, `Warning` (saldırı uyarısı başlarken) |
| Oyuncu | `PlayerHurt`, `PlayerDown`, `PlayerRevive` |
| Ekonomi | `GoldPickup`, `XpPickup` (küre oyuncuya ulaşınca), `LevelUp` (yalnız kendi level'in), `ShopBuy` (dükkân silah/yükseltme/taret satın alma) |
| Kumar | `SlotSpin` (makaralar dönmeye başlarken), `SlotStop` (her makara durunca), `SlotTake` (kart alınınca), `SlotReroll` (slot yenilenince); hepsi 2D, yalnız kendi ekranında |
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
