# Sistemler arası sözleşmeler

Ağ/hareket ve oturum arayüzleri PR #3 ile uygulandı; aşağıdaki DRAFT etiketleri ekip arayüz onayı durumunu gösterir. Public interface, fonksiyon imzası, event, veri yapısı, enum, ortak sınıf, sistem bağımlılığı ve iletişim yöntemini burada koordine edin. Gerçek uygulamayla uyumunu ilgili kodda kontrol edin.

## Asset ve level design kuralı (C-ASSETS) — ACTIVE, kullanıcı kararı 2026-12-09

Model, animasyon, texture, materyal ve world building/level design'ı ekip kendisi yapar. **Agent'lar bunları üretmez ve dışarıdan asset indirmez.**

- Görsel yer tutucu olarak yalnız Unity primitive'leri (Capsule, Cube, Plane…) ve varsayılan materyal kullanılır. Yeni materyal, texture, Animator/Animator Controller veya animasyon klibi oluşturulmaz.
- Agent'lar sahne, materyal veya görsel üretmez; yalnız kod ve gereken en az prefab ayarını yapar. Test sahnesi `Assets/_Game/Scenes/Test/PlayerTest.unity` (Plane, 4 SpawnPoint, NetworkManager, ışık) **gerçek harita değildir**; gerçek haritayı ekip ayrı bir sahnede yapar.
- **Haritayı oynanır yapmak:** Haritaya `PlayerSpawnPoint` component'li boş objeler konur, sahne Build listesine eklenir ve `MainMenu` sahnesindeki NetworkManager objesinin `GameSession.gameSceneName` alanına sahne adı yazılır (`ForestArena`). Haritayı menüsüz doğrudan denemek için ayrıca NetworkManager (NetworkManager, UnityTransport, `NetworkTestHUD`, PlayerPrefab = `Player.prefab`) konabilir; menüden gelindiğinde bu test NetworkManager'ı kendini siler. Spawn noktası pivot'u zemin hizasında, ileri yönü (mavi ok) oyuncunun bakacağı yöndür.
- Oyun mantığı sahne düzenine bağlı olmaz. Sahnedeki şeyler isim veya hiyerarşi yoluyla değil, eklenen component'lerle bulunur (ör. `PlayerSpawnPoint`; düşman spawn noktaları, pickup noktaları vb. aynı yolla).
- **İstisna — runtime materyalleri (hata düzeltmesi, kullanıcı kararı 2026-12-11):** Build'de kodla oluşturulan materyallerin shader'ı (`Shader.Find`, primitive varsayılan materyali) build'e girmediği için pembe görünüyordu. Koddan oluşturulan görseller artık Inspector'dan atanan, `Assets/_Game/Materials/Runtime` altındaki düz renk URP Unlit materyalleri kullanır: `GoldOrbSprite` (transparan Unlit + `Assets/_Game/Art/Loot/gold_coin.png`; `WaveDirector.goldOrbMaterial`, boyut `goldSpriteSize`; eski `LootGold` artık bağlı değil), `BossBarBack`/`BossBarFill` (`MeleeEnemy.prefab`), `Ghost` (transparan; `PlayerDownState` → `Player.prefab`). `XpOrbSprite` (transparan Unlit + ekip texture'ı `Assets/_Game/Art/Loot/souls.png` (2026-12-12'ye kadar `xp_orb.png`); `WaveDirector.xpSpriteMaterial`): XP küreleri her peer'de kendi kamerasına tam dönen quad billboard; boyut `xpSpriteSize`. Eski XP küresi (`LootXp`) kaldırıldı. `EnemyProjectile` (düz renk Unlit; `Enemies/EnemyProjectile.prefab` → `WaveDirector.enemyProjectilePrefab`). Kodda `Shader.Find` / `new Material(...)` kullanılmaz; yeni runtime görseli gerekiyorsa materyal bu klasöre konup sahne/prefab üzerinden atanır. Ekip bu materyalleri dilediği gibi değiştirebilir.
  - Düşman görselleri (2026-12-13, kullanıcı isteği: VFX/indikatör Unity içinde, materyal Materials/Runtime'da asset): `FlyingEyeFront`/`FlyingEyeSide`/`FlyingEyeBack` (transparan Unlit + ekip sprite'ları, `XpOrbSprite`'tan klon), `EnemyIndicator` (URP Particles Unlit, alpha blend, çift taraflı; Uçan Göz hedef çizgisi/yer dairesi ve Süvari Hayalet hücum çizgisi LineRenderer'ları), `SpectralRider`/`SpectralRiderDark`/`SpectralRiderEyes` (transparan Unlit, `Ghost`'tan klon; Süvari Hayalet'in küp figürü). Hepsini ve iki prefab'ın görsel kısmını Editor menüsü **Walogamejam → Build Enemy Art** (`Enemies/Editor/EnemyArtBuilder.cs`) kurar; yeniden çalıştırmak Inspector ayarlarını korur. Süvari Hayalet figürü Unity Cube primitive'lerinden oluşur (yer tutucu; ekip modeliyle değiştirilebilir, `EliteEnemy.visual` alanına bağlanır).
- Prefab'larda görsel model ayrı bir `Visual` child'ında durur, kod ona referans vermez veya yalnız kök referansı verir. Animasyon için kod, Animator'a bağlanabilecek veriyi dışarı açar (ör. `PlayerAnimationState`), Animator kurmaz.

### Ekip 2D UI asset'leri (vampirik tema, 2026-12-12)

Çizen: ekip çizeri, el çizimi (1024² PNG, geniş saydam kenar). Agent'lar yalnız taşıdı ve import ayarını yaptı (Sprite 2D and UI, alpha is transparency, mipmap kapalı, max 1024); görseller değiştirilmez, kod alpha sınırlarından UV kırpar (`ShopSkin` UV sabitleri). Hepsi `Assets/_Game/UI/Resources/ShopArt.asset` üzerinden bağlı (build'e Resources ile girer; `Shader.Find`/`new Material` yok).

| Dosya | Kullanım |
| --- | --- |
| `Art/Loot/souls.png` | Yerden toplanan XP (`XpOrbSprite.mat` → `WaveDirector.xpSpriteMaterial`, boyut `xpSpriteSize` 0,7); `ShopArt.xpIcon` (HUD XP çubuğu, mağaza, Kodeks, Tab). `xp_orb.png` repoda kalır, bağlı değil. |
| `Art/UI/heart.png` | `EffectKind.Health`: azami can, %azami can, can çalma, isabette can; Tab "Max can". |
| `Art/UI/regen.png` | `EffectKind.Regen`: can/sn; Tab "Can yenileme". |
| `Art/UI/gold_pot.png` | `EffectKind.Bank`: dükkân Banka butonu ve paneli, başlıktaki banka bakiyesi, `TeamGold` eklentisi. |
| `Art/UI/mana.png` (2026-12-13) | `ShopArt.manaIcon`, `EffectKind.Mana`: azami mana, mana %, mana yenilenmesi, mana yakma, Kan Büyüsü kartları (dükkân, Şeytanın Gözü makarası, Kodeks), Tab "Mana". Ekip çizeri, el çizimi. |
| `Art/Enemies/FlyingEye/eyeboss_front.png`, `eyebossLef_rig.png`, `eyeboss_back.png` (2026-12-13) | Uçan Göz sprite'ları (ön / yan, göz bebeği solda / arka), `FlyingEye*.mat` → `FlyingEye.prefab` quad'ları. Ekip çizeri, el çizimi; import Sprite, alpha is transparency, mipmap kapalı. Göz merkezi `FlyingEye.frontCenter`/`sideCenter` (UV) ile ayarlanır, görsel kırpılmaz. |
| `Art/UI/shopUI.png` | Dükkân Şeytanın Gözü kartları ve banka paneli (parşömen, 9-slice; rulo solda, `ShopSkin.Parchment`). Dükkân tahtası `wood2.png` (`ShopSkin.Panel`). |
| `Art/UI/button.png` | Dükkân Şeytanın Gözü butonu ve satın alma/geliştirme butonları (`ShopSkin.ActionButton`). |
| `Art/UI/graveyard.png` | Ana menü panel arka planı (`MenuSkin`, 9-slice mezar taşı). |
| `Art/UI/namestone1.png` / `namestone2.png` | Ana menü butonları: normal / üzerine gelince (lobi, Kalıcı gelişim, Ayarlar, Kodeks dahil). |
| `Art/UI/goldname.png` | Birincil ve seçili buton (Oyna, Tek oyunculu, Maç oluştur, Lobiyi oluştur, Hazırım, seçili Kodeks sekmesi). |
| `Fonts/MedievalSharp/MedievalSharp-Regular.ttf` | **MedievalSharp, Google Fonts, OFL** (`OFL.txt` aynı klasörde; wmk69). Oyundaki bütün yazılar. UI Toolkit: `MedievalSharp-SDF.asset` (dinamik atlas), `UI/GameTheme.tss` `:root, *` üzerinden; fallback `SegoeUISymbol-OS-SDF.asset` (Windows'un Segoe UI Symbol'ü çalışma anında, dosya eklenmedi: ★ ✔ →). IMGUI: `ShopArt.font` → `GameFont.Apply()` her `OnGUI` başında `GUI.skin.font`'u ayarlar (import fallback adı Segoe UI Symbol). TextMeshPro kullanılmıyor. Yeni yazı ekleyen font atamaz; yeni `OnGUI` ilk satırda `GameFont.Apply()` çağırır. Cinzel silindi. |
| `Audio/Clips/**` (2026-12-13) | **Ses efektleri: Kenney, rubberduck vb., CC0, ekip yapımı değil.** Ekip `SesPaketleri/` altına indirdi (klasör `.gitignore`'da); agent yalnız seçilenleri kopyaladı, adlandırdı, sessiz kaynaklara kazanç uyguladı ve `SlotSpin`'i Kenney tick seslerinden derledi. Slot bazında dosya/kaynak/yazar/link: `Context/AUDIO.md`. |
| `Audio/Clips/Music/gamejammenumusic.mp3`, `gamejammusic1/2/4.mp3` (2026-12-13) | **Ekip müziği: ekip yapımı, FL Studio, insan eseri.** `MainMenu` (döngü) ve `Match` (1 → 2 → 4 çalma listesi). CC0 müzik kaldırıldı. |

## 2026-12-09 taslak: oyuncu, input ve ağ otoritesi (C-PLAYER-*)

Durum: **DRAFT / IMPLEMENTED**: PR #3 ile kod main'e entegre edildi; arayüz koordinasyonu ve açık kararlar aşağıda korunur. Hazırlayan: ağ/hareket işi (LowPolyCube / Claude, `claude/ag-ve-hareket`). Kullanan: combat/silah/wave işi (sahibi belirlenecek arkadaş). Uygulanınca kod adlarıyla doğrulanır ve durum `ACTIVE` olur. Buradaki isimleri değiştirmek breaking change sayılır; önce bu dosyada öneri olarak yazılır.

| Contract ID | Sahibi → kullanan | Arayüz | Durum |
| --- | --- | --- | --- |
| C-PLAYER-PREFAB | Ağ/hareket → combat | Oyuncu prefab'ı hiyerarşisi ve component yerleri | DRAFT (prefab oluşturuldu, solo host Play Mode'da denendi) |
| C-PLAYER-INPUT | Ağ/hareket → combat, UI | `Player` action map'indeki action isimleri ve tuşları | DRAFT (asset'te uygulandı) |
| C-NET-AUTHORITY | Ağ/hareket → bütün sistemler | Sahiplik ve otorite modeli | DRAFT (hareket kısmı uygulandı) |
| C-FOLDERS | Herkes | `Assets/_Game` klasör ayrımı | DRAFT (klasörler oluşturuldu) |

### C-PLAYER-PREFAB

Yol: `Assets/_Game/Player/Player.prefab`. Test sahnesi: `Assets/_Game/Scenes/Test/PlayerTest.unity`. Menü akışında `GameSession` (MainMenu NetworkManager'ı, PlayerPrefab boş) oyun sahnesi yüklenince ve geç katılan istemci senkronlanınca bu prefab'ı `SpawnAsPlayerObject` ile spawn eder; doğrudan test sahnesinde NetworkManager PlayerPrefab olarak spawn eder.

```
Player                 (root) NetworkObject, NetworkTransform (Owner authority), CharacterController,
                              PlayerMovement, PlayerLook, PlayerAnimationState  ← ağ/hareket
                              [combat NetworkBehaviour'ları buraya: Health, Mana, WeaponHolder …]  ← combat
├─ CameraRoot          pitch dönüşü burada; pitch ağda senkron (diğer oyuncular silah açısını görür)
│  └─ PlayerCamera     Camera + AudioListener; yalnız owner'da açık
│     └─ WeaponSocket  boş Transform; eldeki silah görseli bunun altına konur
└─ Visual              değiştirilebilir model kökü (`Forest figure`: Torso, kollar, bacaklar); owner'da yalnız gölge (PlayerBodyRig)
```

- Combat NetworkBehaviour'ları **root**'a eklenir (NetworkObject ile aynı GameObject). Görsel/efekt için alt obje gerekirse `WeaponSocket` altında açılır.
- `WeaponSocket` altına NetworkObject parent edilmez (NGO, NetworkObject'i yalnız NetworkObject altına parent eder). Eldeki silah her istemcide yerel, ağsız bir görseldir; hangi silahın elde olduğu combat tarafının host'a ait state'inden okunur.
- Ağ/hareket tarafı prefab'ı oluşturup main'e alınca combat tarafı component ekleyebilir. Aynı prefab'ı iki branch'te aynı anda değiştirmeyin; eklemeden önce haber verin.
- Root component sırası: `CharacterController`, `NetworkObject`, `PlayerMovement`, `PlayerLook`, `NetworkTransform`, `PlayerAnimationState`. `PlayerMovement`, `NetworkTransform`'dan önce kalmalı: spawn noktası NetworkTransform ilk state'i göndermeden uygulanır. Combat component'leri bunların **sonuna** eklenir.
- Hareketin combat'a açtığı arayüz (namespace `Walogamejam.Player`, uygulandı):
  - `PlayerMovement.IsDashing` (bool, owner-write NetworkVariable; host dahil herkes okur): dash bağışıklığı.
  - `PlayerMovement.MovementLocked` (bool, yalnız owner'da yazılır): down durumu vb.
  - `PlayerMovement.SpeedMultiplier` (float, varsayılan 1, owner): Archer nişan yavaşlaması.
  - `PlayerMovement.DashCharges`, `MaxDashCharges`, `DashRechargeProgress` (0..1): HUD.
  - `PlayerAnimationState` (her peer'de okunur, animasyon için): `Speed` (yatay m/s), `LocalVelocity` (x yan, z ileri), `VerticalSpeed`, `IsGrounded`, `IsSprinting`, `IsDashing`. Animator kurulmadı; ekip kendi Animator'unu bu değerlere bağlar.
  - `PlayerLook.SensitivityMultiplier` (float, owner): nişan hassasiyeti. `PlayerLook.CameraRoot`, `PlayerLook.PlayerCamera`: nişan/raycast kaynağı (owner'da kamera, diğerlerinde pitch senkronlu CameraRoot).
- Model değişimi: `Visual` altındaki her şey silinip yerine kendi modelinizi koyabilirsiniz. Model collider taşımamalı (çarpışma root'taki CharacterController'da). `PlayerBodyRig` (Player kökü, `DefaultExecutionOrder(1000)`, her karede son söz) `Visual/Forest figure` altında `Torso`, `Right arm` adlarını bekler; Torso mesh'ini boyun yüksekliğinden (figür-yerel y=0,84) gövde+kafa diye böler. Model değişirse bu adlar/yükseklik güncellenmeli.
- Gövde görünürlüğü ve pozu yalnız `PlayerBodyRig`'dedir (başka script `Visual` renderer'larının `shadowCastingMode`'unu veya `Visual` dönüşünü yazmasın): owner birinci şahısta gölge, down iken ve Doublesword spin'inde (`KnightCombat.ThirdPersonActive`) tam görünür. Gövde her zaman dik (yalnız Y); diğer peer'larda kafa ve sağ kol bakış pitch'ini izler, `WeaponSocket` silah elde duracak şekilde taşınır (owner'da kamera altında kalır). Down beden sırt üstü zemine yatırılır. `WeaponSocket` altındaki silah renderer'larının görünürlüğü/gölgesi de `PlayerBodyRig`'dedir: down iken tüm peer'larda gizli (yerel fizikli kopya `PlayerDownState`'te), owner birinci şahısta gölgesiz; owner gölgesini gövdenin sağ elindeki ShadowsOnly kopya (`Weapon shadow`) verir. Silahın tutulduğu nokta: birinci şahısta `PlayerBodyRig.HandPoint(combat)` (`FirstPersonGauntlet`); üçüncü şahıs gövde tutuşu ayrı (`BodyGripOffset`: Asa sapın merkez çizgisinde alt-orta; Stargrimoire okuma pozu, sayfalar yüze dönük), el noktası `armHand` = yumruğun merkezi.
- Player `NetworkTransform` rotasyonu quaternion senkronlu (`UseQuaternionSynchronization`); owner root'u yalnız Y'de döner. Euler/tek eksen senkronunda uzak peer'da root X'te eğik kalıyordu.
- Owner spawn olunca sahnedeki `MainCamera` etiketli genel kamera kapanır, despawn'da açılır.
- Spawn: sahnedeki `PlayerSpawnPoint` component'leri, isim sırasıyla `OwnerClientId % sayı`.

### C-PLAYER-INPUT

Asset: `Assets/InputSystem_Actions.inputactions` (project-wide; kodda `InputSystem.actions`). Map: `Player`. Combat ve UI action'ları **yalnız okur**. Binding/isim değişikliği bu contract'ın sahibinden geçer.

| Action | Tür | Tuş | Okuyan |
| --- | --- | --- | --- |
| Move | Value Vector2 | WASD | hareket |
| Look | Value Vector2 | Fare | hareket |
| Jump | Button | Space | hareket |
| Sprint | Eski binding uyumluluğu için korunur | Left Shift | Koşu hareket girdisiyle otomatik başlar. |
| Dash | Button | Left Ctrl | hareket |
| Attack | Button | Sol tık | combat (turret yerleştirmede onay) |
| AltAttack | Button | Sağ tık | combat |
| CharacterAbility | Button | Q | combat |
| WeaponAbility | Button | E | combat |
| Interact | Button (basılı tutma okunabilir) | F | combat (pickup, revive, tamir) |
| Drop | Button | G | combat |
| Shop | Button | B | UI/shop |
| Stats | Button | Tab | UI/stat |
| MoveTurret | Button | R | turret (TurretPlacer; wave arası taşıma) |
| Ready | Button | H | UI/wave arası hazır |
| VoteYes | Button | Y | UI/kick oylaması evet |
| VoteNo | Button | N | UI/kick oylaması hayır |

- **Uygulandı (PR #3 ile main'e alındı):** asset bu tabloyla aynı; Editor'de `InputSystem.actions` üzerinden doğrulandı. Starter'daki `Crouch` (C), `Previous`/`Next` (1/2) ve Attack'ın Enter tuşu kaldırıldı. `Interact` E'den F'ye taşındı; Hold interaction kaldırıldı, basılı tutma süresini combat kodu ölçer. Starter'ın gamepad/XR binding'leri korundu; yeni action'larda yalnız klavye/fare var.
- **Tuş ayarları (uygulandı, claude/dusman-dalga, yerel):** oyuncu ana menüden `Player` map'inin klavye/fare binding'lerini değiştirebilir (`Look` fareye sabit). Override'lar `InputSystem.actions` üzerine uygulanır, `PlayerPrefs` (`input.bindingOverrides` + düzen imzası `input.bindingOverrides.layout`) ile yalnız o bilgisayarda saklanır, `KeyBindings` sahne yüklenmeden önce yükler. Action/binding düzeni değişince (imza tutmaz) eski kayıt silinir. Binding/override değişikliği yalnız bütün map'ler kapalıyken yapılır: `KeyBindings.WhileDisabled(asset, değişiklik)` kullanın. Aynı tuşu iki Player action'ına bağlamayın (Shift = `Crouch`; `Sprint`'in klavye bağlaması yok, koşu otomatik). Editörde domain reload kapalı olduğundan `.inputactions` yeniden import edilince `InputActionsReloadGuard` script reload ister. Bu yüzden action'ları her zaman `InputSystem.actions` üzerinden okuyun (kopya asset/instance kullanmayın); ekrandaki tuş ipuçları için `KeyBindings.Display("ActionAdı")` kullanın, sabit tuş harfi yazmayın.
- Yerleştirme iptali (Esc) şimdilik mevcut `UI/Cancel` ile okunur; ayrı action gerekirse eklenir.
- Okuma kuralı: yalnız `IsOwner` olan oyuncu input okur. Shop/stat paneli açıkken gameplay girdisini kapatmak için ortak bir kilit gerekecek. Biçimi ilk UI işinde burada netleşir.

### C-NET-AUTHORITY

Listen server (host = server + client). Jam için basit model:

| State | Otorite | Yöntem |
| --- | --- | --- |
| Oyuncu pozisyonu/rotasyonu, kamera pitch'i | Owner (client) | Owner-authority NetworkTransform; pitch owner-write NetworkVariable |
| Dash başlangıcı / bağışıklık | Owner başlatır, host bilir | Hareket owner'da; host'un hasar kontrolü için dash durumu ağda okunur |
| Can, mana, hasar, down/revive | Host | Server-write NetworkVariable; owner isteği `Rpc(SendTo.Server)` ile gelir, host doğrular |
| Silah sahipliği, pickup, drop | Host | Host doğrular, aynı silahın iki kez alınmasını engeller |
| Düşman, wave, spawn | Host | Düşmanlar host'ta simüle edilir, NetworkObject olarak spawn edilir |
| Oturum/lobi/Relay | Host | Multiplayer Services session |

- Client hiçbir zaman başka oyuncunun veya düşmanın canını doğrudan yazmaz.
- Owner-authority hareket hile koruması sağlamaz. Co-op jam oyununda bu kabul edildi (öneri, kullanıcı onayı bekliyor).

### C-SESSION (DRAFT arayüz, PR #3 ile uygulandı)

`Walogamejam.Network.GameSession` (MainMenu sahnesindeki NetworkManager objesinde, DontDestroyOnLoad). Diğer sistemler yalnız okur:

- `GameSession.Instance` (menüsüz test sahnesinde `null`), `CurrentMode` (`None`, `SinglePlayer`, `Host`, `Client`), `SessionCode`, `Changed` event'i.
- `LeaveAsync()`: oturumdan çıkar, menüye döner. NGO'yu kapatmak için `NetworkManager.Shutdown()` değil bu çağrılır (Multiplayer Services oturumu NGO'yu kendisi yönetir).
- `PlayerProfile.Nickname`: yerel nickname (PlayerPrefs). Ağda yayınlanmıyor.
- Sahne geçişi: host `NetworkManager.SceneManager.LoadScene(gameSceneName, Single)`; istemciler NGO senkronuyla aynı sahneye geçer.

### C-FOLDERS

| Klasör | Sahibi |
| --- | --- |
| `Assets/_Game/Network` | Ağ/oturum: NetworkManager kurulumu, Relay/session, lobi/menü akışı |
| `Assets/_Game/Player` | Oyuncu prefab'ı, hareket, kamera, input okuma |
| `Assets/_Game/Combat` | Can, mana, hasar/modifier, down/revive |
| `Assets/_Game/Weapons` | Silahlar, yetenekler, pickup/pool |
| `Assets/_Game/Enemies` | Düşman AI ve prefab'ları; wave/spawn akışının yeri combat sahibinin kararı (ayrı klasör gerekirse eklenir) |
| `Assets/_Game/UI` | HUD, menüler, shop/stat panelleri (ilgili sistemin sahibiyle koordineli) |
| `Assets/_Game/Scenes` | Sahneler. Test sahneleri kişiye göre ayrılır (ör. `Test_Network`, `Test_Combat`), ortak arena sahnesi koordineli düzenlenir |

Klasörler oluşturuldu (boş, `.gitkeep` ile). Her klasör kendi assembly'si olmadan başlar. Derleme süresi sorun olursa asmdef eklenir.

## Değişiklik önerisi şablonu

- Contract ID: TBD
- Mevcut davranış: TBD
- Önerilen değişiklik ve gerekçe: TBD
- Etkilenen sistemler ve sahipler: TBD
- Breaking change / geçiş planı: TBD
- Kullanıcı onayı ve ekip koordinasyonu: PENDING
- İlgili görev ve doğrulama: TBD

Breaking change'i onay ve koordinasyon öncesinde uygulamayın. Uygulama sonrasında bu dosyayı ve ilgili `Systems/` dosyalarını güncelleyin.

## 2026-12-09 uygulama öncesi koordinasyon gündemi

Tasarım onaylandı, fakat aşağıdaki arayüzler henüz öneri/gündemdir; bu değişiklik hiçbir API/imza/şema tanımlamaz veya breaking change yapmaz. Sistem sahipleri uygulama görevlerinde atanacak. İlgili görev: TASK-20261209-design-context-f6b2.

| Alan | Koordine edilecek davranış |
| --- | --- |
| Oyuncu kimliği / session | Nickname'den bağımsız reconnect kimliği; en eski bağlı üye ile host seçimi; yükleme hazır bildirimi |
| Combat / yetenek / stat | Hasar ve mana modifier'ları, yan etkiler, cooldown başlangıcı, silaha bağımlı Q |
| Wave / ekonomi | Bağlı oyunculara eşit bölüşüm ve kişisel multiplier; wave sonu otomatik toplama/level; zorluğun wave başında sabitlenmesi |
| Dükkân / banka | Silah satın alma/yükseltme, Şeytanın Gözü sonuçları ve reroll'un (host otoriteli, kişiye ayrı) tutarlılığı; transfer; 30 sn kopma transferi, başka maça giriş bildirimi |
| Pickup / inventory | Tek silah, class uygunluğu, instance kimliği, pool dönüşü, yerde akan cooldown |
| Revive / turret | Kalıcı ortak ilerleme, eşzamanlı etkileşim hızı, sahiplik ile kullanım yetkisinin ayrılması |
| Sonuç / kayıt | Gerçek hasar, turret atfı, ayakta wave süresi, friendly fire ayrımı; sessiz ve tekrarsız offline XP |
| Host migration | Duraklama, snapshot, yeni host'ta state'in korunması; başarısız geçiş davranışı |

Özellikle yerel kayıt ile offline ödül hedefi arasındaki teknik eksik çözümsüzdür; veri teslimi yapılmış gibi raporlanmamalıdır.

### Başlangıç Knight prototipi

Player prefab kökünde KnightCombat ve KnightHud bulunur. Düşman can bileşeni IKnightDamageTarget.ReceiveKnightHit(float damage, ulong attacker) uygular. Düşman yüzünden oyuncuya gelen hasar host üzerinde KnightCombat.TakeDamage(float amount) çağrısıyla işlenir. Broadsword E hareket kilidini KnightCombat.SlamLocked sağlar. Model geldiğinde eldeki görsel WeaponSocket altına bağlanır. Hasar, menzil, mana ayarları ve Q cooldown başlangıcı geçici Inspector değerleridir.

### Maç öncesi lobi

GameSession host girişinden sonra ana menü sahnesinde lobiyi açar. Oyuncular hazır olunca host üç saniye sonra yapılandırılmış oyun sahnesini yükler. Ana menü “Tek oyunculu” `GameSession.StartSinglePlayerMatch(pick)` çağırır: yerel host açılır, seçim (`menu.soloPick` PlayerPrefs) uygulanır, hazır sayılır ve maç geri sayımsız yüklenir; maç sonunda solo lobiye (Hazırım ile yeni maç) dönülür. Ana menü sayfaları `MainMenuUI` (UXML `home`, `play`, `multi`, `create`, `find`, `lobby`, `keys`, `progress`, `codex`; geri/ESC haritası `Parent`). Açık maç listesi `GameSession.FindRoomsAsync` (lobi istek kuyruğu ve rate-limit beklemesiyle). GameSession.WaveInterval ve FriendlyFire maç sistemleri için okunabilir. Çevrimiçi oyuncu adı ve hazır durumu Multiplayer Services oyuncu özelliklerindedir. Lobide başlangıç Knight veya Mage seçilir. Host, hazır oyuncunun seçimini maç başlangıcında uygular.

### Düşman ve dalga (claude/dusman-dalga, uygulandı, DRAFT)

- `KnightCombat.IsDown` (bool, herkes okur): can 0; düşmanlar yerdeki oyuncuyu hedeflemez. `KnightCombat.Revive(float fraction)` yalnız host. `KnightCombat` artık `IKnightDamageTarget` uygular (dost ateşi; `GameSession.FriendlyFire` kapalıysa veya saldıran kendisiyse hasar yok). Eklemedir, mevcut imzalar değişmedi.
- `PlayerDownState` (Player kökü, combat component'lerinin sonunda): hayalet ve revive. `ServerRevive()` (host), `ReviveProgress` (0..1). Down iken owner'da `PlayerMovement.MovementLocked=true` ve `PlayerLook.enabled=false` yazar; kamera geçici "Ghost camera"ya geçer.
- Down iken `PlayerDownState`, `BroadswordMotion` altındaki renderer'ları gizler ve her peer'de yerel, NetworkObject'siz fizikli görsel kopya düşürür. Gerçek silah drop/pickup (G/F) bundan bağımsızdır.
- `WavePhase.Defeat`: herkes yerde, maç bitti (sonuç ekranı henüz yok).
- `Walogamejam.Enemies.WaveDirector.Instance` (host + istemcide okunur): `Wave` (int, 0 = başlamadı), `Phase` (`WavePhase`: `WaitingForPlayers`, `Active`, `Preparation`), `EnemiesRemaining`, `PrepRemaining` (sn). State server-write NetworkVariable; yalnız host yazar.
- Düşman spawn noktaları sahnede `EnemySpawnPoint` component'li boş objelerdir; yoksa `ArenaBoundary` çemberi kullanılır.
- Düşman prefab'ı `Assets/_Game/Enemies/MeleeEnemy.prefab` (eski PracticeCube; GUID korunarak yeniden adlandırıldı). Görsel ekip modeliyle değiştirilebilir.

### C-MATCH-RESULT (taslak, uygulandı, claude/dusman-dalga)

Maç sonu verisinin tek kaynağı `Walogamejam.Combat.MatchResults` (statik, sahne değişiminde korunur). Kalıcı XP/prestij bunu okur; yazmaz.

- `MatchResults.Last` (`MatchResult` veya null): `WaveReached` (int), `Players` (`PlayerMatchResult[]`: `ClientId`, `Name`, `Damage` = düşmanlardan giden gerçek can, `FriendlyDamage` = ayrı istatistik, MVP/XP dışı, `StandingSeconds` = yalnız aktif dalgada ayakta, `Mvp`).
- `MatchResults.Published` event'i: maç bittiğinde her peer'de (host dahil) bir kez tetiklenir. Kalıcı XP burada hesaplanmalı (offline XP kuralı: sessiz, tekrarsız).
- Host yazıcıları: `BeginMatch()` (WaveDirector spawn), `AddDamage`, `AddFriendlyDamage`, `AddStanding`, `Build`. Yeni hasar kaynakları (turret vb.) `AddDamage(satın alanın clientId, gerçek hasar)` çağırır.
- MVP formülü geçicidir (en iyiye göre hasar payı + süre payı); GAME_DESIGN ağırlığı kararlaştırınca yalnız `Build` değişir.
- Lobiye dönüş: `GameSession.ReturnToLobbyAsync()` (host/solo). Lobi `ready` oyuncu özelliği artık tur numarasını tutar; `round` oturum özelliği her dönüşte artar, eski hazırlar geçersiz olur. `Ready(p)` imzası değişmedi.
- `Walogamejam.Network.PlayerName.Value` (Player prefab'ında): ağda yayınlanan nickname.

### C-ECONOMY (taslak, uygulandı, claude/dusman-dalga)

Maç içi altın ve XP'nin tek kaynağı `Walogamejam.Economy.PlayerWallet` (Player prefab kökünde, NetworkBehaviour). Stat/level paneli, shop ve banka buradan okur; kendi kopyalarını tutmaz.

- Okuma (her peer): `PlayerWallet.Local`, `PlayerWallet.For(clientId)`, `Gold` (int), `Xp` (int, maç içi toplam; level hesabı stat sistemine aittir). `PlayerWallet.Changed` event'i (değişen cüzdan) her peer'de tetiklenir.
- Yazma yalnız host: `ServerShare(totalGold, totalXp)` toplamı bağlı oyunculara (PlayerObject'i olan, yerdekiler dahil) eşit böler ve kişinin `GoldMultiplier` / `XpMultiplier` değerini kendi payına uygular. `ServerAdd(goldShare, xpShare)` tek oyuncuya pay ekler, `ServerSpendGold(amount)` yetersizse false döner. Kesirli kalan host'ta kişi başına birikir (yuvarlama kuralı TBD). `ServerResetAll()` dalga 1 başında çağrılır.
- Multiplier'lar şimdilik yalnız host'ta tutulan property'lerdir (varsayılan 1); eklenti sistemi host'ta yazar.
- Ganimet: `WaveDirector.DropLoot(position, gold, xp, boss, killerClientId)` (host) düşman ölümünde çağrılır. Küreler yalnız yerel görseldir (`LootOrb`); pickup kararı host'ta, mıknatıs yarıçapı içindeki en yakın oyuncu (yerdeki beden dahil). Dalga sonunda kalanlar `ServerShare` ile eşit toplanır; küreler görsel olarak öldürenin oyuncusuna (ayrıldıysa en yakın oyuncuya) uçar. Yenilgide silinir. Düşman başına değerler `MeleeEnemy` Inspector'ındadır (geçici: normal 5 altın/10 XP, boss 100/200).
- Boss dalgası (2026-12-13): her `bossEvery` (5) dalgada yalnız boss doğar (normal/menzilli/elite ve Kurt Çağrısı elite'i yok; eski `bossWaveNormalScale` kaldırıldı). Host boss'un despawn olduğunu görünce `BossDefeated`: kalan düşmanlar `Despawn` ile ganimetsiz silinir, düşman mermileri temizlenir, `BossDefeatedRpc` her peer'de `WaveDirector.BossDefeatedUntil` (3 sn, `WaveHud` “BOSS YENİLDİ”) ayarlar, `EndWave` yerdeki bütün küreleri hemen toplar (`ServerCollectAllLoot`, eşit paylaşım) ve hazırlığı başlatır.
- Zorluk: `WaveDirector.IsBossWave` (her peer). Boss her `bossEvery` (5) dalgada `MeleeEnemy.Configure(isBoss, health, damage, bossHealth, speedMultiplier = 1, speedCap = ∞)` ile aynı prefab'tan doğar; hız çarpanı `(1 + speedGrowthPerWave)^(dalga − 1)` (0,04, boss dahil), hareket hızı en çok `WaveDirector.WaveSpeedCap` = `speedCapOfPlayerRun` (0,95) × oyuncu `PlayerMovement.DefaultRunSpeed` (9). Normal düşman sayısı `baseEnemies × (1 + countGrowthPerWave)^(dalga − 1)` (6 / 0,15) × oyuncu çarpanı (2026-12-13; eski `extraEnemiesPerWave`, `maxSpeedMultiplier` kaldırıldı). Düşmanlar host'ta `WaveDirector.LiveEnemies` ile basit ayrışma (separation) uygular, ağır gövde (boss) hafifleri iter; `MeleeEnemy.IsBoss`, `HealthFraction` her peer'de okunur. Dalga can/hasar çarpanı ve oyuncu sayısı katsayıları dalga başında sabitlenir.

### C-PROGRESSION (taslak, uygulandı, claude/dusman-dalga)

Maç içi level/stat ve kalıcı gelişim (prestij). Kod `Assets/_Game/Economy`.

- `PlayerProgression` (Player prefab kökü, `PlayerWallet`'tan sonra, NetworkBehaviour): `Local`, `Level` (her peer `PlayerWallet.Xp`'den hesaplar), `LevelFor(xp, out into, out needed)`, `SkillPoints`, `Rank(PlayerStat)`, `Cost(PlayerStat)`, `CostForRank(rank)`, `SpendingOpen` (yalnız `WavePhase.Preparation`), `RequestUpgrade(PlayerStat)` (owner → host RPC; host faz ve puanı yeniden kontrol eder). `PlayerStat`: `MaxHealth, HealthRegen, Armor, Mana, Strength, AbilityPower`.
- Host: `ServerAwardAll()` `WaveDirector.EndWave`'de (level başına 1 puan), `ServerResetAll()` dalga 1 başında `PlayerWallet.ServerResetAll()`'dan **sonra** (kalıcı altın/XP çarpanlarını `GoldMultiplier`/`XpMultiplier`'a yeniden yazar). Eklenti çarpanları eklenince bu tek yazar modeli birleştirilmeli.
- `KnightCombat` eklemeleri (Codex'in dosyası, eklemedir, mevcut imzalar değişmedi): `MaxHealth`, `MaxMana` (server-write NetworkVariable), `Health`, `BaseMaxHealth`, `BaseMaxMana`, `SwingDamage`, `SlamDamage`, host'ta `ServerSetStats(maxHealth, maxMana, regenPerSecond, armorReduction 0..0,9, strengthMul, abilityMul)`. `HealthFraction`/`ManaFraction`/`Revive` artık etkin maksimumu kullanır. Armor `TakeDamage` içinde kalkandan önce uygulanır.
- `PersistentProgress` (statik, yerel PlayerPrefs `walogamejam.prestige.v1`): `Xp`, `TotalEarned`, `LastAward`, `Rank/Bonus/NextCost/TryBuy(PrestigeUpgrade)`, `MaxRank = 5`, `Changed`. `MatchResults.Published`'a abonedir, aynı sonucu bir kez kaydeder. `PrestigeUpgrade`: `GoldGain, XpGain, StartHealth`. Owner, spawn'da kademelerini host'a bildirir (`ReportPrestigeRpc`, host kademeyi sınırlar; co-op'ta istemciye güvenilir).

### Hazır atlama ve oylamayla kick (taslak, uygulandı, claude/dusman-dalga)

- `WaveDirector` (Votes partial, host otoriteli): `ReadyCount`, `ReadyTotal`, `IsReady(id)`, `RequestToggleReady()` (yalnız `Preparation`); hepsi hazırsa sonraki dalga hemen başlar, `StartWave` listeyi sıfırlar.
- Kick: `KickActive`, `KickTarget`, `KickRemaining`, `KickYes/KickNo`, `HasVoted(id)`, `RequestStartKick(id)`, `RequestVote(bool)`. Host (`ServerClientId`) ve kendini hedefleme reddedilir. Çoğunluk = (bağlı − 1)/2 + 1. Kabulde `NetworkManager.DisconnectClient(id, GameSession.VoteKickReason)`; istemci menüde bu metni görür ve oturumdan kendisi çıkar (ban yok).
- `PlayerName.PingMs`: host'un ölçtüğü RTT (server-write, 1 sn); host'ta 0.
- `UIPointer.PanelOpen`: IMGUI paneli imleci serbest istediğinde true; `IsOverUI` true döner, tıklama imleci yeniden kilitlemez.
- Tuşlar `Player` map'inden okunur: `Ready` (H), `VoteYes` (Y), `VoteNo` (N) (ekrandaki metin güncel binding'i gösterir), Tab için mevcut `Stats` (C-PLAYER-INPUT).

### Sınıf seçimi ve Archer (taslak, uygulandı, claude/archer)

- `Walogamejam.Network.CharacterClass` (`Knight, Mage, Archer`). Lobi `character` oyuncu özelliği küçük harfli adı tutar. `GameSession.LocalCharacter`, `CharacterOf(player)`, `SpawnClass(clientId)`, `SelectCharacterAsync(CharacterClass)`. Eski `LocalMage`, `MageSelected`, `SpawnAsMage`, `SelectMageAsync` sarmalayıcı olarak korunur (eklemedir).
- `KnightCombat` (Codex'in dosyası; eklemedir): özel `mage` bool NetworkVariable'ı `character` (`CharacterClass`) oldu. `Character`, `IsArcher`, `ArcherHasted`, `ArcherSlowed`, `QuickShotActive`, owner'da `Aiming`. `ShieldActive` yalnız Knight. Archer kodu `KnightCombat.Archer.cs`.
- Ok: host'ta simüle edilen mermi (NetworkObject yok), raycast adımlarıyla isabet, `DealHit` üzerinden hasar/eklentiler. Her peer `arrowPrefab` görselini yerel hareket ettirir. Ok prefab'ı collider taşımamalı (host raycast'ini keser).
- `PlayerMovement` eklemeleri (owner): `RefillDashCharges()`, `DashRechargeOverride` (0 = Inspector değeri). Archer `SpeedMultiplier` ve `PlayerLook.SensitivityMultiplier` değerlerini her karede yazar; başka sistem bunları yazacaksa çarpan birleştirmesi burada konuşulmalı.

### Düşman türleri ve menzilli düşman (taslak, uygulandı, claude/archer)

- `Walogamejam.Enemies.EnemyBase` (abstract NetworkBehaviour, `IKnightDamageTarget`): `IsBoss`, `HealthFraction`, `HalfHeight`, `Configure(isBoss, healthMul, damageMul, bossHealthMul, speedMul = 1, speedCap = ∞)`, `MoveSpeed` (host, tavan sonrası), `ReceiveKnightHit` (MatchResults + `DropEnemyLoot`). Yeni tür bundan türer ve yalnız `Think(here, push)` yazar. 2026-12-13 eklemeleri (eski çağrılar aynı): `ownSpeedCap` (Inspector, 0 = dalga tavanı; bilerek hızlı türler için), `passThroughPlayers` (Inspector; gövde collider'ı oyuncu CharacterController'larını her peer'de yok sayar, hücum oyuncuyu sürüklemez; silah/turret sorguları etkilenmez), protected `Flying` (yükseklik türün kendisinde, `ServerShove` yatay), `WarningTint(progress)`, `PlaySound(SoundKind)`; `SoundKind` Hit/Death/Warning/Move/Attack. Hareket sesi her peer'de konum değişiminden, saldırı sesi `strikeAt` > 0 → 0 geçişinde çalar. Ayrışma dikey aralığı büyük (uçan/yerde) çiftleri atlar. `MeleeEnemy` ve `RangedEnemy` bunun alt sınıfıdır; `MeleeEnemy` public API'si aynı kaldı.
- **Değişti:** `WaveDirector.LiveEnemies` artık `IReadOnlyList<EnemyBase>` (önceden `MeleeEnemy`; tek kullanıcı ayrışma kodu). `KnightCombat` boss bonusu ve can emme için `EnemyBase` kontrol eder.
- `WaveDirector.ServerFireProjectile(origin, direction, speed, range, damage)` (host): NetworkObject'siz düşman mermisi; host raycast/segment ile oyuncuya (`KnightCombat.TakeDamage`) uygular, dash ve yerdeki oyuncuyu atlar; her peer `enemyProjectilePrefab` görselini yerel taşır. Mermi prefab'ı collider taşımamalı.
- Menzilli karışım: `rangedFromWave`, `rangedShare` (dalga başında normal sayının payı, gruplara rastgele dağılır). Yeni düşman prefab'ları `Assets/DefaultNetworkPrefabs.asset` listesine eklenmeli.

### Silah taşıma ve pickup (taslak, uygulandı, claude/elite-silah)

- `Walogamejam.Combat.WeaponKind` (`None, Broadsword, Shortbow, Wand, Grimoire, Staff, Katana`; ağda senkron, yenisi sona eklenir; `Broadsword` Knight başlangıç silahı Doublesword (model Doublesword.fbx; Player.prefab `KnightCombat.doubleswordVisual` = `Doublesword Grip`, HUD/lobi adı "Doublesword"), `Katana` Knight dükkân silahı, Grimoire/Staff = Mage). `Weapons.ClassOf(kind)`, `StarterOf(class)`, `Name(kind)`, `ClassName(class)`.
- Dükkân silahları (`KnightCombat.WeaponShop.cs`, 2026-12-12, eski `BuyOrUpgradeKatanaRpc/KatanaLevel/ServerResetKatana` kaldırıldı): `WeaponShop.At(class, slot)` (sınıf başına 3 kart, `None` = Yakında; liste kodda, silah başına bir satır), `WeaponShop.SlotOf(kind)`, `Slots` 3, `MaxLevel` 5. `KnightCombat`: host-yazar `ownedWeapons` (bit maskesi) ve `weaponLevels` (silah başına 3 bit) NetworkVariable'ları; okuma `Owns(kind)`, `WeaponLevel(kind)` (0 = sahip değil), `WeaponPrice(kind)`, `UpgradePrice(kind)` (−1 = azami), `UpgradeEffect(kind)`. Owner RPC: `ShopWeaponRpc(kind)` (sahip değilse `ServerSpendWithBank` ile satın alır, sonra kuşandırır), `UpgradeWeaponRpc(kind)`; ikisi de yalnız `SpendingOpen` ve ayakta/meşgul değilken. Başlangıç silahı ve lobi seçimi baştan sahip olunur (`ServerResetWeapons`; maç sıfırlamada `ServerResetWeaponShop()` `PlayerWallet.ServerReset()`'ten). Yükseltme çarpanları eldeki silahın normal saldırısına (`WeaponAttackFactor`) ve E hasarına (`WeaponAbilityFactor`) uygulanır. Fiyat/değerler Inspector (`KnightCombat` “Shop weapons”).
- `KnightCombat` (eklemedir, `KnightCombat.Weapon.cs`): host-yazar `weapon` NetworkVariable'ı; `Weapon`, `HasWeapon` (silah var ve class'a uygun), owner'da `LookedAtPickup`. Spawn'da class'ın başlangıç silahı verilir. Silahsız: sol tık, E ve Archer nişanı yok; Q (karakter aktifi) çalışır. `HeldWeapon` silah yokken `null` döner (`PlayerDownState` yerel düşme kopyası bununla çakışmaz; down iken G/F reddedilir).
- E cooldown'ı silahındır: `slamReady` (mutlak sunucu zamanı) bırakınca pickup'a, alınca oyuncuya taşınır; yerdeyken akar. Shortbow E etkisi silah bırakılınca biter.
- `WeaponPickup` (NetworkBehaviour, `Assets/_Game/Weapons/WeaponPickup.prefab`, DefaultNetworkPrefabs'ta): `Kind`, `AbilityReady`, `Available`; host `WeaponPickup.ServerSpawn(prefab, kind, abilityReady, pos, rot, vel, angVel)` ve `ServerTake()` (ilk gelen alır, ikinci istek false). Rigidbody + NetworkTransform + NetworkRigidbody, host simülasyonu; collider'lar `Ignore Raycast` katmanında (saldırı/zemin raycast'lerini kesmez). `Spawn(destroyWithScene: true)`: maç sahnesi boyunca kalır. Elite düşüşü (parça 2) aynı `ServerSpawn`'u kullanacak.
- Input: `Drop` (G) bırakır (bırakılan silah sahip olunanlardan çıkar); `Interact` (F) basışı bakılan uygun silahı alır: sahip olunanlara eklenir ve kuşanılır, eldeki silah yere düşmez. F basılı tutma revive aynen sürer.

### Elite düşman ve diğer eklemeler (taslak, uygulandı, claude/elite-silah)

- `EnemyBase.OnKilled(ulong attacker)` (protected virtual, host, ölümde bir kez; loot ve despawn'dan önce). Eklemedir.
- `EliteEnemy : EnemyBase` (`Assets/_Game/Enemies/EliteEnemy.prefab`, DefaultNetworkPrefabs'ta) = **Süvari Hayalet** (2026-12-13, eski atılma elite'inin yerine; sınıf ve prefab adı korundu): yaylarla süren hareket, `Warning`/`Charging`/`Turning`, `LineEnd`, `ChargeDistance` (her peer okur; faz ve çizgi sonu NetworkVariable). Hücum oyuncuya `KnightCombat.TakeEnemyDamage` + `PlayerMovement.KnockbackRpc`, turret'e `TakeEnemyDamage`. Ölünce `WeaponPickup.ServerSpawn` ile rastgele class başlangıç silahı (E hazır). Prefab'ta `weaponPickupPrefab`, `visual`, `chargeLine` atalı olmalı.
- `FlyingEye : EnemyBase` (`Assets/_Game/Enemies/FlyingEye.prefab`, DefaultNetworkPrefabs'ta, `WaveDirector.flyingEyePrefab`): host simülasyonu; hedef (`NetworkObjectId`), faz ve dalış noktası NetworkVariable; `LockedOn`, `Rushing`, `RushPoint` her peer okur. Sprite seçimi, aynalama, uzama ve indikatör her peer'de yerel (`LootOrb.Viewer()` kamerası). Dalış oyuncuya `TakeEnemyDamage`, turret'e `TakeEnemyDamage`.
- `PlayerMovement.KnockbackRpc(Vector3 velocity)` (2026-12-13, host → owner; eklemedir): yatay itme `knockDecay` (18 m/sn²) ile söner, y > 0 oyuncuyu kaldırır; yerdeki oyuncuya uygulanmaz. `PlayerMovement.DefaultRunSpeed` (stat/eklenti öncesi koşu hızı). `WaveDirector.ClampToArena(point, radius)` (host, uçan düşmanlar), `WaveDirector.WaveSpeedCap`.
- `Walogamejam.Audio.SoundId` sona eklendi (2026-12-13; eski değerler aynı): `MeleeMove`, `MeleeAttack`, `RangedMove`, `RangedAttack`, `EliteMove`, `EliteAttack`, `BossMove`, `BossAttack`, `FlyingEyeMove`, `FlyingEyeWarning`, `FlyingEyeAttack`, `FlyingEyeHit`, `FlyingEyeDeath` (2026-12-13'ten beri SoundLibrary'de klipleri var).
- `WaveDirector`: `elitePrefab`, `eliteFromWave`, `elitesPerWave`, `elitesPerExtraPlayer`; `remaining` elite'leri de sayar. İç `SpawnOne` artık `SpawnEnemy(prefab, isBoss)` kullanır.
- `PlayerMovement` (ağ/hareket sahibinin dosyası; davranış değişikliği): `KnightCombat.IsDown` iken owner, yere indikten sonra `Move` çağırmaz; yerdeki ceset itilemez. Dash yerde iptal edilir.
- `PlayerDownState`: gövde pozu/görünürlüğü artık `PlayerBodyRig`'de. Hayalet, gövde figürünün mesh kopyasıdır (`Ghost.mat`, Materials/Runtime, %28 opak mavi); owner'da gizli, diğerlerinde görünür.
- `GameSession` lobi: Lobby servisine giden her istek (`RefreshAsync`, oyuncu verisi, oturum özellikleri, kick, Query) `GameSession.LobbyRequests.cs` kuyruğundan geçer: aynı anda tek istek, aralarında ≥1,5 sn, rate limit/429'da üstel bekleme (2/4/8/16 sn). Yedek yenileme ancak 3 sn hiç lobi isteği yoksa yapılır. Yeni lobi isteği eklenecekse `LobbyRequestAsync` kullanın; oyuncu mesajı için `SessionErrorMessages.ForLobby(ex, "...")`.
- Banka (claude/elite-silah, taslak, uygulandı): `WaveDirector.Bank` (int NetworkVariable, host yazar), `ServerBankDeposit/ServerBankWithdraw`. `PlayerWallet.BankGold`, `BankOpen` (= `PlayerProgression.SpendingOpen`), `Spendable`, owner `DepositRpc(int)` / `WithdrawRpc(int)` (`BankAll` = tümü), host `ServerSpendWithBank(int)`. Dükkân silah, yükseltme ve taret alımı `ServerSpendWithBank` kullanır.
- Turret (main, taslak, uygulandı): `Walogamejam.Combat.IEnemyTarget` (`transform`, `IsTargetable`, `AimHeight`, `Dodging`, `TakeEnemyDamage`) — KnightCombat ve Turret uygular. `EnemyBase.NearestTarget(out distance)` ayakta oyuncu + çalışan turret arasından en yakını döner; Melee/Ranged/Elite bunu kullanır, düşman mermisi ve elite hücumu turret'e de çarpar. `Turret.All` (her peer), `WaveDirector.Turrets`, dalga 1'de host temizler. `Turret` host: `TakeEnemyDamage`, `ServerMoveTo`, hasarını `EnemyBase.ReceiveKnightHit(damage, Buyer)` ile verir (MatchResults satın alana). `TurretPlacer` (Player prefab): `Local`, `LocalBusy` (KnightCombat saldırı girdisini keser, shop'u kapatır), owner `BuyRpc()`; yerleştirme/iptal/taşıma RPC'leri host doğrular. `PlayerWallet.ServerRefund(personal, fromBank)`. `PlayerDownState.InteractHeld` (F basılı; revive ve tamir).
- Lobi seçimi (main, taslak, uygulandı): `GameSession.Picks` (`CharacterPick` = Key, Class, Weapon, Label); "character" oyuncu özelliği artık Key tutar (`knight`, `mage`, `archer`, `mage-grimoire`, `mage-staff`; eski değerler aynı). `LocalPick`, `PickOf(player)`, `SelectPickAsync(int)`, `SpawnWeapon(clientId)`; `CharacterOf/SpawnClass` class döndürmeye devam eder. KnightCombat başlangıç silahını `SpawnWeapon`'dan alır. Stargrimoire: `KnightCombat.Grimoire.cs` (host `CastStar`/`ExplodeStar`, `StarFallRpc` → her peer'de yerel `FallingStar`), Mage tutamakları `grimoireGrip`, `staffGrip`, `staffTip`; `HeldWeapon` aktif Mage tutamağını döner.
- Ses (2026-12-12, eklemedir): `Walogamejam.Audio.AudioManager` (başlangıçta kendini oluşturur, DontDestroyOnLoad) yalnız yerelde çalar: `Play(SoundId, Vector3)`, `Play2D(SoundId)`. Katalog `Assets/_Game/Audio/Resources/SoundLibrary.asset` (`SoundId` / `MusicId` başına bir satır, boş satır sessiz). Ağ olayı sesleri her peer'de çalışan yerden çağrılır: `KnightCombat` `PlayAttackRpc`/`LaunchArrowRpc`/`ShowBoltRpc`/`StarFallRpc`, `FallingStar.Impact`, `EnemyBase` (`FlashRpc` vuruş, uyarı başlangıcı; ölüm host'ta `WaveDirector.BroadcastSound` → `SoundRpc`), `Turret` (`FireRpc`, kırılma), `LootOrb` (oyuncuya ulaşma), `PlayerAudio` (Player.prefab; can/down/Q/E/level durum değişimlerinden). Müzik durumu `WaveDirector` ve sahneden okunur. `SoundLibrary.Music` (2026-12-13, eklemedir; `clip` korunur): `clips` çalma listesi (sırayla, başa döner, cross-fade), `endSilence` (sondaki sessizlik kadar erken geçiş), `GetClips()`, `HasAnyClip()`. Tek parça döngüde çalar. Boş `BossWave` slotunda `Match` sürer. Bütün ses slotlarının ve MainMenu/Match müziğinin dolu olduğunu `Tests/Editor/AudioTests.cs` denetler. Rehber: AUDIO.md.
- Ayarlar (2026-12-12): `Walogamejam.UI.GameSettings` (PlayerPrefs `settings.*`, açılışta uygulanır): `MasterVolume` (`AudioListener.volume`), `MusicVolume`, `SfxVolume`, `MouseSensitivity` (PlayerLook ve hayalet hassasiyetiyle çarpılır), `Fov` (sahip kamerası her karede `KnightCombat.UpdateFov`; Archer nişanı bunun üzerinden zoom yapar; hayalet kamerası), `Fullscreen`/çözünürlük (yalnız build'de uygulanır), `Quality` (Unity quality seviyesi), `VSync`. UI: `SettingsPage` ana menü "Ayarlar" sayfasında (tuş ayarları aynı sayfanın altında) ve oturum panelindeki "Ayarlar" düğmesiyle açılan oyun içi panelde. Panel açıkken `UIPointer.SettingsOpen` (→ `PanelOpen`) oyun girdisini durdurur. Kamera FOV'unu başka script yazmasın; `GameSettings.Fov`'u kullansın.

### Eklenti veri modeli (taslak, uygulandı, main 2026-12-12, Yan Etki Parça A)

- `AugmentCatalog.Cards[id]` → `Augment { Name, Classes (AugClass bayrakları), Single, Effects: AugEffect[] }`; `AugEffect { Stat, Value, Negative }`. Nadirlik yok (2026-12-12: `Tier`, `TierOf`, `Tiers`, `Prices` kaldırıldı); bütün kartlar tek Şeytanın Gözü havuzunda. Kart ID'leri ağda senkron: yeni kart yalnız sona eklenir (eski eşyalar ID 73–75). `AugStat` yalnız sona eklenir; `ItemPrice` artık dükkân silahı ve yükseltme fiyatlarını ölçekler.
- `PlayerWallet.Bonus(AugStat)` artık kopya listesinden hesaplanır: host **ve owner** okuyabilir (owner hareket/dash/zıplama bunu kullanır); diğer peer'ler 0 görür. Herkesin görmesi gereken değer host tarafından ayrı senkronlanır (`KnightCombat.meleeScale`). Yardımcılar: `Factor(stat, min)`, `ScalePrice(price, stat)`, `Copies(id)`.
- Host: anlık etkiler `ChangeCopies(+1)` içinde (`PlayerProgression.ServerShiftLevels`, `WaveDirector.ServerAddNextWave`); takım etkileri `WaveDirector.ApplyTeamAugments` (StartWave) ve `TickSwaps`; nadir düşme `KnightCombat.ServerRollRareDrop` (DropEnemyLoot). Q/E bedeli `KnightCombat.CanPay/Pay` üzerinden (Kan Büyüsü, Sessiz Yemin).
- `TurretPlacer.Price` alıcının `TurretPrice` bonusunu içerir; turret atış hızı/patlama alıcının cüzdanından okunur. `PlayerMovement.MaxDashCharges` ve `BaseRunSpeed` eklentileri içerir; yeni `Teleport(Vector3)` (owner).
- **Şeytanın Gözü** (`PlayerWallet.Gamble.cs`, 2026-12-12; eski `BuyAugmentRpc/PickAugmentRpc/DiscardAugmentRpc/ResolvePendingDraw/Choosing/CanRedraw`, eşya `ShopOffer/ChangeOfferRpc/Stacks` ve `PlayerWallet.Shop.cs` kaldırıldı): owner-okur `gamble` NetworkList (slot başına kart ID'si), `gambleState` (alındı/yenilendi bitleri), `gambleRolledFor` (dalga + 1), `gambleVersion`. Okuma: `GambleSlots` 3, `GambleRolled`, `GambleCard(slot)` (−1 boş), `GambleTaken(slot)`, `GambleRerolled(slot)`, `GambleVersion`. Ücret: `GamblePrice` / `GamblePriceFor(wave)` = `gambleBasePrice` (150) × (1 + `gamblePriceGrowth` (0,2))^(dalga − 1), yuvarlanır (Inspector, `PlayerWallet`). Owner RPC: `RollGambleRpc(wave)` (hazırlıkta dalga başına bir kez; host `ServerSpendWithBank(GamblePriceFor(wave))` ile ücreti alır, yetmezse döndürmez), `TakeGambleRpc(slot, wave, version)` (kart `ChangeCopies(+1)` ile uygulanır, slot kilitlenir), `RerollGambleRpc(slot, wave, version)` (slot başına dalgada 1). Host `ServerClearGamble()` `WaveDirector.StartWave`'de: alınmayanlar silinir. Çekiliş `RandomUnused(replacing)`: sınıfa uygun, slotlarda olmayan, sahip olunan tek kopyalık olmayan kartlardan eşit şansla.
- Debug: `PlayerWallet.DebugGrantAugmentRpc/DebugAddGoldRpc` yalnız `UNITY_EDITOR || DEBUG` derlemesinde. F9 `AugmentDebugPanel` kapalı (2026-12-12): oluşturulmaz, F9 normal maçta ve build'de hiçbir şey yapmaz.
- Parça B (2026-12-12): `AugClass.ArrowUser` (Archer veya Ok Fırtınası sahibi). `AugmentFx` ScriptableObject (`Combat/Resources/AugmentFx.asset`, `AugmentFx.Get`): Altın otomatik yetenek ayarları ve efekt prefab'ları. `KnightCombat.TakeDamage(amount, nonLethal)` aşırı yüklemesi (eski imza aynı). `EnemyBase.ServerShove(Vector3)` (host). `KnightCombat.fireballCount` host yazar, her peer okur. `LaunchArrowRpc` artık `quiet` parametresi alır; yeni `RedirectArrowRpc`, `ArrowBlastRpc`.

### Kodeks (taslak, uygulandı, main 2026-12-12)

- **Kodeks** (`UI/MainMenu/CodexPage.cs`, ana menü "Kodeks" butonu): veriyi koddan okur. Sınıflar `CharacterClass`, silahlar `WeaponKind` enum'u üzerinden listelenir; metinleri `Weapons.Attack/Ability/Source/ClassRole/ClassAbility` (WeaponPickup.cs) verir, boş metin "Açıklama henüz yok" görünür. Eklentiler `AugmentCatalog.Cards` (kategoriye göre gruplu: `ShopSkin.GroupOf` → Saldırı/Savunma/Yetenek/Ekonomi, hepsi gold_paper; ikon `ShopSkin.CategoryOf`; `EffectKind.Mana` 2026-12-13 eklendi, Yetenek grubunda), düşmanlar `EnemyCatalog.Enemies` (`EnemyInfo.Tier`: 0 normal / 1 elite / 2 boss → bronz / gümüş / altın kâğıt). Tuş adları `InputSystem` bağlamalarından okunur.
- **Kart görünümü (ShopSkin, dükkân ve Kodeks ortak):** kâğıt `ShopSkin.Paper(rank)` (2 gold_paper: dükkân silah/taret kartları ve Kodeks; 0/1 bronze/silver yalnız Kodeks düşman kartları). Şeytanın Gözü kartları `ShopSkin.Parchment` (shopUI), etkiler `ShopSkin.EffectColumn` (satır başına kategori ikonu, `AugmentEffects`/`EffectText` ile [T] ve (anlık) ekleri). Her kâğıdın kırpma alanı kendi alfasından ölçülür (`PaperUV`, ilk sahne yüklenince) ve 9-slice çizilir (IMGUI `Card`, UI Toolkit `PaperSprite` kenarlıkları); kart dikeyde içerikle uzar, bir satır/listedeki kartlar en uzununun boyunu alır. Yazının arkasında her kartta aynı koyu panel (`ShopSkin.TextBacking`, %80). Renkler tek yerden: artı `EffectRich(text, false)` #7CFF7C, eksi `EffectRich(text, true)` #FF7C7C, açıklama `DescriptionRich` (tuş etiketi [..] altın sarısı kalın, sayılar beyaz kalın). Eklenti veya etki gösteren yeni ekran bu fonksiyonları kullanır; IMGUI stilinde `richText` açık olmalı.
- **Kural:** yeni silah/sınıf ekleyen `Weapons` metinlerini, yeni düşman türü ekleyen `EnemyCatalog` girişini aynı commit'te ekler. `EnemyCatalog.FlyingEyeFromWave/RangedFromWave/EliteFromWave/BossEvery` ForestArena sahnesindeki `WaveDirector` değerleriyle (flyingEyeFromWave 1, rangedFromWave 2, eliteFromWave 4, bossEvery 5) elle aynı tutulur; `EnemyTests` ve `BossWaveTests` karşılaştırır.

### Eklenti testleri (kural, ACTIVE, 2026-12-12)

Otomatik testler `Assets/_Game/Tests/Editor/` içindedir (Editor klasörü: yalnız Editor'de derlenir, build'e girmez). Unity Test Framework EditMode testleri her test için ForestArena'da Play Mode'a girip solo host açar.

- `AugmentTests.Effects(id)`: her kartın her etkisini oyunun kullandığı gerçek değerden ölçer (stat, altın, XP, level, bekleme, dash/zıplama, fiyat, dalga çarpanı, oto yetenek tetiklenmesi). Artının ve eksinin kartın söylediği yönde değiştiğini kontrol eder, sonra kısa bir dalga simüle eder.
- `AugmentTests.StackThree(id)`: her kartı 3 kez üst üste uygular ve dalga simüle eder.
- `AugmentTests.DrawsFitClass`: sınıf başına 500 çekiliş yapar ve sınıf filtresini kontrol eder. `ArrowCardsWithNova`: Ok Fırtınası'nın ok kartlarını açtığını kontrol eder.
- `ShopTests` (dükkân, Play Mode): Şeytanın Gözü ücreti (150/180/216/311, altın yetmezse dönmez ve altın gitmez, aynı dalgada ikinci ödeme yok, yenileme bedava, sonraki dalgada artmış ücret), 3 slot doluyor ve farklı, aynı dalgada tekrar dönmüyor, reroll hakkı 1 ve yalnız o slot değişiyor, alınca eklenti uygulanıyor ve slot kilitleniyor, eski sürümlü istek reddediliyor, dalga başında sonuçlar siliniyor ve sonraki hazırlıkta haklar yenileniyor; çekiliş sınıfa uyuyor ve sahip olunan tek kopyalık kart düşmüyor; Knight silah satın alma (altın yetmezse red), kuşanma, yükseltme Sv.5 sınırı.
- `BossWaveTests` (Play Mode): boss her 5 dalgada ve `EnemyCatalog.BossEvery` ile aynı; boss dalgasında yalnız boss; boss ölünce dalga biter, ek düşmanlar ganimetsiz silinir, yerdeki altın/XP toplanır, bildirim çıkar; sonraki dalga normal.
- `EnemyTests` (Play Mode, 2026-12-13): dalga sayısı ×1,15 ve hız ×1,04, hız tavanı (oyuncu koşusunun %95'i, üç türde), Uçan Göz her dalgada en az 1 ve en çok %30, elite 4. dalgadan; Kodeks ilk dalgaları sahneyle aynı. Uçan Göz yüksekte süzülür, kilitlenir (uyarı, hedef çizgisi, yer dairesi), dalar ve oyuncuya vurur, noktayı geçip durur; tek sprite görünür, materyaller bağlı. Süvari Hayalet kilitlenir, çizgi yanıp söner, kalınlaşıp beyazlaşır, hücum eder, vurur ve iter, U dönüşüne geçer, ani dönmez. İki yeni türde can çalma, MatchResults hasarı, ganimet; elite silah düşürür. Yerdeki düşman havadaki gözle ayrışmaz; turret Uçan Göz'e ateş eder.
- `AugmentCatalogTests`: isimlerin benzersizliğini, her etkinin metnini ve ikonunu, her `AugStat` için ölçüm olup olmadığını kontrol eder.
- Herhangi bir exception ya da `Debug.LogError` testi düşürür. Rapor her çalıştırmada `Temp/AugmentTestReport.tsv` dosyasına yazılır.
- Çalıştırma: Test Runner penceresi (EditMode, `Walogamejam.Tests`) ya da `unity command test run --mode editor --filter Walogamejam.Tests --async-tests true` (yaklaşık 6 dakika).

**Kural:** Yeni bir eklenti kartı ya da `AugStat` ekleyen geliştirici aynı commit'te şunları yapar:
1. Yeni stat için `AugmentProbes.All` içine oyunun gerçekten okuduğu değeri ölçen bir giriş ekler: `Probe.Of` ya da kare bekliyorsa `Probe.Timed`. Pozitif değer okumayı düşürüyorsa yön −1 verir.
2. Ölçüm başlangıç durumu istiyorsa (altın, level) `AugmentProbes.Prepare` içine ekler.
3. Testlerin tamamını çalıştırır; sonuç yeşil değilse kartı `DONE` saymaz.

Yeni kartlar `AugmentCatalog.Cards` üzerinden otomatik olarak teste girer. Ölçümü eksik bir `AugStat` `EveryStatHasProbe` testini düşürür.
