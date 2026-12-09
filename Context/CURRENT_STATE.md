# Mevcut durum

Bu dosya changelog değildir; tasarımın kayda alınması ile gameplay uygulaması ayrıdır.

| Alan | Durum |
| --- | --- |
| Project phase | DESIGN_READY / VERTICAL_SLICE_PLANNED |
| Last meaningful update | 2026-12-09: Kullanıcı seçimli geliştirme sırası ve ID gerektirmeyen iş akışı belgelendi |
| Theme | Yan Etki; co-op ve incremental yan görevleri |
| Game concept | Windows 1–4 oyunculu first-person sonsuz dalga hayatta kalma; kalıcı ilerleme |
| Engine | Unity 6000.6.12f1; Universal 3D (URP) |
| Implementation | Unity başlangıç projesi mevcut; gameplay NOT_STARTED |
| Infrastructure | Public Walogamejam deposu, Unity dosyaları ve Git LFS kuralları mevcut |
| Network choice | NGO + Relay seçildi; NGO 2.14.0, Multiplayer Services 2.4.1, Multiplayer Play Mode 3.0.0 `claude/ag-ve-hareket`'te kurulu (main'de değil). Ana menü + Relay oturumu (Host kodu, kodla katılma, offline Single Player) aynı branch'te, commit edilmedi |
| Current playable state | NONE |
| Build status | Gameplay build NOT_TESTED; önceki kurulumda Editor batchmode açılışı doğrulanmış |
| Implemented / verified gameplay systems | NONE |
| Systems in development | Oyuncu hareketi (commit 54d007f) + ana menü/Relay oturumu (commit edilmedi; Relay Host ve Single Player Play Mode'da çalıştı, kodla katılma ve iki bilgisayar testi bekliyor); combat/silah/wave sahibi belirlenecek |
| Pending systems | GAME_DESIGN.md ve ROADMAP.md içindeki PLANNED mekanikler |
| Current blockers | Slice içerik pasifleri/eklenti etkileri, cooldown başlangıcı, denge değerleri açık; yalnız seçilen kısmı engelleyen kararlar netleştirilir |
| Integration status | NOT_STARTED |
| Immediate next steps | DEVELOPMENT_ORDER sırasını kullanıcıya sun; seçilen kısmın talimatlarını oku ve bağımlılıkları uygunsa geliştir |
| İş takibi | TASKS.md; yeni işler adlarıyla izlenir |
| Paylaşım | Ekip başlangıç branch'i main; önceki tasarım ve Unity entegrasyonu main üzerinde |

Geliştirme sırası DEVELOPMENT_ORDER.md içinde kayıtlıdır. Agent sırayı sunar; kullanıcı kısmını seçer. Bu iş akışı güncellemesi yalnız belgedir; gameplay doğrulaması değildir.

2026-12-09 entegrasyon güncellemesi: TASK-20261209-unity-ai-integration-d8a1 tamamlandı. Resmî Unity plugin 0.1.10-beta, CLI 1.3.0 ve Pipeline 1.0.1 kuruldu. Editor bağlantısı ready, C# okuma ve sıfır Console hatası doğrulandı; gameplay hâlâ NOT_STARTED. Ayrıntı: [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md). Önceki yalnız belge oturumundan farklı olarak bu görevde Editor çalıştırıldı.
