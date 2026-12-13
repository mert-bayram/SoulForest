# Context haritası

Başlangıçta `AGENTS.md`, bu dosya, `CURRENT_STATE.md`, `TASKS.md` ve Git durumunu oku. Ardından [DEVELOPMENT_ORDER.md](DEVELOPMENT_ORDER.md) sırasını kullanıcıya özetle; kullanıcı kısmını seçince yalnız o işe ilgili okuma rotasını izle. Kullanıcı zaten seçmişse tekrar seçim sorma. Görev ID’si gerekmez.

| Dosya | İçerik | Ne zaman oku | Ne zaman güncelle |
| --- | --- | --- | --- |
| `GAME_DESIGN.md` | Onaylı oyun tasarımı ve açık sorular | Mekanik, seviye, tasarım | Tasarım kararı değişince |
| `CONTENT_CATALOG.md` | Kesinleşen aktifler, karakter/silah, dükkân silahları ve eklenti (Şeytanın Gözü havuzu) listesi | İçerik/yetenek tasarımı ve uygulaması | İçerik kararı değişince |
| `UI_ART_BRIEF.md` | Çizilecek UI parçaları ve Unity'nin oluşturacağı göstergeler | UI çizimi veya uygulaması | Görsel karar değişince |
| `ARCHITECTURE.md` | Teknik yapı, sistemler, bağımlılıklar | Yeni sistem, entegrasyon | Mimari değişince |
| `CURRENT_STATE.md` | Kısa ve doğrulanmış mevcut durum | Her oturum | Anlamlı durum değişince |
| `TASKS.md` | Görev index'i ve sahiplik | Her oturum, görev seçimi | Görev açılıp durumu değişince |
| `CONTRACTS.md` | Sistemler arası anlaşmalar | Arayüz veya entegrasyon | Anlaşma koordine edilince |
| `DECISIONS.md` | Alınmış kararlar ve gerekçeleri | Karar verme, çelişki | Önemli karar onaylanınca |
| `DEVELOPMENT_ORDER.md` | Geliştirme sırası, kullanıcı seçimi ve okuma rotası | İşe başlarken | Sıra veya başlangıç akışı değişince |
| `ROADMAP.md` | Planlanan aşamalar | Öncelik ve kapsam | Plan değişince |
| `KNOWN_ISSUES.md` | Açık, doğrulanmış sorunlar | Bug fix, teslim | Sorun bulunup çözülünce |
| `AUDIO.md` | Ses kataloğu: ekip sesleri nasıl ekler, olay listesi | Ses/müzik ekleme | Ses olayı eklenince |
| `WORKFLOW.md` | Branch, görev ve handoff akışı | Paralel çalışma, PR | İş akışı değişince |
| `Tasks/` | Ayrıntılı görev dosyaları | İlgili görev | Görev ilerledikçe |
| `Handoffs/` | Geliştiriciler arası devir | Entegrasyon veya bağımlılık | Devir gerektiğinde |
| `Systems/` | Sistem bazlı kısa belgeler | İlgili sistemi değiştirme | Sistem davranışı değişince |

## Göreve göre okuma

- Yeni gameplay mekaniği: `GAME_DESIGN`, `ARCHITECTURE`, `CONTRACTS`, ilgili görev.
- Bug fix: `CURRENT_STATE`, `KNOWN_ISSUES`, ilgili sistem ve görev.
- Yeni sistem: `ARCHITECTURE`, `CONTRACTS`, `TASKS`.
- Entegrasyon: `CONTRACTS`, ilgili `Systems/`, `Handoffs/`.
- Yeni veya değişen mekanik / tasarım: `GAME_DESIGN`, `ROADMAP`, ilgili görev, gerekiyorsa `CONTRACTS` ve `DECISIONS`.
- Görev tamamlama: ilgili görev, `CURRENT_STATE`, gerekirse `Handoffs/`.

2026-12-09 tasarım devri: [Handoffs/20261209-design-to-implementation.md](Handoffs/20261209-design-to-implementation.md). Bu tarihsel devirden sonra PR #3 ile ağ/hareket temeli eklendi; güncel uygulama durumu CURRENT_STATE.md içindedir.

Editor/agent kurulumu ve ekip tekrarı: [UNITY_CODEX_SETUP.md](UNITY_CODEX_SETUP.md).
