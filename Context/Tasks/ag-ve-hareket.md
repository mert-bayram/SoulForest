# Görev: Bağlantı, temel oturum, arena ve oyuncu hareketi

| Alan | Değer |
| --- | --- |
| Branch | `claude/ag-ve-hareket` |
| Owner | LowPolyCube / Claude |
| Status | IN_PROGRESS: C ve E'nin test sürümü yapıldı (commit edilmedi); D yalnız yerel test HUD'u |
| Objective | DEVELOPMENT_ORDER 1–2: NGO + Relay oturumu ve ağda first-person hareket |
| Out of scope | Combat, silah, wave (DEVELOPMENT_ORDER 3–5, sahibi belirlenecek arkadaş); public lobi listesi, reconnect, host devri |
| Relevant contracts | CONTRACTS.md `C-PLAYER-PREFAB`, `C-PLAYER-INPUT`, `C-NET-AUTHORITY`, `C-FOLDERS` (DRAFT) |
| Verification results | 2026-12-09, açık Editor: derleme 0 hata; test sahnesinde (o zaman Arena, şimdi PlayerTest) Play Mode'da solo Host → oyuncu SpawnPoint_1'de, yerde, owner kamerası açık, sahne kamerası kapalı, imleç kilitli, WeaponSocket mevcut; dash (reflection ile tetiklendi) 6 birim yatay, 2→1 hak, ~5 sn'de 2'ye doldu; Console 0 hata/0 uyarı. Gerçek klavye/fare girdisi ve iki oyunculu senkron (Multiplayer Play Mode) NOT_TESTED: kullanıcı yapacak. |

## Parçalar ve sıra

| Parça | İçerik | Doğrulama |
| --- | --- | --- |
| A. Ağ paketleri | YAPILDI, commit 4b78be6 (push edildi): NGO 2.14.0, Multiplayer Services 2.4.1, Multiplayer Play Mode 3.0.0. Push kullanıcıda. | Editor derleme, Console 0 hata |
| B. Input ve klasörler | YAPILDI, commit 4b78be6 (push edildi): `C-PLAYER-INPUT` action'ları; `Assets/_Game/{Network,Player,Combat,Weapons,Enemies,UI,Scenes}`. | Asset import hatasız, action isimleri contract ile aynı |
| C. Oyuncu prefab'ı ve hareket | YAPILDI (commit edilmedi): `Assets/_Game/Player/{Player.prefab, PlayerMovement.cs, PlayerLook.cs, PlayerSpawnPoint.cs, PlayerAnimationState.cs}`. Görsel `Visual` child'ında (primitive + varsayılan materyal); Animator yok, `PlayerAnimationState` veri açar. Değerler geçici, Inspector'dan ayarlanır (yürüme 5, koşma 8, zıplama 1.2 m, dash 6 m / 0.2 sn). `C-PLAYER-PREFAB` hiyerarşisi, WeaponSocket, CharacterController tabanlı yürüme/koşma/zıplama, yerde 2 haklı yönlü dash (5 sn dolum), owner kamera | Solo Play Mode; host + ikinci istemcide birbirini görme |
| D. Oturum | Ara adım yapıldı: `Test/PlayerTest` sahnesinde NetworkManager + UnityTransport + `NetworkTestHUD` (Host/Client, 127.0.0.1:7777). Kalan: NetworkManager, Host (kod üretir), kodla katılma, Single Player; basit menü ve nickname; test sahnesine yükleme | İki istemci aynı sahnede; sonra iki bilgisayarda Windows build |
| E. Test sahnesi | `Assets/_Game/Scenes/Test/PlayerTest.unity`: yalnız Plane (60x60), 4 SpawnPoint, NetworkManager, directional light. Build Settings'te ilk sahne. Gerçek harita ekipte, ayrı sahnede; agent yapmaz (C-ASSETS). | Play Mode: solo Host temiz (2026-12-09) |

Parça B ve C main'e girince combat işi prefab'a component ekleyebilir.

## Açık noktalar (yalnız bu işi etkileyenler)

- Dash süre/mesafe değeri tasarımda TBD; ayarlanabilir alan + geçici test değeri kullanılır, onaylı değer gibi raporlanmaz.
- Single Player'ın Relay/servis olmadan yerel host olarak çalışması hedeflenir; çevrimdışı açılış ayrıca test edilir.
- Owner-authority hareket kabulü CONTRACTS `C-NET-AUTHORITY` içinde öneri; kullanıcı onayı bekleniyor.
