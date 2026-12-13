# Mevcut durum

Bu dosya changelog değildir; tasarımın kayda alınması ile gameplay uygulaması ayrıdır.

| Alan | Durum |
| --- | --- |
| Project phase | VERTICAL_SLICE_IN_PROGRESS |
| Last meaningful update | 2026-12-12: Bütün işler main'de (son commit `2390f47`). Main'de commit edilmemiş: ses altyapısı (boş katalog) ve Ayarlar menüsü |
| Theme | Yan Etki; co-op ve incremental yan görevleri |
| Game concept | Windows 1–4 oyunculu first-person sonsuz dalga hayatta kalma; kalıcı ilerleme |
| Engine | Unity 6000.6.12f1; Universal 3D (URP) |
| Implementation | Ana menü, Relay oturumu, hazır lobisi, FPS hareketi, Knight, Mage ve Archer seçimi, Broadsword, Starwand ve Shortbow saldırıları ve HUD mevcut. Host otoriteli dalga, yakın dövüş düşmanları, hayalet/revive ve maç sonucu entegre edildi. Boss dalgaları, altın/XP, level, stat paneli ve kalıcı gelişim eklendi. Menzilli ve elite düşman, silah alma/bırakma, ortak banka, turret (dükkân ürünü, yerleştirme/tamir/taşıma), Mage silahları Stargrimoire (düşen yıldız) ve Asa, yeni Starwand modeli eklendi. Lobide geçici "Gandalf (Grimoire)" ve "Gandalf (Asa)" seçimleri var. Knight başlangıç silahı Doublesword (Mert’in modeli, oyunda 1,5 m); slidehop, modern HUD, canlı orman menüsü (`f9dfb11`). Oyuncu gövdesi tek bileşende (`PlayerBodyRig`: birinci şahıs el/gölge, dik duruş, down pozu, figür hayalet), lobi istek kuyruğu, güvenli tuş kaydı (`bc31b8d`, `95dd423`), altın/XP sprite'ları (`2390f47`). Vampirik tema 2D asset'leri (ekip çizeri, el çizimi; main'de commit yok): XP yerde ve ikonlarda `souls.png`, kalp/regen/altın kazanı ikonları, ana menü mezar taşı paneli ve taş/altın levha butonlar, dükkânda parşömen ve göz-buton; liste CONTRACTS C-ASSETS "Ekip 2D UI asset'leri". Play Mode ekran görüntüleriyle doğrulandı, build NOT_TESTED. Roguelike dükkân (2026-12-12, main'de commit yok): B ile açılan tek tahta; sol üst Silahlar (sınıf başına 3 silah kartı, sahip olunan silahlar, kuşanma, bütün silahlarda Sv.1→5 yükseltme, taret kartı), sol alt Banka paneli, sağ alt Şeytanın Gözü (3 makaralı slot: döndürmek dalga başına bir kez ücretli (150 altın, +%20/dalga), tek havuz, slot başına alma ve 1 reroll, host otoriteli, dalga başında sıfırlanır). Eski eşya slotları, kilit, Bronz/Gümüş/Altın eklenti satın alma kaldırıldı; eski eşyalar Şeytanın Gözü havuzunda kart oldu; Kodeks eklentileri kategoriye göre. Derleme temiz, 162/162 test (3 yeni dükkân testi dahil), Play Mode ekran görüntüleriyle doğrulandı; gerçek fare tıklaması ve iki istemci NOT_TESTED. 2026-12-13 (main'de commit yok): ana menü Oyna / Çok oyunculu / Maça gir alt ekranları (tek oyunculu lobisiz başlar, açık maç listesi, ESC geri), boss dalgası yalnız boss ve boss ölünce dalga anında biter (“BOSS YENİLDİ”), bütün yazılar MedievalSharp (UI Toolkit + IMGUI; Cinzel silindi). Derleme temiz; testler ve Play Mode ekran görüntüleri TASKS.md'de. 2026-12-13 (main'de commit yok): yeni düşman Uçan Göz (dalga 1'den, el çizimi 3 yönlü sprite, kilitlenip dalış) ve elite Süvari Hayalet (eski atılma elite'inin yerine; dalga 4'ten, çizgi uyarılı hücum, itme, U dönüşü); dalga başına sayı +%15 / hız +%4, hız tavanı oyuncu koşusunun %95'i; mana ikonu; 169/169 test. Ses altyapısı (klipler boş) ve Ayarlar menüsü (ses, hassasiyet, FOV, pencere/çözünürlük, kalite, VSync, tuşlar) yerelde, commit yok. Teslim olma oylaması kodda yok (NOT_IMPLEMENTED; `076e451` başlığına rağmen). Silah modelleri `Assets/_Game/Weapons/Models` altında. |
| Infrastructure | Public Walogamejam deposu, Unity dosyaları ve Git LFS kuralları mevcut |
| Automated checks | Repoda otomatik test ve CI akışı yok; mevcut doğrulamalar yerel ve elle çalıştırıldı |
| Network choice | NGO 2.14.0 + Multiplayer Services 2.4.1 (Relay), Multiplayer Play Mode 3.0.0 kurulu |
| Current playable state | MainMenu → lobi → ForestArena. Solo: dalga, düşmana isabet, yenilgi, sonuç ve lobiye dönüş doğrulandı. MPPM (Relay, 2 oyuncu, 2026-12-12): lobi oluştur/katıl/seç/hazır/başlat (rate limit yok), uzak oyuncu duruşu ve 6 silah tutuşu, birinci şahıs el ve gölge, down/hayalet/revive, altın/XP sprite'ları, ses olaylarının iki istemcide çalması doğrulandı. |
| Build status | Önceki sürümün Windows build'i 2026-12-09 tarihinde geçti. Yeni orman/lobi sürümü için Windows build ve iki bilgisayarla Relay testi bekliyor. |
| Implemented / verified gameplay systems | Codex: Unity derleme ve solo giriş/spawn/kamera/dash hakları/menü dönüşü, Console 0 hata/0 uyarı. PR yazarı: MPPM Relay host/client testi. Ayrı Windows bilgisayarları NOT_TESTED |
| Systems in development | Ses efektleri (CC0, bütün slotlar dolu) ve ekip müziği (menü + maç listesi) REVIEW, Yeni düşmanlar (Uçan Göz, Süvari Hayalet) ve dalga ölçeklemesi REVIEW, Roguelike dükkân (Silahlar/Şeytanın Gözü/Banka) REVIEW, paralı Şeytanın Gözü / boss dalgası / ana menü düzeni / MedievalSharp REVIEW, Kodeks (ana menü ansiklopedisi) REVIEW, main'de commit yok; Ses (ekip klipleri bekleniyor) ve Ayarlar menüsü REVIEW. Çoğu oynanış sistemi main'de ve solo test edildi; iki istemci testi bekleyenler TASKS.md'de |
| Pending systems | GAME_DESIGN.md ve ROADMAP.md içindeki PLANNED mekanikler |
| Current blockers | Slice içerik pasifleri/eklenti etkileri, cooldown başlangıcı, denge değerleri açık; yalnız seçilen kısmı engelleyen kararlar netleştirilir |
| Integration status | Eski özellik branch'lerindeki (claude/archer, claude/elite-silah, claude/dusman-dalga, claude/toparlama) işler main'e girdi; ekip main üzerinde çalışıyor |
| Immediate next steps | DEVELOPMENT_ORDER sırasını kullanıcıya sun; seçilen kısmın talimatlarını oku ve bağımlılıkları uygunsa geliştir |
| İş takibi | TASKS.md; yeni işler adlarıyla izlenir |
| Paylaşım | Ekip başlangıç branch'i main; önceki tasarım ve Unity entegrasyonu main üzerinde |

Geliştirme sırası DEVELOPMENT_ORDER.md içinde kayıtlıdır. Kullanıcı seçimini temel al; artık ağ/hareket kodunu yok sayma. Windows build oluşturuldu, ancak gerçek oyuncu girdileri ve iki ayrı bilgisayarda bağlantı testi henüz doğrulanmadı. Editor/agent kurulum ayrıntıları [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md) içindedir.

## 2026-12-12 toparlama sonrası doğrulama (`f09feb7`)

| Kontrol | Sonuç |
| --- | --- |
| Unity derlemesi | Temiz; Console 0 hata / 0 uyarı (silme ve taşıma sonrası) |
| Solo maç (MainMenu → Oyna → Tek oyunculu → ForestArena, 2026-12-13 lobisiz) | PASS |
| Elde silah: Knight/Broadsword, Mage/Starwand, Archer/Shortbow, Gandalf (Grimoire)/Stargrimoire, Gandalf (Asa)/Asa | PASS (Play Mode'da silah objesi aktif, renderer açık, eksik materyal yok; görüntüyle bakılmadı) |
| Menzilli düşman | PASS (dalga 2'de 3 menzilli, mermi uçuşta, turret'e hasar) |
| Turret | PASS (script ile yerleştirildi; satın alana 198 hasar yazıldı, düşmanlar turret'i 150 → 0 kırdı) |
| Console | 0 hata / 0 uyarı |
| Dükkândan taret satın alma/yerleştirme gerçek girdiyle, tamir, taşıma | NOT_TESTED (bu turda) |
| Grimoire yıldız hasarı, Asa ışını isabeti | NOT_TESTED (bu turda; önceki oturum kaydı TASKS.md'de) |
| İki istemci (MPPM/Relay) | Daha sonra kısmen PASS (yukarıdaki oynanabilir durum satırı); ayrı Windows bilgisayarlar ve Windows build NOT_TESTED |
| Banka iki istemci | NOT_TESTED |
| Teslim olma | NOT_IMPLEMENTED |

Teslim için kaynak/lisans teyidi gereken texture listesi: CONTENT_CATALOG.md → "Kaynağı/lisansı teyit edilecek texture'lar".
