# UI çizim teslimi ve Unity göstergeleri

2026-12-09 kullanıcı kararları. Bu belge görsel üretim talimatıdır; uygulanmış UI durumu değildir. Görsel tarzı ve paleti kullanıcı ile çizer belirleyecek. Karakter görselleri her yerde 3D model renderlarından alınır.

## Arkadaşın çizeceği parçalar

- Ana menü, maç oluşturma, maç bulma ve oyun öncesi lobi ekranlarının arka planları, çerçeveleri ve buton görselleri. Lobi karakter kartlarında 3D karakter renderları kullanılacağı için ayrıca portre çizilmez. Oyun logosu çizilmez; başlık Unity metnidir.
- Soldan açılan stat panelinin arka planı/çerçevesi ve altı basit ikon: max health = kırmızı kalp; health regen = artılı pembe kalp; armor = sarı kalkan; mana = açık mavi damla; strength = kırmızı kılıç; ability power = mor daire. Değer, maliyet ve yükseltme okları Unity tarafından çizilir.
- Dükkân (2026-12-12 roguelike düzen): tahta arka plan (wood2), sol üst Silahlar, sol alt Banka, sağ alt Şeytanın Gözü butonu; silah kartları (gold_paper), Şeytanın Gözü kartları (shopUI parşömen), slot makinesi makaraları (şimdilik kodla çizilen koyu kırmızı çerçeve ve yeşil sonuç penceresi; ekip çizimiyle değiştirilebilir), reroll sembolü. Silahlara özel ikonlar henüz yok (kartlarda kategori ikonu kullanılıyor).
- Üç seçenekli eklenti seçim ekranının arka planı ve kartları. Eklentilerin bireysel sembolleri henüz çizilmez; sembol yeri boş bırakılır. Shop silahları için ileride ayrı 2D çizimler yapılacak; bu teslimde yer tutucu alan yeterli. Sahip olunan eklentiler shop açıkken yan bölümde gösterilir; yok etme × işareti Unity metnidir.
- Düşmandan yere saçılan altın ve XP parçacıkları için iki ayrı 2D sembol. Her oyuncunun ekranında yerel olarak kameraya dönük görünürler.

Çizimleri birleşik ekran görüntüsü yerine **arka plan, kart, çerçeve, buton ve sembol olarak ayrı**, şeffaf arka planlı PNG dosyaları halinde teslim edin. Dinamik yazı ve sayıları PNG içine işlemeyin. Mevcut `Context/CONTRACTS.md` içindeki `C-ASSETS` kuralıyla uyumlu biçimde çizimler insan ekip üyesi tarafından hazırlanır; AI agent'ı bunları üretmez veya dışarıdan indirmez.

## Unity'nin oluşturacağı HUD ve ekran öğeleri

- Alt ortada geniş kırmızı oyuncu can barı. Solunda seviye sayısı, altında ince XP barı. Can barının üstünde boşluk bırakılarak iki yarı saydam kısa çizgili dash göstergesi; dolumları Unity animasyonu. Can barının hemen üstünde eklenti, buff ve geçici efektlerin küçük sembolleri; ayrı buff ikonu çizilmez, kaynak eşya/yetenek sembolü kullanılır. Kaynağın sembolü henüz yoksa geçici metin/yer tutucu kullanılır.
- Sol altta mavi, dairesel mana barı. Sağ altta yarı saydam iki yetenek halkası; üzerlerinde beyaz Q/E harfi ve cooldown/dolum durumu. Başlangıçta yeteneğe özel ikon çizimi gerekmez. Ekran ortasında standart Unity nişangâhı. Elde tutulan silah HUD'da ayrıca görünmez. Altın miktarı yalnız shop'ta görünür.
- Üst ortada dalga numarası ve hazırlık sayacı; dalga başında kısa süreli `WAVE 5` metni. Kalan düşman sayısı görünmez. Boss'un üzerinde yalnız floating can barı; boss adı ve normal/elite düşman can barı yok.
- Sağda en çok üç takım arkadaşının adı, 3D karakter renderı ve can barı. Can bitince bar boş/gri olur; ayrıca durum yazısı olmaz.
- Silah pickup ve revive için basit F metni/ilerleme barı. Oyuncu yere düşünce üstte `YOU FELL`, kenarlarda görüşü engellemeyen hafif kararma. Oyuncu hasar alınca kısa kırmızı kenar efekti. Düşmana vurunca kısa kırmızı renk değişimi; hasar sayısı yok. Level atlayınca kısa `LEVEL UP` yazısı.
- Maç sonu ve maç sonrası bütün ekranlar, kalıcı gelişim dahil, basit Unity panelleri. Oyun içi oda kodu ve Kopyala paneli de basit Unity paneli. Şimdilik Esc menüsü yok.
- Yükleme ekranı: oyun haritasının 3D sahnesinden alınmış tek sabit kare. Gerçek yükleme aşamalarına göre sırayla `Yükleniyor`, `Ormandan geçiliyor`, `Yol kaybedildi`, `Canavarlar göründü`, `Hayatta kalma savaşı başlıyor` gibi kısa metinler. Arka plan için özel UI çizimi gerekmez.

Bu dosya UI görünümüne dair kararları kaydeder. `GAME_DESIGN.md` oyun kurallarının asıl kaynağıdır; saldırı hızı ve projectile speed artık skill point ile yükseltilemez. Çizimler geldiğinde ekran yerleşimi ve metinlerin son halleri Unity içinde okunabilirlik testinde ayarlanır.
