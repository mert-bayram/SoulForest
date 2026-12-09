# Teknik mimari

Unity başlangıç projesi oluşturuldu. Hedef Windows indirilebilir oyun; ağ tercihi listen server NGO + Relay. Gameplay mimarisinin uygulanması ve sistem sahipleri henüz belirlenmedi. Kararlar alındıkça kısa ve doğrulanabilir bilgi girin. Bir sistemin ayrıntısı gerekiyorsa `Systems/` altında ayrı dosya açın.

| Alan | Durum |
| --- | --- |
| Oyun motoru ve versiyonu | Unity 6000.6.12f1; Universal 3D (URP) |
| Programlama dili | C# (Unity scriptleri); sürüm/ek araçlar TBD |
| Kullanılan teknolojiler | Unity, URP; paket sürümleri `Packages/manifest.json` ve `Packages/packages-lock.json` içinde |
| Proje klasör yapısı | `Assets/`, `Packages/`, `ProjectSettings/` depo kökünde; `Assets/` iç düzeni TBD |
| Sistemlerin genel mimarisi | Hedef: 1–4 kişilik listen server; Unity NGO + Relay; henüz uygulanmadı |
| Sistem sorumlulukları | TBD |
| Sistem sahipleri | NOT_DECIDED |
| Sistem bağımlılıkları | TBD |
| Veri akışı | TBD |
| Event ve iletişim mimarisi | TBD |
| Scene veya level yönetimi | TBD |
| Input yönetimi | TBD |
| Game state yönetimi | TBD |
| UI mimarisi | TBD |
| Asset yönetimi | TBD |
| Build ve packaging süreçleri | TBD |
| Teknik kısıtlamalar | TBD |
| Açık teknik sorular | Paket sürümleri, otorite sınırları, host devri/reconnect, offline ödül teslimi ve kayıt biçimi |

## Unity ve Git çalışma kuralları

- Unity projesi açıldığında `Assets/`, `Packages/`, `ProjectSettings/` ve asset/klasör `.meta` dosyalarını birlikte sürüm kontrolüne alın. `Library/`, `Temp/`, `UserSettings/` ve diğer üretilen dosyalar `.gitignore` kapsamındadır.
- Ekip aynı Unity Editor sürümünü `ProjectSettings/ProjectVersion.txt` üzerinden kullansın. Sürüm yükseltmesini ortak değişiklik olarak koordine edin; burada önceden sürüm uydurmayın.
- Unity Editor'da **Visible Meta Files** ve **Force Text** ayarlarını doğrulayın. Asset taşıma/yeniden adlandırmada eşleşen `.meta` dosyasını koruyun.
- Sahne, prefab ve diğer ortak asset'leri aynı anda düzenleyen kişiler değişiklikleri önceden koordine etsin. Merge conflict'i Unity içeriğini anlayarak çözün; açılış/Play Mode doğrulaması yapın.
- Yeni mekanikleri mümkün olduğunca ayrı bileşen ve açık contract sınırlarıyla kurun. Somut oyun yapısı belli olmadan sistem, klasör veya soyutlama icat etmeyin.

## Onaylı teknik hedefler / mevcut durum

- Unity 6000.6.12f1 URP korunur; Windows indirilebilir build.
- NGO + Relay seçimi onaylıdır. 2026-12-09 Packages/manifest.json kontrolünde NGO ve Multiplayer Services paketleri yok; bu belge paket kurmaz.
- Listen server: oyunculardan biri host olur. Single Player ayrı oyuncusuz bulut oturumu gerektirmeyen yerel akış hedefi olarak ele alınmalı; çevrimdışı çalışma ayrıca doğrulanmalı.
- Yerel kalıcı gelişim ve nickname kaydı onaylı; dosya formatı ve oyuncu kimliği TBD.
- Silah pickup pooling, yerde fizik ve cooldown durumunun korunması tasarım gereksinimidir; henüz sınıf/pool API'si yok.
- Seçilen sistemlerin lisansı/asset listesi uygulama görevinde kaydedilir; bu belgede dış asset eklenmedi.

## Önerilen uygulama yaklaşımı — henüz contract değil

- Multiplayer Services SDK üzerinden lobi/kod/Relay ve anonim kimlik doğrulama; uygun sürümler kurulum görevinde doğrulansın.
- Düşman, wave, hasar, banka/shop, pickup ve revive işlemlerinde host doğrulaması; aynı para veya silahın iki kez kullanılması engellensin.
- Yetenek/eklenti içeriği ile maç state'ini ayır; pasif stack, cooldown, down/revive ve oyuncu kimliği reconnect'e taşınabilir olsun.
- API, event ve veri şemaları sistem sahipleriyle CONTRACTS.md'de koordine edilmeden ortak arayüz olarak kabul edilmez.

## Slice sonrası çözülmesi gerekenler

Host devri yalnız lobi sahibini değiştirmek değildir: aktif gameplay state'i yeni host'a aktarılmalıdır. Oyuncu state'i, silah kimliği/cooldown, turret sahipliği/ortak tamir ilerlemesi, düşman/wave, shop/banka ve istatistikler gibi durumu kapsayan snapshot ihtiyacı araştırılacak. Kullanıcı davranışı onayladı; teknik yöntem veya uyumluluk doğrulanmadı.

Offline oyuncuya sessiz maç sonu XP teslimi, bütün oyuncuların ayrılması ve başka maça girişte önceki bankaya anlık transfer, yalnız yerel kayıt seçimiyle kendiliğinden sağlanmaz. Kimlik, iletişim ve güvenilir/tekrarsız ödül teslimi çözümü açık; harici backend ekleme kararı alınmadı. Bu hedefler slice'ın ön koşulu değildir.

## Editor otomasyonu (doğrulandı)
Unity CLI 1.3.0 + com.unity.pipeline 1.0.1, Codex Unity plugin 0.1.10-beta ve unity-pipeline skill. Canlı Editor komutları CLI üzerinden; ek MCP server yok. Gameplay ağı değildir. Ekip kurulumu: [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md).
