# Teknik mimari

Hedef Windows indirilebilir oyun; ağ tercihi listen server NGO + Relay. Temel oturum, menü ve oyuncu hareketi PR #3 ile uygulandı. Combat, dalga, ekonomi ve kalıcı ilerleme mimarisi henüz uygulanmadı. Güncel doğrulama sınırları [CURRENT_STATE.md](CURRENT_STATE.md) içindedir. Bir sistemin ayrıntısı gerekiyorsa `Systems/` altında ayrı dosya açın.

| Alan | Durum |
| --- | --- |
| Oyun motoru ve versiyonu | Unity 6000.6.12f1; Universal 3D (URP) |
| Programlama dili | C# (Unity scriptleri); sürüm/ek araçlar TBD |
| Kullanılan teknolojiler | URP 17.6.0, Input System 1.20.1, NGO 2.14.0, Multiplayer Services 2.4.1 (Relay), Multiplayer Play Mode 3.0.0; kaynak `Packages/manifest.json` |
| Proje klasör yapısı | `Assets/`, `Packages/`, `ProjectSettings/` kökte; oyun kodu ve sahneleri `Assets/_Game` altında, bölüm ayrımı `CONTRACTS.md` içinde |
| Sistemlerin genel mimarisi | Temel 1–4 kişilik listen server oturumu NGO + Relay ile uygulandı; tam oyun döngüsü plan aşamasında |
| Sistem sorumlulukları | Ağ/oturum `GameSession`; oyuncu hareketi/kamera `PlayerMovement` ve `PlayerLook`. Diğer sistemler henüz yok |
| Sistem sahipleri | Ağ/hareket: LowPolyCube / Claude; diğer gameplay işleri için `TASKS.md` esas alınır |
| Sistem bağımlılıkları | Ağ/hareket temeli ve oyuncu prefab'ı combat için hazır; sonraki bağımlılıklar `DEVELOPMENT_ORDER.md` içinde |
| Veri akışı | Oyuncu hareketi owner tarafında simüle edilip NGO ile eşitlenir; ilerideki combat/ekonomi akışları henüz uygulanmadı |
| Event ve iletişim mimarisi | Temel oturum `GameSession.Changed` event'ini ve NGO sahne/bağlantı callback'lerini kullanır; diğer sistemler TBD |
| Scene veya level yönetimi | `MainMenu` → NGO sahne yüklemesiyle `PlayerTest`; gerçek orman haritası henüz eklenmedi |
| Input yönetimi | `Assets/InputSystem_Actions.inputactions`; eylem adları `CONTRACTS.md` içinde |
| Game state yönetimi | Temel oturum modu `GameSession` içinde; maç/wave state'i henüz yok |
| UI mimarisi | Mevcut ana menü ve oturum paneli UI Toolkit (UXML/USS); gameplay HUD henüz yok |
| Asset yönetimi | TBD |
| Build ve packaging süreçleri | Windows Standalone build 2026-12-09 yerel denetimde oluşturuldu; dağıtım paketi ve iki bilgisayarlı çalışma NOT_TESTED |
| Teknik kısıtlamalar | TBD |
| Açık teknik sorular | Combat/ekonomi otoritesi, host devri/reconnect, offline ödül teslimi ve kayıt biçimi |

## Unity ve Git çalışma kuralları

- Unity projesi açıldığında `Assets/`, `Packages/`, `ProjectSettings/` ve asset/klasör `.meta` dosyalarını birlikte sürüm kontrolüne alın. `Library/`, `Temp/`, `UserSettings/` ve diğer üretilen dosyalar `.gitignore` kapsamındadır.
- Ekip aynı Unity Editor sürümünü `ProjectSettings/ProjectVersion.txt` üzerinden kullansın. Sürüm yükseltmesini ortak değişiklik olarak koordine edin; burada önceden sürüm uydurmayın.
- Unity Editor'da **Visible Meta Files** ve **Force Text** ayarlarını doğrulayın. Asset taşıma/yeniden adlandırmada eşleşen `.meta` dosyasını koruyun.
- Sahne, prefab ve diğer ortak asset'leri aynı anda düzenleyen kişiler değişiklikleri önceden koordine etsin. Merge conflict'i Unity içeriğini anlayarak çözün; açılış/Play Mode doğrulaması yapın.
- Yeni mekanikleri mümkün olduğunca ayrı bileşen ve açık contract sınırlarıyla kurun. Somut oyun yapısı belli olmadan sistem, klasör veya soyutlama icat etmeyin.

## Onaylı teknik hedefler / mevcut durum

- Unity 6000.6.12f1 URP korunur; Windows indirilebilir build.
- NGO + Relay paketleri kurulu; private oturum oluşturma ve kodla katılma `GameSession` içinde uygulanmış durumda. Gerçek iki bilgisayarlı Windows bağlantısı henüz doğrulanmadı.
- Listen server: oyunculardan biri host olur. Single Player yerel NGO host olarak Relay/Unity Services başlatmadan solo Play Mode'da doğrulandı; internet kapalı gerçek Windows çalışması ayrıca test edilmeli.
- Nickname yerel `PlayerPrefs` kaydıyla uygulandı. Kalıcı gelişim tasarımı onaylı, ancak kaydı ve oyuncu kimliği henüz uygulanmadı.
- Silah pickup pooling, yerde fizik ve cooldown durumunun korunması tasarım gereksinimidir; henüz sınıf/pool API'si yok.
- Seçilen sistemlerin lisansı/asset listesi uygulama görevinde kaydedilir; bu belgede dış asset eklenmedi.

## Önerilen uygulama yaklaşımı — henüz contract değil

- Mevcut private oda/kod/Relay ve anonim giriş temelini genişletirken public liste ve hazır lobi akışını ayrı kapsamda ele alın.
- Düşman, wave, hasar, banka/shop, pickup ve revive işlemlerinde host doğrulaması; aynı para veya silahın iki kez kullanılması engellensin.
- Yetenek/eklenti içeriği ile maç state'ini ayır; pasif stack, cooldown, down/revive ve oyuncu kimliği reconnect'e taşınabilir olsun.
- API, event ve veri şemaları sistem sahipleriyle CONTRACTS.md'de koordine edilmeden ortak arayüz olarak kabul edilmez.

## Slice sonrası çözülmesi gerekenler

Host devri yalnız lobi sahibini değiştirmek değildir: aktif gameplay state'i yeni host'a aktarılmalıdır. Oyuncu state'i, silah kimliği/cooldown, turret sahipliği/ortak tamir ilerlemesi, düşman/wave, shop/banka ve istatistikler gibi durumu kapsayan snapshot ihtiyacı araştırılacak. Kullanıcı davranışı onayladı; teknik yöntem veya uyumluluk doğrulanmadı.

Offline oyuncuya sessiz maç sonu XP teslimi, bütün oyuncuların ayrılması ve başka maça girişte önceki bankaya anlık transfer, yalnız yerel kayıt seçimiyle kendiliğinden sağlanmaz. Kimlik, iletişim ve güvenilir/tekrarsız ödül teslimi çözümü açık; harici backend ekleme kararı alınmadı. Bu hedefler slice'ın ön koşulu değildir.

## Editor otomasyonu (doğrulandı)
Unity CLI 1.3.0 + com.unity.pipeline 1.0.1, Codex Unity plugin 0.1.10-beta ve unity-pipeline skill. Canlı Editor komutları CLI üzerinden; ek MCP server yok. Gameplay ağı değildir. Ekip kurulumu: [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md).
