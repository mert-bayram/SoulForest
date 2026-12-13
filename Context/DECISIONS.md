# Kararlar

2026-12-09 onaylı tasarım kararları aşağıdadır. Gerekçe/etki sütunundaki "henüz kurulmadı" gibi ifadeler karar anındaki tarihsel durumu anlatır; güncel uygulama için [CURRENT_STATE.md](CURRENT_STATE.md), paketler için `Packages/manifest.json` esas alınır. Ayrıntılar GAME_DESIGN.md ve CONTENT_CATALOG.md içinde; açık sorular kabul edilmiş karar değildir.

| ID | Tarih | Karar | Gerekçe | Etki / ilgili görev | Durum |
| --- | --- | --- | --- | --- | --- |
| DEC-001 | 2026-12-08 | Oyun motoru Unity | Kullanıcı tercihi | Mimari ve Unity proje kurulumu; sürüm henüz seçilmedi | ACCEPTED |
| DEC-002 | 2026-12-08 | Unity 6000.6.12f1 ve Universal 3D (URP) başlangıç şablonu | Kurulu Editor sürümü ve proje oluşturma ekranındaki 3D seçimi | Bütün agent ve ekip üyeleri aynı Editor sürümünü kullanır; değişiklik koordine edilir | ACCEPTED |
| DEC-003 | 2026-12-08 | Mevcut public `mert-bayram/Walogamejam` deposu ve AI odaklı geliştirme akışı | Kullanıcı talebi | Unity proje dosyaları depo kökünde; AI agent'ları geliştirir, insanlar gözden geçirir ve test eder | ACCEPTED |

Karar alındığında kısa bir satır ekleyin; daha sonra değişirse eski satırı silmeyip yeni karara bağlayın. `GAME_DESIGN.md`, `ARCHITECTURE.md` ve `CONTRACTS.md` ile tutarlı tutun.

## Tasarım ve kapsam kararları — 2026-12-09

| ID | Tarih | Karar | Gerekçe / etki | Durum |
| --- | --- | --- | --- | --- |
| DEC-004 | 2026-12-09 | Windows indirilebilir, 1–4 kişi, listen server NGO + Relay | Kullanıcı seçimi; ağ paketleri henüz kurulmadı | ACCEPTED |
| DEC-005 | 2026-12-09 | Yan Etki: aktif/pasiflerde fayda + dezavantaj; co-op ve incremental | Jam teması ve yan görevler; içerik tasarımının temel kuralı | ACCEPTED |
| DEC-006 | 2026-12-09 | Sonsuz dalga; her 5 dalgada boss; yalnız oyuncuların hayatta kalması | Merkez savunması yok; tam hedefte 3 döngülü boss | ACCEPTED |
| DEC-007 | 2026-12-09 | Üç günlük geliştirme, yarına slice, sonra genişleme; scope düşürülebilir | Önce oynanabilir co-op/yan etki/kalıcı gelişim döngüsü | ACCEPTED |
| DEC-008 | 2026-12-09 | Kalıcı gelişim class'lara ortak, yerel kayıt; class karakter açma ayrı sayaç | Harcanan XP karakter açmayı geciktirmez | ACCEPTED |
| DEC-009 | 2026-12-09 | Maçta/lobide host devri; reconnect, offline ödül | Tam hedef; teknik çözüm ve testler slice sonrası | ACCEPTED |
| DEC-010 | 2026-12-09 | Çalışan/kırık turret geçiş engellemez; üst üste yerleştirilmez | Önceki collision/etrafından dolaşma kararlarının yerine geçer | ACCEPTED |
| DEC-011 | 2026-12-09 | Wave arası 60 sn (dükkân slot kuralı DEC-015 ile kalktı) | Önceki 30 sn varsayılanın yerine geçer | ACCEPTED |
| DEC-012 | 2026-12-09 | MVP/kalıcı XP gerçek düşman hasarı + wave'de ayakta süre | Öldürme sayısına dayalı ilk ödül fikrinin yerine geçer; dost ateşi ayrı | ACCEPTED |
| DEC-013 | 2026-12-09 | Başlangıç aktifleri katalogdaki gerçek değerler | Başlangıçta önerilen genel 5 sn placeholder yalnız tanımlanmamış yeteneklerde kalır | ACCEPTED |
| DEC-014 | 2026-12-09 | Oturum: Multiplayer Services Session API + Relay, anonim giriş; oda private (yalnız kodla), en çok 4. Single Player servis/Relay olmadan yerel host. Menü/oyun içi UI: UI Toolkit (UXML/USS ekipçe UI Builder'da düzenlenebilir) | Kullanıcı isteği; public liste/hazır/karakter seçimi slice sonrası (DEVELOPMENT_ORDER 9). Anonim kimlik her açılışta yenilenir (aynı PC'de iki kopya). Görev: Tasks/ag-ve-hareket.md | ACCEPTED |
| DEC-015 | 2026-12-12 | Hazırlık dükkânı roguelike: Silahlar (sınıf silahları, sahip olunan silahlar, Sv.1→5), Şeytanın Gözü (3 slot, slot başına 1 bedava reroll, tek havuz; 2026-12-13: döndürmek dalga başına bir kez ücretli, 150 altın +%20/dalga), Banka paneli | Eşya slotları, kilit, ücretli yenileme ve Bronz/Gümüş/Altın eklenti satın almanın yerine geçer (kullanıcı isteği) | ACCEPTED |
| DEC-016 | 2026-12-13 | Boss dalgası yalnız boss; boss ölünce dalga anında biter (kalan düşmanlar ganimetsiz, yerdeki ganimet hemen toplanır). Ana menü Oyna / Çok oyunculu / Maça gir alt ekranlarına bölündü, tek oyunculu lobisiz başlar. Bütün yazılar MedievalSharp | Boss + normal düşman kuralının ve eski tek sayfa menünün yerine geçer (kullanıcı isteği) | ACCEPTED |

Bu kayıtların belgeleme görevi TASK-20261209-design-context-f6b2. Cooldown başlangıcı (Archer Q hariç), pasifler ve denge formülleri henüz ACCEPTED değildir.
