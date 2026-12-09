# İş takibi

Geliştirme sırası [DEVELOPMENT_ORDER.md](DEVELOPMENT_ORDER.md) içindedir. Geliştirici çalışacağı kısmı seçer; agent kaydı tutar. Görev ID'si üretmek veya kullanıcıdan istemek gerekmez. Sorumlu alanı yalnız kimin çalıştığını gösterir; ayrı bir atama süreci değildir.

Durumlar: `BACKLOG`, `READY`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`, `CANCELLED`. DONE için ilgili kabul ölçütleri doğrulanır.

## Güncel işler

| İş | Sorumlu | Durum | Branch | Kapsam / sonuç |
| --- | --- | --- | --- | --- |
| Kullanıcı seçimli geliştirme akışı | Codex (bu sohbet) | DONE | main | Geliştirme sırası ve okuma rotası eklendi; aktif protokol ve şablonlarda görev ID zorunluluğu kaldırıldı. Markdown bağlantıları ve git diff --check doğrulandı. Gameplay değiştirilmedi; Unity testi gerekmedi. |

Henüz bu tabloda kayıtlı gameplay uygulama işi yok. Kullanıcı bir iş seçince agent iş adını, sorumluyu, branch'i, durumunu ve ortak sahne/prefab kapsamını ekler. Diğer geliştiricilerin işlerini güncel uzak branch/PR durumundan da kontrol eder; kayıt olmaması işin kesinlikle boş olduğunu kanıtlamaz.

Ayrıntı gerekirse `Tasks/TEMPLATE.md` dosyasını `Tasks/<kisa-is-adi>.md` olarak kullanın. Küçük işlerde tabloya kapsam ve doğrulama notu yeterlidir. Seçilmemiş bütün mekanikler için önceden görev dosyası açmayın.

## Önceki kayıtlar

Tarihsel dosya adları korunur; içlerindeki eski ID'ler yeni işler için gereklilik değildir. Eski slice sırası yerine DEVELOPMENT_ORDER.md kullanılır.

| İş | Sorumlu | Öncelik | Durum | Bağımlılık | Kayıt |
| --- | --- | --- | --- | --- | --- |
| Unity başlangıç projesini mevcut depoya ekle | Codex (AI) | HIGH | DONE | NONE | [Tasks/TASK-20261208-unity-setup-a7c4.md](Tasks/TASK-20261208-unity-setup-a7c4.md) |
| Onaylı oyun tasarımını ortak bağlama aktar | Codex (AI, bu oturum) | HIGH | REVIEW | Unity başlangıç projesi | [Tasks/TASK-20261209-design-context-f6b2.md](Tasks/TASK-20261209-design-context-f6b2.md) |
| Unity ve Codex entegrasyonu | Codex (AI) | HIGH | DONE | Unity ve tasarım belgeleri | [Tasks/TASK-20261209-unity-ai-integration-d8a1.md](Tasks/TASK-20261209-unity-ai-integration-d8a1.md) |
| Vertical slice uygulama sırasını agent protokolüne ekle | Codex (AI) | HIGH | DONE | ROADMAP ve GAME_DESIGN | [Tasks/TASK-20261209-slice-guidance-c3e9.md](Tasks/TASK-20261209-slice-guidance-c3e9.md) |
