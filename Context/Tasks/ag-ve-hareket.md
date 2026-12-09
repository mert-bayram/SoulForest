# Görev: Bağlantı, temel oturum, arena ve oyuncu hareketi

| Alan | Değer |
| --- | --- |
| Branch | `claude/ag-ve-hareket` |
| Owner | LowPolyCube / Claude |
| Status | IN_PROGRESS (planlama; kod yazılmadı) |
| Objective | DEVELOPMENT_ORDER 1–2: NGO + Relay oturumu ve ağda first-person hareket |
| Out of scope | Combat, silah, wave (DEVELOPMENT_ORDER 3–5, sahibi belirlenecek arkadaş); public lobi listesi, reconnect, host devri |
| Relevant contracts | CONTRACTS.md `C-PLAYER-PREFAB`, `C-PLAYER-INPUT`, `C-NET-AUTHORITY`, `C-FOLDERS` (DRAFT) |
| Verification results | NOT_TESTED |

## Parçalar ve sıra

| Parça | İçerik | Doğrulama |
| --- | --- | --- |
| A. Ağ paketleri | YAPILDI (commit edilmedi): NGO 2.14.0, Multiplayer Services 2.4.1, Multiplayer Play Mode 3.0.0. Push kullanıcıda. | Editor derleme, Console 0 hata |
| B. Input ve klasörler | YAPILDI (commit edilmedi): `C-PLAYER-INPUT` action'ları; `Assets/_Game/{Network,Player,Combat,Weapons,Enemies,UI,Scenes}`. | Asset import hatasız, action isimleri contract ile aynı |
| C. Oyuncu prefab'ı ve hareket | `C-PLAYER-PREFAB` hiyerarşisi, WeaponSocket, CharacterController tabanlı yürüme/koşma/zıplama, yerde 2 haklı yönlü dash (5 sn dolum), owner kamera | Solo Play Mode; host + ikinci istemcide birbirini görme |
| D. Oturum | NetworkManager, Host (kod üretir), kodla katılma, Single Player; basit menü ve nickname; test sahnesine yükleme | İki istemci aynı sahnede; sonra iki bilgisayarda Windows build |
| E. Arena | Basit orman açıklığı (blokaj), sınırlar, spawn noktaları | Play Mode |

Parça B ve C main'e girince combat işi prefab'a component ekleyebilir.

## Açık noktalar (yalnız bu işi etkileyenler)

- Dash süre/mesafe değeri tasarımda TBD; ayarlanabilir alan + geçici test değeri kullanılır, onaylı değer gibi raporlanmaz.
- Single Player'ın Relay/servis olmadan yerel host olarak çalışması hedeflenir; çevrimdışı açılış ayrıca test edilir.
- Owner-authority hareket kabulü CONTRACTS `C-NET-AUTHORITY` içinde öneri; kullanıcı onayı bekleniyor.
