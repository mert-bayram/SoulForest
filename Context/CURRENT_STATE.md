# Mevcut durum

Bu dosya changelog değildir; tasarımın kayda alınması ile gameplay uygulaması ayrıdır.

| Alan | Durum |
| --- | --- |
| Project phase | DESIGN_READY / VERTICAL_SLICE_PLANNED |
| Last meaningful update | 2026-12-09: Onaylı mekanikler, içerik yer tutucuları ve vertical slice kapsamı belgelendi |
| Theme | Yan Etki; co-op ve incremental yan görevleri |
| Game concept | Windows 1–4 oyunculu first-person sonsuz dalga hayatta kalma; kalıcı ilerleme |
| Engine | Unity 6000.6.12f1; Universal 3D (URP) |
| Implementation | Unity başlangıç projesi mevcut; gameplay NOT_STARTED |
| Infrastructure | Public Walogamejam deposu, Unity dosyaları ve Git LFS kuralları mevcut |
| Network choice | NGO + Relay seçildi; Packages/manifest.json içinde henüz kurulu değil |
| Current playable state | NONE |
| Build status | Gameplay build NOT_TESTED; önceki kurulumda Editor batchmode açılışı doğrulanmış |
| Implemented / verified gameplay systems | NONE |
| Systems in development | NONE; uygulama sahipleri henüz atanmadı |
| Pending systems | GAME_DESIGN.md ve ROADMAP.md içindeki PLANNED mekanikler |
| Current blockers | Slice içerik pasifleri/eklenti etkileri, cooldown başlangıcı, denge değerleri ve uygulama sahipliği açık |
| Integration status | NOT_STARTED |
| Immediate next steps | Açık slice kararlarını tamamla; sahipli uygulama görevlerini aç; NGO/Relay ile ilk co-op döngüsünü geliştir ve test et |
| Relevant task references | TASK-20261208-unity-setup-a7c4; TASK-20261209-design-context-f6b2 |
| Git verification | Kullanıcı izniyle fetch başarılı; başlangıç HEAD ve origin/main 2424301, aralarında fark yok. Paylaşım branch: codex/game-design-context |

Belgeler yerelde hazırlandı; kullanıcı commit/push izni verdi. Paylaşım branch: codex/game-design-context. Main birleştirmesi kapsam dışındadır. Bu oturumda Unity çalıştırılmadı: yalnız Markdown değişikliği var; gameplay için VERIFIED iddiası yok.

2026-12-09 entegrasyon güncellemesi: TASK-20261209-unity-ai-integration-d8a1 tamamlandı. Resmî Unity plugin 0.1.10-beta, CLI 1.3.0 ve Pipeline 1.0.1 kuruldu. Editor bağlantısı ready, C# okuma ve sıfır Console hatası doğrulandı; gameplay hâlâ NOT_STARTED. Ayrıntı: [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md). Önceki yalnız belge oturumundan farklı olarak bu görevde Editor çalıştırıldı.
