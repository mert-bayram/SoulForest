# Oyun tasarımı

2026-12-09: Kullanıcı tarafından kesinleştirilen hedef tasarım. Bütün mekanikler PLANNED; gameplay henüz uygulanmış veya doğrulanmış değildir. Açık sorular onaylı karar değildir. Kapsam ve uygulama sırası [ROADMAP.md](ROADMAP.md), aktif yetenekler ve yer tutucular [CONTENT_CATALOG.md](CONTENT_CATALOG.md) içindedir.

## Konsept

| Alan | Karar |
| --- | --- |
| Tema | Yan Etki |
| Yan görevler | Co-op ve incremental |
| Tür | First person, dalga tabanlı co-op hayatta kalma, maçlar arası kalıcı ilerleme |
| Platform / motor | Windows indirilebilir oyun; Unity 6000.6.12f1, URP |
| Multiplayer | Listen server; Unity Netcode for GameObjects (NGO) + Relay |
| Oyuncu | 1–4; multiplayer lobisi her zaman 4 kapasiteli |
| Amaç | Kendini ve takımı hayatta tutup daha yüksek dalgalara ulaşmak; savunulacak merkez yok |
| Bitiş | Sonsuz dalga, nihai zafer yok. Tüm bağlı oyuncular yerdeyse yenilgi; solo can sıfırda biter. Teslim olma veya herkesin ayrılması da maçı bitirir |
| Oyun adı | TBD |
| Takvim | Toplam 3 gün; yarına vertical slice, kalan sürede genişleme; yetişmeyen özelliklerde scope düşürülebilir |

Tema: silah, eklenti ve karakterlerin aktif/pasif özellikleri pozitif etki ile negatif etkiyi birlikte taşır. Henüz tasarlanmamış içerik de bu kurala uymalıdır. Eklenti yok etme, çakışan yan etkilerden kurtulma yoludur. Kalıcı ilerleme ile tekrar oynandıkça ulaşılabilir maksimum dalga artması hedeflenir.

Akış: ana menü (Oyna) → tek oyunculu doğrudan maç veya çok oyunculu lobi/karakter/kalıcı gelişim → hazır → harita yükleme → wave → ödül/level → hazırlık/shop → sonraki wave → sonuç/kalıcı XP → aynı lobi.

## Arena, düşmanlar ve dalgalar

- Gece, dolunay, sık ve karanlık ağaçlarla çevrili açıklık. Oyuncular yalnız açıklıkta hareket eder; düşmanlar karanlık çevreden gelir.
- Çevrede sabit spawn noktaları rastgele seçilir; oyuncuya yakın noktalar dışlanmaz.
- Her dalganın toplam düşman sayısı ve türü önceden belirlenir. Küçük gruplar hâlinde aralıklı spawn; tablolar ve aralıklar TBD.
- Normal tür örnekleri zombi, iskelet, canlı mantar. Yakın dövüş ve menzilli türler var. Elite'ler ayrı türlerdir; normal düşmanın güçlendirilmiş kopyaları değildir. Elite tür sayısı sınırlandırılmadı. Bütün düşman türleri `EnemyBase`'den türer ve host otoritelidir (uygulandı 2026-12-13).
- **Uçan Göz** (normal tür, uygulandı 2026-12-13): yerden ~3,5 m yüksekte uçar, hedef oyuncunun çevresinde hafif sinüs salınımıyla süzülür. Aralıklarla hedefe kilitlenir: kısa titreme ve kırmızı parlama; aynı anda gözden çarpacağı noktaya ince kırmızı çizgi ve yerde kırmızı daire. Ardından çok hızlı dalar, hedef noktadan biraz ileri gidip yavaşlar, tekrar süzülmeye döner. 2–3 dalış, sonra dinlenme. Görüntü el çizimi 2D sprite (ön / yan / arka; billboard değil): gövde hep hedefine bakar, her istemci kendi kamerasına göre sprite seçer (açı < 45° ön, 45–135° yan ve gerekirse aynalanır, > 135° arka); dalışta hafif uzama. Yalnız dalışta yakın dövüş menziline iner. Dalga 1'den itibaren havuzda; ilk dalgalarda 1–2, sonra normal düşmanların en çok %30'u (Inspector).
- **Süvari Hayalet** (elite, eski kafa atan elite'in yerine; uygulandı 2026-12-13): yerden ~0,5 m yukarıda süzülen koyu, yarı saydam küp atlı (gövde, mızrak, kalkan). Ani dönüş yok: hızlanma/yavaşlama yumuşak, dönüşler ~7 m yarıçaplı yaylar, dönerken ~15° yatar, hafifçe salınır. Oyuncuya dönünce kilitlenir: hayaletten hücum yönünde hücum menzili kadar ince kırmızı çizgi önce yanıp söner, sonra kalınlaşıp beyaza döner (~0,8 sn). Sonra çizgi boyunca çok hızlı hücum eder; yolundaki oyunculara hasar verir ve onları ileri-yana iter. Iskalasa da durmaz, çizgi sonuna gider, yavaşlayıp geniş U dönüşüyle geri gelir ve yeniden kilitlenir. Duvar/engel/arena kenarı önüne gelirse dönüşe erken başlar, içinden geçmez. Oyuncular onun (ve Uçan Göz'ün) içinden geçebilir, hücum oyuncuyu sürüklemez. Dalga 4'ten itibaren dalga başına az sayıda (Inspector); ölünce rastgele class'ın başlangıç silahını düşürür.
- Her 5. dalga (5, 10, 15…) boss dalgasıdır ve yalnız boss gelir (normal, menzilli ve elite yok; uygulandı 2026-12-13). Boss ölünce dalga anında biter: sahnede kalan düşmanlar ganimetsiz ölür, düşman mermileri silinir, yerdeki bütün altın ve ruhlar (XP) beklemeden toplanır (dağıtım normal kural: bağlı oyunculara eşit bölünür, küreler görsel olarak öldürene uçar), herkesin ekranında kısa “BOSS YENİLDİ” bildirimi çıkar ve hazırlık evresi başlar.
- Tam içerik hedefi 3 boss: 5/10/15, 20'de ilk boss tekrar; sıra güç artışı korunarak sonsuza döner. Slice'ta yalnız bir boss.
- Oyuncu sayısı arttıkça normal düşman sayısı, elite sayısı ve boss canı artar; katsayılar TBD. Oyuncu sayısına bağlı normal/elite can veya hasar artışı kararlaştırılmadı.
- Wave ilerlemesiyle can/hasar yalnız boss dalgalarından sonra artar: 6,11,16… başlangıcında önceki can ×1,20, hasar ×1,10. Birikimli artış. Tür bazlı başlangıç değerleri dengelemede tanımlanır.
- Oyuncu sayısına bağlı zorluk wave boyunca sabit; sonraki wave'de bağlı oyuncu sayısıyla yeniden hesaplanır.
- Düşmanlar birbirinin içinden geçmez (basit itme; boss diğerlerini iter; uçan ve yerdeki düşman birbirini itmez).
- Dalga ölçeklemesi (uygulandı 2026-12-13, Inspector'da WaveDirector): her dalga normal düşman sayısı ×1,15 ve hareket hızı ×1,04 (bileşik; boss dahil). Hareket hızı oyuncunun taban koşu hızının %95'ini geçmez, oyuncu her zaman kaçabilir. Bilerek daha hızlı yapılan türler (ör. ileride Kan Tazısı) kendi tavanlarını `EnemyBase.ownSpeedCap` ile alır. Hücum ve dalış hızları saldırıdır, tavana tabi değildir. Can/hasar çarpanı (boss dalgalarından sonra) ve oyuncu sayısı ölçeklemesi aynen sürer; boss dalgaları yalnız boss'tur.
- Düşmanlar en yakın uygun oyuncu/çalışan turret'i hedefler. Yerdeki oyuncu ve kırık turret hedef değildir. Menzilli AI (geçici, uygulandı): oyuncuyla 8–13 m mesafe korur, görüş varsa uyarıdan sonra yavaş ve görünür mermi atar; dash ile kaçılır, canı yakın dövüşçüden az. Dalga 2'den itibaren normal düşmanların %35'i (Inspector) menzilli.

## Ana menü ve lobi

- Ana menü düzeni (2026-12-13, uygulandı; mezar taşı panel ve taş butonlar): ana ekranda başlık, oyuncu adı kutusu (koyu yarı saydam taş tonu, ince altın kenar), **Oyna**, **Kodeks**, **Ayarlar**, **Çıkış**. Oyna ekranı: karakter seçici (tek oyunculu için, yerelde hatırlanır), **Tek oyunculu** (lobi sayfası açmadan maçı doğrudan başlatır), **Çok oyunculu**, **Kalıcı gelişim**, Geri. Çok oyunculu ekranı: **Maç oluştur** (özel oda/bölge ve lobi akışı), **Maça gir**, Geri. Maça gir ekranı: üstte kodla giriş (kod kutusu + Katıl), altında açık maçlar listesi (her satırda host adı, oyuncu sayısı x/4, Katıl; bir Yenile butonu; boşsa “Açık maç yok”), Geri. Her alt ekranda ESC bir üst ekrana döner (tuş atama beklerken ESC yalnız atamayı iptal eder).
- Nickname ana menüde lobiye girmeden belirlenir, yerelde kaydedilir ve sonraki açılışta doldurulur.
- Host Public/Private seçer. İkisine de kodla katılım. Maça gir: kod girişi + Public listesi; Private listelenmez.
- Public lobi maçta listede “Oynanıyor” görünür; yeni katılım kapalı. Maç sonunda “Lobide”, boş slotlara yeni oyuncu alınır.
- Ayarları yalnız host değiştirir. Wave arası varsayılan 60 sn, min 10, max 120, adım 5 sn. Dost ateşi varsayılan kapalı, lobiden açılır.
- Aynı karakteri birden fazla oyuncu seçebilir. Hazır oyuncuda karakter değiştirme ve kalıcı geliştirme menüsü kilitli/sönük. Host hazırken ayarlar da kilitli.
- Hazır olmayan host ayar değiştirince diğerlerinin hazır durumları korunur.
- Herkes hazır → 3 sn geri sayım. Biri hazır durumunu kaldırırsa iptal.
- İlk wave herkesin haritayı yerelde yüklemesi ve bağlantısının hazır olması doğrulanınca başlar; ek hazırlık yok. Yükleme sırasında kopan 30 sn beklenir, dönmezse kalanlarla başlar. Bağlı ama yavaş yüklenen oyuncuya timeout henüz kararlaştırılmadı.
- Kick lobide host tarafından. Maçta oylamayla kick (2026-12-11, kullanıcı kararı): Tab listesinden herhangi bir oyuncu başlatır, başlatan evet sayılır; hedef hariç bağlı oyuncuların çoğunluğu 30 sn içinde evet derse hedef oturumdan atılır, menüde “Oylamayla atıldın” görür. Host oyla atılamaz. Aynı anda tek oylama; diğerleri varsayılan Y evet / N hayır (tuş ayarlarından değişebilir; ekran güncel tuşu yazar). Ban yok, kick edilen tekrar katılabilir.
- Host lobiden/maçtan ayrılınca bağlı kalanlar arasında lobide en uzun süredir bulunan devralır. Maçta geçiş boyunca duraklama, sonra durum korunarak devam.
- Sonuç ekranını herkes bağımsız geçer. Lobidekiler sonuç ekranındaki oyuncunun slotunda “Oyuncu bekleniyor” görür.
- Lobiye dönüşte karakter ve ayarlar korunur; herkesin hazır durumu sıfırlanır.

## Class, karakter ve kontroller

Tam hedef her class'ta 3 karakter. Aynı class içindekilerin stat, pasif, aktif ve görünüşleri farklı; animasyonları ortak. İsimler yer tutucudur.

| Class | Geçici karakterler | Silahlar | İlk karakter silahı |
| --- | --- | --- | --- |
| Knight | Garen, Dante, Gus | Doublesword, katana, scythe | Doublesword (kodda `WeaponKind.Broadsword`; Katana dükkândan satın alınır ve geliştirilir) |
| Archer | Ishida, Ashe, Mia | Longbow, shortbow, crossbow | Shortbow |
| Mage | Gandalf, Harry Potter, Bilgecan Dede | Asa, büyü kitabı, wand/değnek | Wand |

Knight’ın başlangıç silahı **Doublesword** (`WeaponKind.Broadsword`, Mert’in modeli) ve dükkândan satın alınıp 1→5 geliştirilebilen silahı **Katana** (`WeaponKind.Katana`) normal saldırıda sola kesiş, sağa kesiş ve ileri saplama olarak döner. Doublesword’un E’si üçüncü şahıs (third-person) kamerada etrafına 360° dönerek çoklu hasar veren döner saldırıdır (dönerken hareket serbesttir). Katana’nın E’si şarjlı (veya hızlı basışta doğrudan) kılıcı sağa yatırıp bir anda sola hafif çapraz aşağı doğru keser ve darbe anında zemini izleyen geniş bir kesik dalgası gönderir; dalga değdiği düşmanlara hasar verir, ağaç/duvar gibi engellerde durur. E vuruşları normal saldırı sırasını ilerletmez.

Her karakterin sabit başlangıç silahı vardır; diğer eşlemeler TBD. Her silah aktif/pasif, her karakter özel aktif/pasif taşır. [İçerik kataloğu](CONTENT_CATALOG.md).

| Kontrol | Davranış |
| --- | --- |
| Sol tık | Normal saldırı; mana tüketmez |
| Sağ tık Knight | İşlevsiz; blok yok |
| Sağ tık Archer | Klasik nişan: hareket hızı ve fare hassasiyeti azalır; yakınlaşma geçici ×1,3 (hareket/hassasiyet ×0,5, Inspector). Shortbow ve Archer Q/E uygulandı (claude/archer); yetenek gücü Archer Q/E süresini uzatır (geçici) |
| Sağ tık Mage | Silaha bağlı alternatif saldırı; mana tüketir |
| Q / E | Karakter / silah aktifi; ikisi de mana tüketir |
| WASD / Space | Her yöne otomatik koşu (9 m/sn) / zıplama |
| Shift | Çömel / kayma (zıplayıp inişte çömelerek Krunker tarzı bunny/slidehop ile hızlanma, azami ~20 m/sn) |
| Ctrl | Dash |
| F | Bakılan silahı alma; basılı tutarak revive/turret tamiri |
| G | Silah bırakma |
| B / Tab | Shop / Tab basılı: sağda oyuncu listesi (isim, ping, ayakta/yerde, kick oyu), solda stat paneli (sonra); açıkken imleç serbest |
| H | Wave arası hazırlıkta “Hazırım” aç-kapat |
| R | Wave arasında bakılan turret'i taşıma |
| Sol tık / Esc (yerleştirme) | Yerleştir / iptal |
| Y / N | Kick oylamasında evet / hayır |

Tablodaki tuşlar varsayılandır. Ana menüdeki “Tuş ayarları” ekranından klavye/fare tuşları değiştirilebilir (fareyle bakış sabit); ayarlar yalnız o bilgisayarda saklanır, “Varsayılana dön” ile sıfırlanır. Oyun içi ipuçları güncel tuşu gösterir.

- Normalde tek zıplama vardır. Hava Adımı eklentisi havada bir ek zıplama verir; inişte yenilenir. Tek kopyadır, bedeli −8 azami manadır.
- Bunny / slidehop: Zıplayıp inişte `Shift` ile çömelerek kaymaya geçildiğinde yatay hız artar (+2,8 m/sn, azami 20 m/sn); kaymadan tekrar zıplayarak momentum korunur ve zincirlenebilir. Normal koşuya dönünce hız yumuşakça 9 m/sn tabanına iner.
- Düşman taban hızları oyuncunun 9 m/sn taban hızının altındadır (yakın 7,8, menzilli 7,2, Uçan Göz 6,5, Süvari Hayalet 7,4, boss 6,8 m/sn); dalga başına +%4, tavan oyuncu taban koşusunun %95'i (8,55 m/sn) — sürekli hareket baskısı korur, kaçış her zaman mümkündür.
- Dash: 2 hak; sırayla her 5 sn bir hak dolar. Hareket yönüne, hareketsizken bakışın yatay yönüne. Sağa/sola/geriye mümkün; yalnız yerde, yatay. Havada ve dikey dash yok.
- Dash boyunca dost ateşi dâhil tüm hasarlara bağışıklık. Dash sırasında saldırı/yetenek kullanımı açık.
- Mana otomatik yenilenir; mana regen skill point ile yükseltilemez. Bedeller/hız TBD. Archer cephanesi sınırsız.
- Oyuncu kendi saldırılarından hasar almaz. Dost ateşi açıksa arkadaş yere düşürülebilir. Turretler oyunculara hasar vermez ve oyuncu saldırılarından hasar almaz.
- Can regen hasar alırken sürer, yerde durur.
- Q/E UI ikonları hazır durumunu ve kalan cooldown saniyesini gösterir. Genel cooldown başlangıcı açık; Archer Q zamanlaması kesin.

## Silahlar ve özel drop'lar

- Elde tek silah taşınır; yalnız kendi class'ının silahı kullanılır. Oyuncunun ayrıca **sahip olunan silahları** vardır (2026-12-12): başlangıç silahı ve lobide seçilen silah baştan sahip olunur; dükkândan alınan veya yerden (F) alınan silah sahip olunanlara eklenir ve kuşanılır, eldeki silah elden çıkmaz. Sahip olunan silah dükkânın Silahlar sekmesinde kartına tıklanarak kuşanılır. G ile bırakılan silah artık sahip olunmaz (alan oyuncunun olur).
- Silahsız normal saldırı yok. Silaha bağımlı Q kullanılamaz; bağımsız Q kullanılabilir.
- Yerde silah fizik simülasyonlu pickup olur; F ile alınınca pickup havuza döner, elde silah gösterimi spawn olur. Silah kimliği/durumu korunmalıdır; teknik pooling uygulanmadı.
- Yere düşen silah maç boyu kalır. E cooldown'ı silah üzerinde korunur, yerde de akar; bırak/al sıfırlamaz.
- Silah yalnız elite'den düşer. Silah dışı itemler daha sonra seçilecek bazı düşmanlardan. Oran/tablo TBD.
- Düşman itemleri otomatik shop pasifi değildir; özgün mekanikler taşıyabilir. Örnek mantar: elde tutma, yeme, arkadaşa forcefeed. Ayrıntıları sonraya bırakıldı; tek silah kuralıyla taşıma ilişkisi açık.

## Ödül ve stat gelişimi

- Her düşman altın/XP düşürür; görsel olarak saçılır, yaklaşan oyuncuya uçar. Yerdeki oyuncu da toplar.
- Öldüren/toplayan fark etmez: bağlı oyunculara eşit bölünür, sonra kişinin multiplier'ı kendi payına uygulanır. Yerdekiler pay alır, kopanlar almaz. 100/4 = 25; ×1,20 bonuslu 30 alır, diğerlerinin payı değişmez.
- Tamamlanan dalganın kişi başı temel altını 500 + 100 × (dalga − 1). Ekip bütçesi dalga başındaki oyuncu sayısıyla çarpılır ve düşmanlardan düşer. Boss dalgasında bütün altını boss taşır. İlk beş dalga kişisel çarpan öncesi sırasıyla 500, 600, 700, 800 ve 900 altın verir.
- Wave sonunda yerde kalan altın/XP otomatik toplanır ve eşit bölünür; küreler görsel olarak onları düşüren düşmanı öldüren oyuncuya (ayrıldıysa en yakın oyuncuya) uçar. Yuvarlama/bonus birleştirme TBD.
- Wave sonunda kazanılan level sayısı hesaplanır; her level 1 skill point. Harcanmayan puan maç içinde birikir.
- Sol panelde küçük oklarla yalnız max health, health regen, armor, mana, strength ve ability power geliştirilir. Attack speed ve projectile speed level/skill point ile geliştirilemez; başka kaynaklardan değişip değişmeyeceği ayrıca belirlenecek. Değer/formüller TBD.
- Harcama yalnız wave arasında. Yükseltme sayısı sınırsız.
- Her statın maliyeti ayrı ilerler: 1,1,1 → 2,2,2,2 → 3,3,3,3,3 → 4,4,4,4,4,4 → …; n maliyeti n+2 yükseltme boyunca.
- Uygulanan geçici değerler (2026-12-11, claude/dusman-dalga, `PlayerProgression` Inspector'ında): level L→L+1 için 50 + 25×(L−1) XP (maç içi toplam XP'den hesaplanır; level atlayınca “LEVEL UP” yazısı). Yükseltme başına max can +15, can yenileme +0,5/sn (yerdeyken durur), zırh +5 (alınan hasar × 100/(100+zırh)), mana +15, güç normal saldırı hasarı +%10, ability power yetenek hasarı +%10. Q (kalkan) hasar vermediği için ability power şimdilik yalnız E'ye etki eder. Panel Tab ekranının solunda.

## Hazırlık, dükkân, Şeytanın Gözü, banka

Dükkân 2026-12-12'de roguelike tarzında yeniden yapıldı (uygulandı, `PreparationShop`).

- Hazırlıkta “Hazırım” (H): bağlı tüm oyuncular (ayakta ve yerdeki) hazırsa kalan süre atlanır, sonraki wave başlar. Ekranın üstünde “Hazır: 2/3”. Her yeni wave başında sıfırlanır.
- Dükkân hazırlık evresinde B ile açılır. Arka plan tek parça tahta (wood2). Üç sabit buton: sol üst **Silahlar** (varsayılan sekme, açar/kapatır), sol alt **Banka** (tahtanın üstünde banka paneli açar/kapatır), sağ alt **Şeytanın Gözü** (button.png; tekrar tıklayınca kapanır ve Silahlar'a döner). Silahlar ve Şeytanın Gözü aynı anda açık olmaz; Banka ikisinin üstünde açılabilir. Başlıkta kişisel altın ve banka bakiyesi.
- **Silahlar:** üstte oyuncunun sınıfına ait 3 silah kartı (Knight: Doublesword, Katana, Yakında; Mage: Starwand, Stargrimoire, Asa; Archer: Shortbow, Yakında, Yakında). Kartta ikon/ad ve fiyat; sahip olunan silahta “Mevcut”, eldekinde “Kuşanıldı” ve vurgulu çerçeve. Satın alınca sahip olunanlara eklenir ve kuşanılır; sahip olunan karta tıklamak kuşandırır. Fiyat: 2. silah 400, 3. silah 600 altın (geçici). Sahip olunan her silahın altında yükseltme: Sv.1 → Sv.5, sonraki seviyenin fiyatı ve kısa etkisi. Her seviye eldeki silahın normal saldırı hasarına +%20, E hasarına (Doublesword kasırgası, Katana darbe ve dalgası) +%25 verir; Katana dalgası ayrıca +0,8 m menzil, +0,25 m genişlik alır. Yükseltme fiyatları 350/550/800/1100. Seviyeler silah türü başına saklanır. Bütün değerler geçici dengedir, Inspector'dan ayarlanır (`KnightCombat`, “Shop weapons”). Silah ve yükseltme fiyatlarına Demirci Borcu (+%50 silah fiyatları) etki eder. Kartların altında sınıftan bağımsız **Taret** kartı.
- **Şeytanın Gözü (slot makinesi):** (oyuncuya görünen ad, 2026-12-13'te verildi; kodda `Gamble`: `Tab.Gamble`, `PlayerWallet.Gamble.cs`, ses slotları `Slot*`) nadirlik yok; makaraları döndürmek ücretlidir. Sağ alttaki kırmızı göz butonuna (button.png) basmak 3 makarayı döndürür ve dalga başına bir kez ödenir: 1. dalga sonrası 150 altın, her dalga +%20, yuvarlanır (150, 180, 216, 259, 311…; `PlayerWallet` Inspector'ında `gambleBasePrice`, `gamblePriceGrowth`). Kişisel altın yetmezse fark bankadan alınır. Fiyat, butonun hemen altında yaklaşık −12° eğik altın etikette altın ikonuyla yazar; o dalga ödendiyse etiket sönük “Ödendi” yazar; altın (banka dahil) yetmezse fiyat kırmızıdır ve buton çalışmaz. Ödeme host otoriteli. Aynı dalgada butona tekrar basmak ödeme istemez, sonuçları gösterir; açıkken basmak kapatır ve Silahlar'a döner. Ödeme sonrası host 3 kartı tek havuzdan (sınıfa uygun bütün eklentiler; sahip olunan tek kopyalık kartlar hariç; slotlarda aynı kart iki kez yok) şansla çeker; yan yana 3 dikey makara, her birinin solunda parşömen kart. Makaralar kategori ikonlarıyla döner ve soldan sağa yavaşlayıp durur (yaklaşık 2 sn); duran makaranın kartında artı/eksi satırları görünür. Oyuncu istediği slotun kartına tıklayıp alır; almak zorunlu değildir, alınan slot “Alındı” olarak kilitlenir (dalga başına en çok 3 eklenti). Her slotun altında dalga başına 1 bedava yenileme (reroll) hakkı vardır; yalnız o makarayı yeniden döndürür, alınmış slotta kullanılamaz. Sonuçlar hazırlık boyunca saklanır (sekme kapanıp açılınca aynı kalır). Dalga başlayınca alınmayanlar silinir, sonraki hazırlıkta yeniden döner ve haklar yenilenir. Sonuçlar ve yenileme host otoriteli, her oyuncuya ayrı. Sesler: makara dönüşü, durma, alma, yenileme (`SoundId.SlotSpin/SlotStop/SlotTake/SlotReroll`, klipler boş).
- Eklentiler maç boyunca birikir; tek kopyalık kartlar (Hava Adımı, Sessiz Yemin) dışındaki kartlar tekrar düşebilir ve stacklenir. Eklentiler satılamaz ve yok edilemez. Liste ve değerler CONTENT_CATALOG.md “Eklentiler”.
- Eski dükkân eşyaları (Kızıl Diken, Ay Taşı, Kabuk Tılsımı) artık Şeytanın Gözü havuzunda birer artı/eksi çifti olarak düşer; ayrı eşya satın alma yoktur.
- Yan Etki eklentileri: her kart artı ve eksiyi birlikte taşır; bir kartta birden fazla etki olabilir. Sınıfa özel kartlar (yakın dövüş → Knight, mermi → Archer/Mage, büyü → Mage) yalnız uygun sınıfın çekilişinde çıkar. Takımı etkileyen [T] kartlar (düşman canı/sayısı, ek elite, sonraki dalga) bütün oyuncuların dalgasını etkiler, kopyalar birikir. Anlık kartlar (altın, level, takım altını, sonraki dalga) alınınca bir kez uygulanır ve geri alınmaz. Iskalama (“ISKA”), kaçınma (“KAÇINDI”), can çalma ve vuruş başı hasar bütün silahlarda host'ta çalışır. Mana yetmezse yetenek bedelini candan ödeme (Kan Büyüsü) canı 1'in altına indirmez. Mezar Soyucu ile kendi öldürdüğün normal düşmandan kendi sınıfının silahı düşebilir (taban şans Inspector'da). Ruh Değişimi dalga sırasında rastgele ayakta takım arkadaşıyla yer değiştirir; solo oyunda bunun yerine −%15 altın.
- Otomatik yetenek ve ok eklentileri: Gök Öfkesi (yıldırım), Ateş Halesi (dönen ateş topları), Ok Fırtınası (360° ok), Yıldız Lütfu (gökten yıldız), Rüzgâr Çemberi (savuran kasırga); ok eklentileri patlayan, seken, delen, ikili ok. Otomatik yetenekler yalnız aktif dalgada ve ayaktayken çalışır. Yıldırım %15 ihtimalle sahibinin yanına düşer ve onu asla öldürmez. Ok eklentileri Archer okları ile Ok Fırtınası oklarını etkiler; yalnız Archer'ın ya da Ok Fırtınası sahibinin çekilişinde çıkar. Değerler `AugmentFx` asset'inde.
- **Banka:** ortak bankada herkes yatırma/çekme yetkili (+50/+100/+500/Tümü), yalnız wave arasında, dükkânın Banka paneli üzerinden. Satın alma kişisel altınla; kişisel altın yetmezse düğme “bankadan N” gösterir ve eksik kısım alım anında otomatik bankadan çekilir; ikisi birlikte yetmezse eksik miktar yazar. Banka maç başında (dalga 1) sıfırlanır; 30 sn kopma aktarımı henüz yok.
- Herkes hazırsa wave arası süre atlanır. Dükkân/stat panelinde imleç serbest, hareket/kamera kontrolü durur; maç sürer. Wave başında paneller kapanır.

## Turret — uygulandı (main, test bekliyor)

- Sabit dükkân ürünü (Silahlar sekmesinde silah kartlarının altı), sınırsız satın alma/yerleştirme. Fiyat/statlar TBD; geçici değerler Turret prefab'ında (300 altın, 150 can, 3/sn regen, 14 m menzil, 0,6 sn'de 12 hasar). Bedel bankadan da tamamlanabilir; iptalde kişisel ve banka payı ayrı iade edilir. Kendi statlarıyla çalışır, oyuncu statlarından bonus almaz. Sınırsız cephane; menzilde en yakın düşmana otomatik ateş.
- Herkes tüm turretlerde tamir/taşıma yetkili. Satın alan kimliği hasar istatistiği için korunur.
- Satın alım önizleme açar; açıklıkta düz/uygun zemine yerleştirme. Üst üste turret olmaz. Esc/wave başlangıcı iptal eder, bedel iade edilir.
- Çalışan veya kırık hiçbir turret geçiş engelleyen collision taşımaz; oyuncu/düşman içinden geçer. Çalışan turret yine hedef alınabilir ve hasar alır. Yerleştirmede üst üste gelme kontrolü ayrı kalır.
- Kırılınca yok olmaz; kırık hâlde kalır ve hedef alınmaz. Ücretsiz tamir her zaman mümkün: 1 kişi 4 sn F.
- Hasar tamiri kesmez. Tuşu bırakma/uzaklaşma ortak ilerlemeyi silmez. Birlikte tamir doğrusal hızlanır (2 kişi 2 sn, 4 kişi 1 sn); tam canla çalışır.
- Çalışan turret sabit health regen'e sahip, hasarda da sürer. Kırıkta regen yok, tamir gerekir.
- Yalnız wave arasında R ile taşıma. Esc/wave başında iptal edilirse eski yer ve önceki can. Başarılı taşımada çalışan turret tam can olur; kırık kırık kalır.

## Down/revive

- 2026-12-11 kullanıcı kararıyla değişti (eski: sürünme). Can sıfırda beden hareket etmez, yerde kalır; düşman hedefi olmaz. Bleedout yok. Saldırı/yetenek yok, altın/XP toplama/pay devam eder; regen durur.
- Oyuncunun kontrolü şeffaf, herkesin gördüğü bir hayalete geçer: yürüyüşten hızlı, noclip serbest uçuş (Space yukarı, Ctrl aşağı); zeminin altına inemez. Hayalet saldıramaz, yetenek kullanamaz. Kaldırılınca kamera bedene döner.
- Sınırsız revive: bedenin yanında 1 kişi F ile 4 sn. Hasar kesmez, yarıda bırakma ilerlemeyi korur. Birden çok kurtarıcı doğrusal hızlandırır.
- %50 maksimum canla kalkar. Wave sonunda yerdekiler otomatik %50 canla kalkar; ayaktakilerin canı aynı kalır.
- Tüm bağlı oyuncular yerdeyse maç biter. Solo can sıfırda doğrudan biter.

## Reconnect ve host devri — slice sonrası

- Yeni katılım yalnız lobide. Kopan veya kendisi çıkan maç sürdükçe dönebilir; ana menüde “Maça Yeniden Bağlan”. Başka maça katılınca önceki dönüş hakkı biter.
- Ayrılan karakter sahneden kalkar; altın (süre kuralı hariç), XP, stat/eşya/can/konum saklanır. Anında, aynı konum ve kayıtlı durumla döner.
- Yerde ayrılan yerde döner; yokluğunda wave tamamlandıysa %50 canla ayakta döner. Turretleri çalışmayı sürdürür.
- Bağlantısızken altın/XP payı yok. Kişisel altın 30 sn saklanır; dönmezse bankaya aktarılır, geç dönüşte kopyalanmaz. 30 sn dönüş hakkının sonu değildir. Başka maça katılırsa bankaya anında aktarılır.
- Host devrinde duraklama; en eski bağlı lobi üyesi yeni host, durum korunur. Relay seçimi tek başına bu özelliğin uygulanması değildir.
- Herkes ayrılırsa maç sonlanır; o ana kadarki istatistikler kalıcı XP kazandırır.
- Oyuncu yokken maç biterse kalıcı XP sonraki bağlantısında sessiz eklenir, sonuç ekranı gösterilmez. Yerel kayıtla offline ödül tesliminin ve tüm host'lar ayrıldığında korunmasının teknik yöntemi açık.

## Teslim olma — slice sonrası

- Herkes başlatabilir; başlatan otomatik evet. Bağlı oyuncuların oybirliği; tek bağlı oyuncu doğrudan bitirir.
- 30 sn; oy vermeyen kabul sayılmaz. Hayır anında başarısız. Oyun sürer.
- Başarısızlıkta ortak 60 sn bekleme. Bağlanma/ayrılmada iptal, bu iptal bekleme başlatmaz.
- Kabulde normal sonuç ekranı ve kazanılan kalıcı XP; lobi korunur.

## Sonuç ve kalıcı ilerleme

- MVP ve kalıcı XP kişisel ayakta kalma süresi + toplam verilen hasarla hesaplanır; ağırlık/formül sonra.
- Süre yalnız aktif wave'de ayakta olunan zaman; hazırlık, down ve bağlantısız süre hariç.
- Hasar gerçek can kaybı kadar: 10 cana 100 vuruş = 10. Turret hasarı satın alana. Friendly fire ayrı sonuç istatistiği, MVP/XP dışında.
- Öldürme sayısına dayalı ilk ödül fikri toplam hasarla değiştirildi. Kill sayısının ayrıca gösterimi/atfı açık.
- Kalıcı XP bütün class'ların katkısıyla ortak kişisel havuzda; kalıcı upgrade tüm class'lara ortak. Yerel bilgisayarda kayıt.
- Örnek upgrade: maç içi XP ve gold kazanımı. XP bonusu maç sonu kalıcı XP'yi artırmaz. Tam liste/maliyet TBD.
- Uygulanan geçici prestij (2026-12-11, incremental bonusu şartı): kalıcı XP = hasar × 0,1 + ayakta saniye × 0,5 (yuvarlanır), her peer kendi satırını yerelde (PlayerPrefs) kaydeder, sonuç ekranında “Kalıcı XP: +N” gösterilir. Ana menü ve lobide “Kalıcı gelişim” sayfası (lobide hazırken kilitli): maç içi altın kazancı +%10, maç içi XP kazancı +%10, başlangıç max can +%5 (kademe başına); her biri 5 kademe, maliyet 100/200/400/700/1100 kalıcı XP. Bonuslar sonraki maçta uygulanır; maç sonunda altın, XP, level, skill point ve statlar sıfırlanır, kalıcı gelişim korunur.
- Class'ın ilk karakteri açık, diğer ikisi o class ile kazanılan toplam maç sonu XP'siyle sırayla açılır. Sayaç harcanabilir XP'den ayrı; harcama açılmayı geciktirmez. Eşikler TBD.
- Maç sonunda altın/banka, silah/item/eklenti/turret ve maç içi stat gelişimi sıfırlanır. Kalıcı gelişim ve karakter açma ilerlemesi korunur.

## Açık kararlar

- Archer Q dışındaki süreli yeteneklerde cooldown kullanımda mı etki bitiminde mi başlar? Son soru yanıtsız; varsayım kabul edilmez.
- Mana bedelleri; Wand E'nin sıfır manada kullanılabilirliği ve genel E mana bedeliyle etkileşimi.
- Karakter/silah pasifleri, Mage sağ tık, kalan aktifler ve eklentilerin gerçek etkileri.
- Başlangıç statları, stat artışları, hasar/armor/regen, XP eğrileri, drop/ödül, turret parametreleri, dükkân silah/yükseltme fiyatları ve Şeytanın Gözü havuzu ağırlıkları.
- Broadsword tek vuruş hedefinin ilerleyen wave ölçeklemesi, alan ve animasyon zamanı; dash süre/mesafe ve saldırı ilişkisi.
- Dalga bitiş ölçütü: tüm planlı düşmanlar spawn olup ölünce bitmesi önerildi, ayrıca yanıtlanmadı.
- Turret can dolduran taşımanın minimum mesafesi; özel düşman itemlerinin kullanım/taşıma ayrıntıları.
- Host snapshot, kalıcı oyuncu kimliği, offline ödül teslimi, tüm bağlantılar kesildiğinde kayıt, başka maça geçiş bildirimi.
- Nihai isim/görsel/ses/asset ve lisanslar; jam kesin teslim saati.

## Mekanik index'i

Bütün satırlar PLANNED. Belgeleme görevi [TASK-20261209-design-context-f6b2](Tasks/TASK-20261209-design-context-f6b2.md); uygulama sahipleri henüz atanmadı.

| ID | Mekanik | Öncelik |
| --- | --- | --- |
| MECH-001 | Windows 1–4 co-op, host/kod, solo | Vertical slice |
| MECH-002 | Arena, wave, 5. wave boss | Vertical slice |
| MECH-003 | Üç başlangıç class'ı, hareket, yan etkili aktifler | Vertical slice |
| MECH-004 | Ödül, level, stat | Vertical slice |
| MECH-005 | Küçük shop/eklenti havuzu, build | Vertical slice |
| MECH-006 | Down/revive, sonuç, bir kalıcı upgrade, tekrar oynama | Vertical slice |
| MECH-007 | Turret | Slice sonrası |
| MECH-008 | Host devri/reconnect/offline ödül | Slice sonrası |
| MECH-009 | Public liste, banka/oylama ve ayrıntılı lobi akışları | Slice sonrası genişleme |
| MECH-010 | Özel drop, karakter açma ve içerik genişlemesi | Slice sonrası |

Kesinleşen tam oyun kuralları burada korunur; slice dışına bırakmak kaldırmak değildir. Ayrıntılı slice alt kapsamı uygulama görevlerinde görünür tutulmalıdır.
