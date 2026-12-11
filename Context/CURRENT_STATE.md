# Mevcut durum

Bu dosya changelog değildir; tasarımın kayda alınması ile gameplay uygulaması ayrıdır.

| Alan | Durum |
| --- | --- |
| Project phase | VERTICAL_SLICE_IN_PROGRESS |
| Last meaningful update | 2026-12-11: Yerel Knight/Mage sürümü ile düşman, dalga ve maç döngüsü birleştirildi |
| Theme | Yan Etki; co-op ve incremental yan görevleri |
| Game concept | Windows 1–4 oyunculu first-person sonsuz dalga hayatta kalma; kalıcı ilerleme |
| Engine | Unity 6000.6.12f1; Universal 3D (URP) |
| Implementation | Ana menü, Relay oturumu, hazır lobisi, FPS hareketi, Knight, Mage ve Archer seçimi, Broadsword, Starwand ve Shortbow saldırıları ve HUD mevcut. Host otoriteli dalga, yakın dövüş düşmanları, hayalet/revive ve maç sonucu entegre edildi. Boss dalgaları, altın/XP, level, stat paneli ve kalıcı gelişim eklendi. |
| Infrastructure | Public Walogamejam deposu, Unity dosyaları ve Git LFS kuralları mevcut |
| Automated checks | Repoda otomatik test ve CI akışı yok; mevcut doğrulamalar yerel ve elle çalıştırıldı |
| Network choice | NGO 2.14.0 + Multiplayer Services 2.4.1 (Relay), Multiplayer Play Mode 3.0.0 kurulu |
| Current playable state | MainMenu → lobi → ForestArena. Birleşik sürümde Knight ve Mage ile dalga 1, düşmana isabet (25/20 hasar), yenilgi, sonuç ve aynı lobiye dönüş solo host üzerinde doğrulandı. |
| Build status | Önceki sürümün Windows build'i 2026-12-09 tarihinde geçti. Yeni orman/lobi sürümü için Windows build ve iki bilgisayarla Relay testi bekliyor. |
| Implemented / verified gameplay systems | Codex: Unity derleme ve solo giriş/spawn/kamera/dash hakları/menü dönüşü, Console 0 hata/0 uyarı. PR yazarı: MPPM Relay host/client testi. Ayrı Windows bilgisayarları NOT_TESTED |
| Systems in development | Ağ/hareket temeli main'de; kalan testler Tasks/ag-ve-hareket.md içinde. Combat/silah/wave işi seçilebilir |
| Pending systems | GAME_DESIGN.md ve ROADMAP.md içindeki PLANNED mekanikler |
| Current blockers | Slice içerik pasifleri/eklenti etkileri, cooldown başlangıcı, denge değerleri açık; yalnız seçilen kısmı engelleyen kararlar netleştirilir |
| Integration status | PR #3 temel entegrasyonu tamamlandı; ayrıntılar Handoffs/2026-12-09-pr3-review.md |
| Immediate next steps | DEVELOPMENT_ORDER sırasını kullanıcıya sun; seçilen kısmın talimatlarını oku ve bağımlılıkları uygunsa geliştir |
| İş takibi | TASKS.md; yeni işler adlarıyla izlenir |
| Paylaşım | Ekip başlangıç branch'i main; önceki tasarım ve Unity entegrasyonu main üzerinde |

Geliştirme sırası DEVELOPMENT_ORDER.md içinde kayıtlıdır. Kullanıcı seçimini temel al; artık ağ/hareket kodunu yok sayma. Windows build oluşturuldu, ancak gerçek oyuncu girdileri ve iki ayrı bilgisayarda bağlantı testi henüz doğrulanmadı. Editor/agent kurulum ayrıntıları [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md) içindedir.
