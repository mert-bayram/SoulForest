# Sistemler arası sözleşmeler

Henüz sistem veya onaylanmış contract yok. Public interface, fonksiyon imzası, event, veri yapısı, enum, ortak sınıf, sistem bağımlılığı ve iletişim yöntemini burada koordine edin. Gerçek uygulamayla uyumunu ilgili kodda kontrol edin.

| Contract ID | Sistemler / sahipler | Arayüz veya veri | Sürüm / durum | İlgili görev |
| --- | --- | --- | --- | --- |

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
| Shop / banka | Satın alma, kilit, reroll ve transferin tutarlılığı; 30 sn kopma transferi, başka maça giriş bildirimi |
| Pickup / inventory | Tek silah, class uygunluğu, instance kimliği, pool dönüşü, yerde akan cooldown |
| Revive / turret | Kalıcı ortak ilerleme, eşzamanlı etkileşim hızı, sahiplik ile kullanım yetkisinin ayrılması |
| Sonuç / kayıt | Gerçek hasar, turret atfı, ayakta wave süresi, friendly fire ayrımı; sessiz ve tekrarsız offline XP |
| Host migration | Duraklama, snapshot, yeni host'ta state'in korunması; başarısız geçiş davranışı |

Özellikle yerel kayıt ile offline ödül hedefi arasındaki teknik eksik çözümsüzdür; veri teslimi yapılmış gibi raporlanmamalıdır.
