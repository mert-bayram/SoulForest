# İş takibi

Geliştirme sırası [DEVELOPMENT_ORDER.md](DEVELOPMENT_ORDER.md) içindedir. Geliştirici çalışacağı kısmı seçer; agent kaydı tutar. Görev ID'si üretmek veya kullanıcıdan istemek gerekmez. Sorumlu alanı yalnız kimin çalıştığını gösterir; ayrı bir atama süreci değildir.

Durumlar: `BACKLOG`, `READY`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`, `CANCELLED`. DONE için ilgili kabul ölçütleri doğrulanır.

## Güncel işler

| İş | Sorumlu | Durum | Branch | Kapsam / sonuç |
| --- | --- | --- | --- | --- |
| Kullanıcı seçimli geliştirme akışı | Codex (bu sohbet) | DONE | main | Geliştirme sırası ve okuma rotası eklendi; aktif protokol ve şablonlarda görev ID zorunluluğu kaldırıldı. Markdown bağlantıları ve git diff --check doğrulandı. Gameplay değiştirilmedi; Unity testi gerekmedi. |
| Ağ paketleri, input action'ları ve klasör iskeleti | LowPolyCube / Claude | REVIEW (commit 4b78be6, claude/ag-ve-hareket'e push edildi; main'e alınmadı) | claude/ag-ve-hareket | DEVELOPMENT_ORDER 1'in ilk parçası. Unity 6000.6.12f1'in önerdiği sürümler: NGO 2.14.0, Multiplayer Services 2.4.1, Multiplayer Play Mode 3.0.0 (Transport 6.6.0 bağımlılık). Player input map'i CONTRACTS `C-PLAYER-INPUT` ile aynı; `Assets/_Game/{Network,Player,Combat,Weapons,Enemies,UI,Scenes}`. Açık Editor'de paket resolve: derleme başarılı, Console 0 hata / 0 uyarı; action'lar `InputSystem.actions` ile doğrulandı. Play Mode ve oyun kodu yok. Push edilince combat işi üstüne kurulur. |
| Bağlantı, temel oturum, arena ve oyuncu hareketi (DEVELOPMENT_ORDER 1–2) | LowPolyCube / Claude | IN_PROGRESS (oyuncu/hareket/test arenası commit 54d007f; Relay + ana menü yapıldı, commit edilmedi; kodla katılma ve iki bilgisayar testi kullanıcıda) | claude/ag-ve-hareket | Plan: [Tasks/ag-ve-hareket.md](Tasks/ag-ve-hareket.md). Ortak dosyalar: oyuncu prefab'ı, `Assets/InputSystem_Actions.inputactions`, test sahnesi, `MainMenu.unity`, Build sahne listesi. Arayüz taslağı CONTRACTS.md `C-PLAYER-*`. Kod: `Assets/_Game/Network`, `Assets/_Game/Player`, menü UI `Assets/_Game/UI/{MainMenu,SessionOverlay}`. |
| Combat, silahlar ve dalga (DEVELOPMENT_ORDER 3–5) | Sahibi belirlenecek arkadaş | BACKLOG | Ayrı branch, TBD | Ağ paketleri push edilince başlayabilir; oyuncu prefab'ı ve input contract'ı (`C-PLAYER-*`) üzerine kurulur. Kod: `Assets/_Game/Combat`, `Weapons`, `Enemies` (wave akışının klasörü sahibinin kararı). Oyuncu prefab'ına component eklemesi ve input asset değişikliği prefab sahibiyle koordine edilir. |

**Asset kuralı (herkes için, CONTRACTS `C-ASSETS`):** Model, animasyon, texture, materyal ve world building/level design'ı ekip yapar. Agent'lar bunları üretmez, dışarıdan asset indirmez; yalnız primitive + varsayılan materyal yer tutucu kullanır. Sahneler test greybox'ıdır, oyun mantığı sahne düzenine değil component'lere bağlıdır. Görsel model prefab'ta ayrı `Visual` child'ındadır.

Kullanıcı bir iş seçince agent iş adını, sorumluyu, branch'i, durumunu ve ortak sahne/prefab kapsamını ekler. Diğer geliştiricilerin işlerini güncel uzak branch/PR durumundan da kontrol eder; kayıt olmaması işin kesinlikle boş olduğunu kanıtlamaz.

Ayrıntı gerekirse `Tasks/TEMPLATE.md` dosyasını `Tasks/<kisa-is-adi>.md` olarak kullanın. Küçük işlerde tabloya kapsam ve doğrulama notu yeterlidir. Seçilmemiş bütün mekanikler için önceden görev dosyası açmayın.

## Önceki kayıtlar

Tarihsel dosya adları korunur; içlerindeki eski ID'ler yeni işler için gereklilik değildir. Eski slice sırası yerine DEVELOPMENT_ORDER.md kullanılır.

| İş | Sorumlu | Öncelik | Durum | Bağımlılık | Kayıt |
| --- | --- | --- | --- | --- | --- |
| Unity başlangıç projesini mevcut depoya ekle | Codex (AI) | HIGH | DONE | NONE | [Tasks/TASK-20261208-unity-setup-a7c4.md](Tasks/TASK-20261208-unity-setup-a7c4.md) |
| Onaylı oyun tasarımını ortak bağlama aktar | Codex (AI, bu oturum) | HIGH | REVIEW | Unity başlangıç projesi | [Tasks/TASK-20261209-design-context-f6b2.md](Tasks/TASK-20261209-design-context-f6b2.md) |
| Unity ve Codex entegrasyonu | Codex (AI) | HIGH | DONE | Unity ve tasarım belgeleri | [Tasks/TASK-20261209-unity-ai-integration-d8a1.md](Tasks/TASK-20261209-unity-ai-integration-d8a1.md) |
| Vertical slice uygulama sırasını agent protokolüne ekle | Codex (AI) | HIGH | DONE | ROADMAP ve GAME_DESIGN | [Tasks/TASK-20261209-slice-guidance-c3e9.md](Tasks/TASK-20261209-slice-guidance-c3e9.md) |
