# Teknik mimari

Unity başlangıç projesi oluşturuldu. Oyun mimarisi ve hedef platform henüz belirlenmedi. Kararlar alındıkça kısa ve doğrulanabilir bilgi girin. Bir sistemin ayrıntısı gerekiyorsa `Systems/` altında ayrı dosya açın.

| Alan | Durum |
| --- | --- |
| Oyun motoru ve versiyonu | Unity 6000.6.12f1; Universal 3D (URP) |
| Programlama dili | C# (Unity scriptleri); sürüm/ek araçlar TBD |
| Kullanılan teknolojiler | Unity, URP; paket sürümleri `Packages/manifest.json` ve `Packages/packages-lock.json` içinde |
| Proje klasör yapısı | `Assets/`, `Packages/`, `ProjectSettings/` depo kökünde; `Assets/` iç düzeni TBD |
| Sistemlerin genel mimarisi | TBD |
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
| Açık teknik sorular | Hedef platform, oynanış sistemleri ve mimari kararları bekleniyor. |

## Unity ve Git çalışma kuralları

- Unity projesi açıldığında `Assets/`, `Packages/`, `ProjectSettings/` ve asset/klasör `.meta` dosyalarını birlikte sürüm kontrolüne alın. `Library/`, `Temp/`, `UserSettings/` ve diğer üretilen dosyalar `.gitignore` kapsamındadır.
- Ekip aynı Unity Editor sürümünü `ProjectSettings/ProjectVersion.txt` üzerinden kullansın. Sürüm yükseltmesini ortak değişiklik olarak koordine edin; burada önceden sürüm uydurmayın.
- Unity Editor'da **Visible Meta Files** ve **Force Text** ayarlarını doğrulayın. Asset taşıma/yeniden adlandırmada eşleşen `.meta` dosyasını koruyun.
- Sahne, prefab ve diğer ortak asset'leri aynı anda düzenleyen kişiler değişiklikleri önceden koordine etsin. Merge conflict'i Unity içeriğini anlayarak çözün; açılış/Play Mode doğrulaması yapın.
- Yeni mekanikleri mümkün olduğunca ayrı bileşen ve açık contract sınırlarıyla kurun. Somut oyun yapısı belli olmadan sistem, klasör veya soyutlama icat etmeyin.
