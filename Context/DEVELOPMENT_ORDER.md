# Geliştirme sırası ve iş seçimi

Bu belge uygulama planıdır; hiçbir satır tamamlanmış iş veya otomatik sahiplik ataması değildir. Gerçek durum için [CURRENT_STATE.md](CURRENT_STATE.md), kimin ne yaptığını görmek için [TASKS.md](TASKS.md) ve kaynak kod kontrol edilir. Kapsam ve kabul ölçütleri [ROADMAP.md](ROADMAP.md) içindedir.

## Agent'ın kullanıcıyla başlangıç akışı

1. AGENTS başlangıç kontrolünü yap. Aşağıdaki sırayı kullanıcıya kısa bir özet halinde sun: **bağlantı → hareket/arena → combat temeli → karakter/silah → düşman/dalga → ödül/stat → shop → sonuç/kalıcı ilerleme → genişletmeler**. Kayda göre hangi parçaların hazır veya başka birinde olduğunu söyle; önerilen ilk uygun işi belirt.
2. Kullanıcı hangi kısmı yapmak istediğini seçsin. Örnek soru: “Bu sırada hangi kısmı üstlenmek istiyorsun?” Kullanıcı bir kısmı zaten seçmişse tekrar sorma. Tüm vertical slice'ı seçmişse aşağıdaki ilk sekiz adımı bağımlılık sırasıyla ele al.
3. Seçimi iş adıyla TASKS'a kaydet; sorumlu, durum, branch ve ortak sahne/prefab kapsamını belirt. ID üretme. Ayrıntı gerekirse `Tasks/oyuncu-hareketi.md` gibi anlaşılır isimli bir belge kullan; her küçük iş için ayrı belge gerekmez.
4. Seçilen satırdaki tasarım bölümlerini, mevcut ilgili `Systems/` ve handoff kayıtlarını, `ARCHITECTURE.md` ve ilgili `CONTRACTS.md` maddelerini, sonra ilgili kodu oku. Bütün tasarım dosyalarını her seferinde baştan sona okuma. Editor işlemi gerekiyorsa `UNITY_CODEX_SETUP.md` talimatlarını uygula.
5. Bağımlılıklar hazırsa seçilen kısmı uygula. Hazır değilse engeli ve gereken en küçük arayüzü açıkla; diğer işin sahibinin dosyalarını kendiliğinden devralma. Bağımsız bileşen/test sahnesinde ilerlemek mümkünse kapsam içinde ilerle; geçici test verisini gerçek entegrasyon gibi raporlama.
6. İlgili Editor/Play Mode/build doğrulamasını yap; sonucu ve kalan işi kaydet. Kullanıcının mevcut Git yetkilendirmesine göre commit/PR paylaşımını tamamla. Biten işten sonra kullanıcı seçmeden ilgisiz yeni bir kısmı üstlenme.

## İlk hedef: vertical slice

Sayılar yalnız okuma ve bağımlılık sırasıdır, görev ID'si değildir. Gerekli UI her sistemle birlikte yapılır; bütün UI veya ağ entegrasyonu sona bırakılmaz. Her adım küçük, çalışan bir sonuç üretir.

| Sıra / bölüm | Yapılacak ve doğrulanacak sonuç | Ön koşul | GAME_DESIGN içinde okunacak bölüm / ek kaynak |
| --- | --- | --- | --- |
| 1. Bağlantı ve temel oturum | NGO + Relay kurulumu; host/kodla katılma, basit lobi ve solo giriş; iki oyuncunun aynı test sahnesine yüklenmesi. Önce iki istemci, sonra ayrı bilgisayarlarda Windows build. | Unity proje/Editor kurulumu | Ana menü ve lobi; ARCHITECTURE, UNITY_CODEX_SETUP |
| 2. Arena ve oyuncu hareketi | Orman açıklığının basit hali; first-person kamera, yürüme/koşma/zıplama, yerde yönlü dash; ağdaki oyuncuları doğru görme. | Oturum ve oyuncu spawn'ı | Arena, düşmanlar ve dalgalar; Class, karakter ve kontroller |
| 3. Combat ve yaşam temeli | Can, mana, hasar/modifier, etkileşim; hedef üzerinde normal saldırı, down/revive ve takım yenilgisi. Host doğrulaması ve eşzamanlı etkileşim testi. | Oyuncu ve ağ temeli | Class, karakter ve kontroller; Down/revive; CONTRACTS combat/revive |
| 4. Başlangıç karakterleri ve silahlar | Knight/Broadsword, Archer/Shortbow, Mage/Wand; Q/E, cooldown/mana HUD, pozitif/negatif etkiler, silah bırakma/alma ve pool. Önce bir seti uçtan uca çalıştır, sonra diğer ikisini ekle. | Combat, stat/modifier ve etkileşim temeli | Class, karakter ve kontroller; Silahlar ve özel drop'lar; CONTENT_CATALOG başlangıç aktifleri |
| 5. Düşman ve dalga döngüsü | Basit düşman hareketi/saldırısı, küçük gruplarla spawn, wave bitişi/hazırlık, 5. dalga boss'u ve sonraki dalga. Hazır combat ile gerçek co-op savaş/yenilgi testi. | Arena, hasar ve oynanabilir silah | Arena, düşmanlar ve dalgalar; ROADMAP |
| 6. Ödül ve maç içi gelişim | Altın/XP görselleri ve toplama, bağlı oyunculara paylaşım, kişisel multiplier, wave sonunda level/skill point, stat menüsü ve artan maliyet. | Düşman ölümü, wave ve stat temeli | Ödül ve stat gelişimi; CONTRACTS wave/ekonomi |
| 7. Hazırlık dükkânı ve eklentiler | Wave arası dükkân: Silahlar (satın al/kuşan/yükselt), bedava Şeytanın Gözü (yan etkili eklenti havuzu, slot başına alma ve 1 reroll), Banka. Slice'a alınacak ayrıntıları açıkça kaydet. | Hazırlık süresi, ekonomi, modifier | GAME_DESIGN "Hazırlık, dükkân, Şeytanın Gözü, banka"; CONTENT_CATALOG "Dükkân silahları" ve "Eklentiler"; ROADMAP |
| 8. Sonuç, kalıcı ilerleme ve tekrar maç | İstatistik/MVP, maç sonu XP, en az bir kalıcı geliştirme, yerel kayıt, lobiye dönüş ve sonraki maçta etkisi. Tam döngüyü Windows'ta iki gerçek bilgisayarla, ayrıca 1 ve 4 oyuncuyla doğrula. | Önceki gameplay döngüsü ve sonuç verisi | Sonuç ve kalıcı ilerleme; ROADMAP kabul ölçütleri |

Açık pasif, eklenti etkisi, mana bedeli veya cooldown kararlarını uydurup onaylı tasarım gibi uygulama. Yalnız seçilen işi engelleyenleri kullanıcıyla netleştir. Bağlantı, hasar, ekonomi ve kayıt arayüzlerini ilk ihtiyaçta kısa biçimde koordine et; ileride reconnect gerekebileceğini hesaba kat, slice öncesinde tam migration sistemi kurmaya çalışma.

## Slice sonrası: kalan süreye göre önerilen sıra

Çalışan slice korunur. Kullanıcı farklı bir kısmı seçebilir; bağımlılık ve teslim riski belirtilir. Bu liste tümünün jam'e yetişeceği sözü değildir.

| Sıra / bölüm | İçerik ve bağımlılık | Okuma rotası |
| --- | --- | --- |
| 9. Lobi ve maç akışını tamamlama | Public/private ve açık lobi listesi; hazır/karakter/ayar kilitleri, kick, yükleme bekleme, bağımsız sonuçtan dönüş, forfeit. Temel oturum/sonuç üzerine kurulur. | Ana menü ve lobi; Teslim olma; Sonuç ve kalıcı ilerleme |
| 10. Ekonomiyi genişletme | Ortak banka, slice'ta ertelenen shop kuralları, eklenti yok etme ve daha fazla eklenti. Mevcut ekonomi/modifier üzerine kurulur. | Hazırlık, shop, eklenti, banka; CONTENT_CATALOG |
| 11. Turret | Satın alma/yerleştirme, hasar, taşıma, kırılma, ortak tamir ve regen. Ekonomi, combat ve etkileşim gerekir. | Turret; CONTRACTS revive/turret |
| 12. Reconnect ve host devri | Önce oyuncu kimliği ve state korunması/reconnect; sonra host state aktarımı, yeni host seçimi ve hata akışları. Banka/silah/turret dahil mevcut state koordine edilir. Offline ödül tesliminin açık teknik çözümü ayrıca belirlenir. | Reconnect ve host devri; ARCHITECTURE slice sonrası; CONTRACTS |
| 13. İçerik ve özgün itemler | Yeni karakter/silah/pasif/eklenti, elite/boss, karakter açma ve kalıcı upgrade çeşitleri; ardından tutma/yeme/forcefeed gibi iteme özel etkileşimler. İlgili temel sistemler hazır olmalı; kararlaştırılmamış item davranışını uydurma. | CONTENT_CATALOG; Silahlar ve özel drop'lar; Sonuç ve kalıcı ilerleme |
| 14. Teslim için son geçiş | Denge, görsel/ses, performans, Windows paketleme ve temiz bilgisayarda açılış/katılım testi; yetişmeyen kapsamı açıkça ertele. | ROADMAP; KNOWN_ISSUES; UNITY_CODEX_SETUP |

Görsel/ses üretimi ve bağımsız içerik hazırlığı uygun arayüzler belirlendikten sonra paralel yürüyebilir. Test, performans kontrolü ve build alma yalnız son adımın işi değildir; geliştirme boyunca sürer. Ortak scene/prefab ve paket dosyalarını aynı anda değiştirmeden önce koordinasyon kur.
