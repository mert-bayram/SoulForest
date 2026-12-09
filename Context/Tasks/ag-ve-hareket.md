# Görev: Bağlantı, temel oturum, arena ve oyuncu hareketi

| Alan | Değer |
| --- | --- |
| Branch | `claude/ag-ve-hareket` |
| Owner | LowPolyCube / Claude |
| Status | IN_PROGRESS: PR #3 main'e entegre; ayrı bilgisayarlarda Windows testi ve aşağıdaki açık kontroller bekliyor. Önceki commit edilmedi notları tarihsel çalışma notlarıdır. |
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
| D. Oturum | YAPILDI (commit edilmedi): `Assets/_Game/Scenes/MainMenu.unity` (Build listesinde ilk). `Network/GameSession.cs` (NetworkManager objesinde; Multiplayer Services Session API, anonim giriş, `WithRelayNetwork`, private oda, en çok 4; Single Player Relay/servis olmadan 127.0.0.1 yerel host), `PlayerProfile.cs` (nickname PlayerPrefs), `SessionErrorMessages.cs` (Türkçe hata). UI Toolkit: `UI/MainMenu` (Nickname, Host, Kodla Katıl, Single Player, Çıkış), `UI/SessionOverlay` (oyunda kod + Kopyala + Menüye dön), `UI/GamePanelSettings.asset`, `UI/GameTheme.tss`, `UI/Common.uss` (sade, görsel ekipte). Host NGO scene management ile `PlayerTest`'e geçer; oyuncuları sahne yüklenince/istemci senkronlanınca `GameSession` spawn eder (NetworkManager PlayerPrefab boş). PlayerTest'teki test NetworkManager + `NetworkTestHUD` menüden gelindiğinde kendini siler. | İki istemci aynı sahnede; sonra iki bilgisayarda Windows build |
| E. Test sahnesi | `Assets/_Game/Scenes/Test/PlayerTest.unity`: yalnız Plane (60x60), 4 SpawnPoint, NetworkManager, directional light. Build Settings'te MainMenu sonrasındaki oyun test sahnesi. Gerçek harita ekipte, ayrı sahnede; agent yapmaz (C-ASSETS). | Play Mode: solo Host temiz (2026-12-09) |

Parça B ve C main'e girince combat işi prefab'a component ekleyebilir.

## D doğrulaması (2026-12-09)

- Derleme 0 hata; Console'da yeni hata/uyarı yok (klondaki 2 uyarı bu işten önceki: Services environment, Transport receive queue).
- Kullanıcının Play Mode denemesi sırasında salt okunur kontrol: ana Editor menüden Host → `RelayUnityTransport`, kod üretildi (`NBN8BD`), PlayerTest yüklendi, oyuncu SpawnPoint'te, overlay kodu gösteriyor, sahnede tek NetworkManager (test HUD silinmiş). MPPM klonu (Player 2) Single Player → `UnityTransport` 127.0.0.1, yerel host, PlayerTest + oyuncu.
- Düzeltme (kullanıcı bildirimi): overlay butonlarına tık imleci yeniden kilitliyor, buton çalışmıyordu. `UI/UIPointer.cs` eklendi; `PlayerLook` imleci yalnız fare UI Toolkit paneli dışındayken kilitler (`SessionOverlayUI` paneli `UIPointer.Track` ile kayıtlı). Host menüye dönünce menüdeki yeni NetworkManager da siliniyordu; `GameSession` eski objeyi sahne yüklemeden önce `DestroyImmediate` ile siler.
- MPPM (ana Editor host + Player 2 klon, Relay, script eval ile buton handler'ları): kodla katılma → iki tarafta 2 oyuncu; istemci Menüye dön → menü, host'ta 1 istemci; tekrar katılma çalıştı; host Menüye dön → host menüde (tek NetworkManager/GameSession), istemci menüde "Host ile bağlantı koptu: Disconnected due to host shutting down."; host menüden yeniden oda açabildi. UI üzerinde sahte pointer + fare tıkı: imleç serbest kaldı; UI dışında tık: kilitlendi. Console 0 hata; uyarılar: SDK "StopAsync: session was never started" (çıkışta), bir kez host çıkışında 5 sn zaman aşımı uyarısı (menüye yine dönüldü).
- NOT_TESTED: gerçek fareyle overlay tıklaması, hata mesajları (yanlış kod, internet yok), nickname'in yeniden açılışta dolu gelmesi, iki bilgisayarda Windows build. Kullanıcı test edecek.
- Cloud: proje `GameJam2026` (cloudProjectId `08efa35f-…`, org `mertmustafacanbayram`) bağlı; Relay ile oda oluşturma çalıştığı için Relay/Lobby erişimi açık görünüyor.

## Açık noktalar (yalnız bu işi etkileyenler)

- Anonim kimlik her oyun açılışında yenilenir (`ClearSessionToken`): aynı bilgisayardaki iki kopya/MPPM klonları aynı oyuncu sayılmasın diye. Reconnect işi (slice sonrası) kalıcı kimlik isterse değiştirilir.
- Nickname yalnız yerelde; ağda gösterilmiyor (ihtiyaç olunca session player property veya NetworkVariable).

- Dash süre/mesafe değeri tasarımda TBD; ayarlanabilir alan + geçici test değeri kullanılır, onaylı değer gibi raporlanmaz.
- Single Player'ın Relay/servis olmadan yerel host olarak çalışması hedeflenir; çevrimdışı açılış ayrıca test edilir.
- Owner-authority hareket kabulü CONTRACTS `C-NET-AUTHORITY` içinde öneri; kullanıcı onayı bekleniyor.
