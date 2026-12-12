# Antigravity için Walogamejam devri · 12 Aralık 2026

**Açılacak proje:** `/Users/enesy/Documents/Walogamejam`. Unity **6000.6.12f1**, URP, Netcode for GameObjects ve Relay. Oyun, 1–4 kişilik birinci şahıs dalga hayatta kalma oyunu. Oynanabilir akış `MainMenu → lobi → ForestArena`. Ana döngüde host düşmanları ve isabetleri, oyuncunun kendi istemcisi hareketini yönetir.

**Yerel çalışmayı koru.** Devir anında dal `main`, HEAD `f09feb7a0194e599fca348f527cc38548cd3e862`. Aşağıdaki oturum işleri commit edilmedi. Kullanıcı şimdilik push istemiyor. Yeni klonda veya önceki gün açılmış diğer Unity kopyasında bu değişiklikler bulunmaz. Bu klasördeki izlenmeyen modeller, scriptler, arka plan, font, lisans ve Unity `.meta` dosyaları çalışmanın parçasıdır. Git durumunu okurken hem `git diff` hem `git status --short --branch` kullan. URP global ayar dosyasındaki fark önceden vardı. `EnemyProjectile.mat` ve `TurretBroken.mat` renk alanlarında küçük sayısal farklar var; bunları bağımsız bir tasarım kararı sayma.

## İlk kontrol için son oyuncu bildirimi

Düşmanlar ağaçlara giriyor, oyuncunun ulaşamadığı alana çıkıyor ve ateşe devam ediyordu. Yerel düzeltme [WaveDirector](../../Assets/_Game/Enemies/WaveDirector.cs) içinde doğma ve hareket için ortak gövde kontrolü yapıyor. [ArenaBoundary](../../Assets/_Game/Environment/ArenaBoundary.cs) merkez ve yarıçapı oyuncuyla paylaştırıyor. Üç ağaç FBX’inin importer ayarında collider açık. [EnemyBase](../../Assets/_Game/Enemies/EnemyBase.cs) engel karşısında yana adım deniyor; elitte düz hücum engelde kesiliyor. [RangedEnemy](../../Assets/_Game/Enemies/RangedEnemy.cs) atış anında görüşü yeniden kontrol ediyor. Mermi adımında önce çevre engeli sınanıyor.

**Kanıt ve sınırı:** İzole solo Unity oturumunda dalga başladı. Dışarıdaki konum talebi içeri alındı. Gerçek ağaç modeli test için arena içine taşındığında gövdeyle çakışan doğma noktası, ağacı tek adımda geçme ve merminin ağaçtan geçmesi engellendi. Bu, her orijinal ağaç yerleşiminde düşmanın yol bulabildiğini göstermiyor. Yana adım yerel bir kaçınma davranışı; tam rota planlaması yok.

**Önerilen devam:** Mevcut sahne yerleşiminde önce solo maç aç. Sınırda bir menzilli düşmana yaklaşarak geri çekilmesini izle; atış uyarısı başladıktan sonra ağacın arkasına geç. Ardından elitin hücumunu ağaca yönlendir. Oyuncu ve düşmanların dar ağaç aralarında kalıp kalmadığını gözle. Aynı senaryoyu host ve ikinci istemciyle tekrarla. Kullanıcı yeni bir iş seçerse onu önceliklendir.

## Korunacak kararlar ve uygulama yerleri

| Alan | Yerel davranış ve kaynak |
| --- | --- |
| Hareket | Her yöne otomatik 9 m/sn koşu. Varsayılan tek zıplama. Ctrl dash yerde, iki haklı; temel dolum hak başına 5 sn. Çift zıplama yalnız **Hava Adımı** ile gelir. 500 altınlık gümüş çekilişte tek kopya, −8 azami mana. [Hareket](../../Assets/_Game/Player/PlayerMovement.cs) · [Kart kataloğu](../../Assets/_Game/Economy/AugmentCatalog.cs) |
| Knight | Broadsword modelinde katana hissi: sol kesiş → sağ kesiş → ileri saplama. Sunucunun kabul ettiği normal saldırılar sırayı ilerletir. E araya girebilir. [Saldırı](../../Assets/_Game/Combat/KnightCombat.cs) · [Pozlar](../../Assets/_Game/Weapons/BroadswordMotion.cs) |
| Karakterler | Oyuncu ile yakın dövüşçü, menzilli ve elit için düşük poligonlu modeller var. Hareketten türetilen uzuv animasyonu ek ağ mesajı gerektirmiyor. Oyuncu kendi bedenini normalde gölge olarak, eldiveni silahında görüyor. [Görseller ve animasyonlar](../../Assets/_Game/Art/) · [Oyuncu prefabı](../../Assets/_Game/Player/Player.prefab) |
| Menü | Solda ana menü, arkada proje için üretilmiş ForestDusk orman görseli. Cinzel fontu ve OFL lisansı aynı dizinde. Maç oluştur ekranında eski Relay yanıtı güncel bölge listesini ezemiyor. [Menü dosyaları](../../Assets/_Game/UI/MainMenu/) |
| Taret ve banka | Oyuncu nesnesi yerleştirme sırasında kaldırıldığında bekleyen alım iptal edilip banka payı iade ediliyor; taşınan taret serbest kalıyor. [TurretPlacer](../../Assets/_Game/Turrets/TurretPlacer.cs) |
| Müzik | Kullanıcı hızlı hareketi metal müzik temposuna göre istedi. Bu oturumda müzik entegrasyonu yapılmadı. |

## Test durumu ve çalışma kaynakları

- Solo Play Mode kayıtlarında menüden ilk dalgaya geçiş, koşu hızı, kart seçimi ve atılması, ikinci zıplamanın inişte yenilenmesi, üçüncü zıplamanın engellenmesi, Knight vuruş sırası ve görünür eldiven kontrol edildi. Ana ekran 1280×720 Game View’da incelendi. Bölge listesi testi kontrollü ve ters sıralı yanıtlar kullandı. Taret testi oyuncu nesnesinin kaldırılmasını kullandı. Bu kontroller geçici bir proje kopyasında çalıştı; tekrar çalıştırılabilir bir test paketi repoya eklenmedi.
- Bu birleşik yerel sürüm için iki gerçek istemcide Relay, bağlantı kesilmesi, uzaktaki saldırı animasyonu ve güncel Windows build açık. Önceki build ve eski Relay kayıtları başka sürümlere ait.
- Bu checkout’ta 23 Git LFS varlığı yerel dosya olarak mevcut. Başka ortamda kurulum gerekirse [Unity kurulum notunu](../UNITY_CODEX_SETUP.md) izle. `plane.fbx` yalnız bir LFS işaretçisi olarak kalırsa arena zemini yüklenmez.
- [Repo kuralları](../../AGENTS.md), [context dizini](../INDEX.md), [son yerel işlerin REVIEW kayıtları](../TASKS.md), [oyun tasarımı](../GAME_DESIGN.md) ve [sistem sözleşmeleri](../CONTRACTS.md) devam için kaynaklardır. [Mevcut durum](../CURRENT_STATE.md) commit tabanındaki oyunu anlatır; buradaki yerel değişiklikleri ayrıca hesaba kat. Kişisel Second Brain kayıtları ve ilgisiz projeler bu devrin dışında tutuldu.
