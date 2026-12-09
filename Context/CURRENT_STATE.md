# Mevcut durum

Bu dosya changelog değildir; tasarımın kayda alınması ile gameplay uygulaması ayrıdır.

| Alan | Durum |
| --- | --- |
| Project phase | VERTICAL_SLICE_IN_PROGRESS |
| Last meaningful update | 2026-12-09: PR #3 ağ/menü ve oyuncu hareketi main'e birleştirildi; yerel derleme ve solo Play Mode kontrolü geçti |
| Theme | Yan Etki; co-op ve incremental yan görevleri |
| Game concept | Windows 1–4 oyunculu first-person sonsuz dalga hayatta kalma; kalıcı ilerleme |
| Engine | Unity 6000.6.12f1; Universal 3D (URP) |
| Implementation | Ana menü, Relay oturumu, FPS oyuncu prefab'ı ve test sahnesi mevcut; combat/wave/ekonomi henüz yok |
| Infrastructure | Public Walogamejam deposu, Unity dosyaları ve Git LFS kuralları mevcut |
| Network choice | NGO 2.14.0 + Multiplayer Services 2.4.1 (Relay), Multiplayer Play Mode 3.0.0 kurulu |
| Current playable state | MainMenu → PlayerTest: host/kodla katılma/solo, hareket ve menüye dönüş; tam oyun döngüsü değil |
| Build status | Gameplay build NOT_TESTED; önceki kurulumda Editor batchmode açılışı doğrulanmış |
| Implemented / verified gameplay systems | Codex: Unity derleme ve solo giriş/spawn/kamera/dash hakları/menü dönüşü, Console 0 hata/0 uyarı. PR yazarı: MPPM Relay host/client testi. Ayrı Windows bilgisayarları NOT_TESTED |
| Systems in development | Ağ/hareket temeli main'de; kalan testler Tasks/ag-ve-hareket.md içinde. Combat/silah/wave işi seçilebilir |
| Pending systems | GAME_DESIGN.md ve ROADMAP.md içindeki PLANNED mekanikler |
| Current blockers | Slice içerik pasifleri/eklenti etkileri, cooldown başlangıcı, denge değerleri açık; yalnız seçilen kısmı engelleyen kararlar netleştirilir |
| Integration status | PR #3 temel entegrasyonu tamamlandı; ayrıntılar Handoffs/2026-12-09-pr3-review.md |
| Immediate next steps | DEVELOPMENT_ORDER sırasını kullanıcıya sun; seçilen kısmın talimatlarını oku ve bağımlılıkları uygunsa geliştir |
| İş takibi | TASKS.md; yeni işler adlarıyla izlenir |
| Paylaşım | Ekip başlangıç branch'i main; önceki tasarım ve Unity entegrasyonu main üzerinde |

Geliştirme sırası DEVELOPMENT_ORDER.md içinde kayıtlıdır. Kullanıcı seçimini temel al; artık ağ/hareket kodunu yok sayma. Windows build ve iki bilgisayarlı test henüz doğrulanmadı.

2026-12-09 entegrasyon güncellemesi: TASK-20261209-unity-ai-integration-d8a1 tamamlandı. Resmî Unity plugin 0.1.10-beta, CLI 1.3.0 ve Pipeline 1.0.1 kuruldu. Editor bağlantısı ready, C# okuma ve sıfır Console hatası doğrulandı; gameplay hâlâ NOT_STARTED. Ayrıntı: [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md). Önceki yalnız belge oturumundan farklı olarak bu görevde Editor çalıştırıldı.
