# İş takibi

Geliştirme sırası [DEVELOPMENT_ORDER.md](DEVELOPMENT_ORDER.md) içindedir. Geliştirici çalışacağı kısmı seçer; agent kaydı tutar. Görev ID'si üretmek veya kullanıcıdan istemek gerekmez. Sorumlu alanı yalnız kimin çalıştığını gösterir; ayrı bir atama süreci değildir.

Durumlar: `BACKLOG`, `READY`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`, `CANCELLED`. DONE için ilgili kabul ölçütleri doğrulanır.

## Güncel işler

| İş | Sorumlu | Durum | Branch | Kapsam / sonuç |
| --- | --- | --- | --- | --- |
| Ana menü ve hazır lobisi | Codex | IN_PROGRESS | main (yerel) | Host, Find Game, offline solo, dört slot ve maça geçiş. Unity derlemesi ve solo Play Mode testi geçti: dört slot, 75 sn / dost ateşi açık, hazır iptali, ayar kilidi ve maç başlangıcında ForestArena yüklemesi doğrulandı. Arenada dört doğma noktası mevcut; solo host oyuncusu zeminde doğrulandı. Relay iki istemci testi ve nihai çizimler bekliyor. |
| Düşmanlar, dalga sistemi, down/revive, takım yenilgisi (DEVELOPMENT_ORDER 5) | LowPolyCube / Claude | IN_PROGRESS | claude/dusman-dalga | **1. parça bitti (yerel, commit yok):** küpler `MeleeEnemy` (en yakın ayaktaki oyuncuyu kovalar, `KnightCombat.TakeDamage` ile 10 hasar / 1,2 sn) ve host otoriteli `WaveDirector` oldu (ForestArena'daki obje + NetworkObject + geçici `WaveHud`). Dalga 1 oyuncular sahnede olunca başlar; 6 + 2×(dalga−1) düşman 3'lü gruplar hâlinde 3 sn arayla gelir; hepsi spawn olup ölünce dalga biter (önerilen kural), `GameSession.WaveInterval` kadar hazırlık sonra sonraki dalga. `EnemySpawnPoint` yoksa arena sınır çemberinden doğar. Değerler geçici. Solo Play Mode (MainMenu→solo→ForestArena): spawn, can düşüşü, down oyuncunun hedef dışı kalması, dalga sonu 60 sn hazırlık, dalga 2 (8 düşman) doğrulandı, Console 0 hata. **2. parça (yerel):** yeni down tasarımı `PlayerDownState` (Player prefab sonuna eklendi): beden yerde yatar, kontrol herkesin gördüğü şeffaf hayalete geçer (noclip uçuş, zemin altı yok), F ile 4 sn revive (ilerleme korunur, kurtarıcılar toplanır), %50 canla kalkış, dalga sonu otomatik kalkış. Herkes yerdeyse `WavePhase.Defeat` (düşmanlar silinir, HUD YENİLGİ). Dost ateşi hatası düzeltildi: oyuncu `IKnightDamageTarget` uygulamadığı için kılıç vuruşu oyuncuya hiç ulaşmıyordu; artık `KnightCombat.ReceiveKnightHit` lobi ayarı açıksa hasar verir. Solo Play Mode: down sonrası hayalet kamera, beden kilidi ve yenilgi; revive sonrası %50 can ve kameranın dönüşü doğrulandı, Console 0 hata. Hayalet uçuşu, revive ve dost ateşi MPPM kullanıcı testi bekliyor. Geçici hayalet materyali çalışma anında kopyalanır; build içinde transparan varyant ayıklanabilir, ekip `ghostMaterial` alanına transparan materyal atamalı. **Sıradaki:** sonuç ekranı/lobiye dönüş, ölçekleme ve hazır atlama, boss/menzilli. |
| ForestArena geçici küp hedefleri | Codex | CANCELLED (yerine dalga sistemi, claude/dusman-dalga) | main (yerel) | Wave dışı test. Arena sınırında en fazla dört ağ hedefi, zemini izleyerek oyuncuya yaklaşır. Solo Play Mode: iki normal saldırıda yok olma ve yeni hedefin doğması doğrulandı. |
| Başlangıç Knight ve temel HUD | Codex | IN_PROGRESS | main (yerel) | Player prefab üzerinde can/mana, kalkan, normal saldırı, alan vuruşu ve yerel HUD. Unity derleme ve ForestArena yerel host testi geçti: kalkan etkisinde 50 hasar 10 can götürdü, E kilidi ve 5 sn cooldown doğrulandı. Ekibin Broadsword FBX modeli ve iki geçici kod animasyonu WeaponSocket üzerinde. ForestArena solo host testinde metal dokusu, kamera kadrajı, iki hareket ve hazır poza dönüş doğrulandı. İkinci istemci testi bekliyor. |
| Repo durum belgelerini güncelleme | Codex | DONE | codex/context-status-repair | Mimari, mevcut durum, contract, kararların tarihsel notları ve bilinen sorun ifadeleri kod/paket ve 2026-12-09 Windows build doğrulamasıyla eşleştirildi; yalnız belge değişikliği. [Devir notu](Handoffs/2026-12-09-context-status-repair.md). |
| UI çizim ve HUD kararları | Codex (karar kaydı); çizim sahibi kullanıcı tarafından seçilecek | DONE (kararlar), çizim BACKLOG | main | [Çizim teslimi ve Unity göstergeleri](UI_ART_BRIEF.md). Stat gelişimindeki altı stat GAME_DESIGN.md dosyasında güncellendi. UI assetleri ve HUD henüz uygulanmadı. |
| PR #3 inceleme ve entegrasyon | Codex | DONE | main | Kod incelemesi, Unity derlemesi ve solo Play Mode geçti; merge edildi. [Sonuç ve açık testler](Handoffs/2026-12-09-pr3-review.md). |
| Kullanıcı seçimli geliştirme akışı | Codex (bu sohbet) | DONE | main | Geliştirme sırası ve okuma rotası eklendi; aktif protokol ve şablonlarda görev ID zorunluluğu kaldırıldı. Markdown bağlantıları ve git diff --check doğrulandı. Gameplay değiştirilmedi; Unity testi gerekmedi. |
| Ağ paketleri, input action'ları ve klasör iskeleti | LowPolyCube / Claude | DONE | main (PR #3) | Paketler ve input asset'i entegre edildi; Unity 6000.6.12f1 import/derleme kontrolü geçti. |
| Bağlantı, temel oturum, arena ve oyuncu hareketi (DEVELOPMENT_ORDER 1–2) | LowPolyCube / Claude | IN_PROGRESS | main (PR #3 entegre) | [İş kaydı](Tasks/ag-ve-hareket.md). Kod main'de; ayrı bilgisayarlarda Windows testi ve kalan doğrulamalar açık. [Merge incelemesi](Handoffs/2026-12-09-pr3-review.md). |
| Combat, silahlar ve dalga (DEVELOPMENT_ORDER 3–5) | Sahibi belirlenecek arkadaş (5. madde LowPolyCube / Claude'da) | BACKLOG | Ayrı branch, TBD | Ağ paketleri push edilince başlayabilir; oyuncu prefab'ı ve input contract'ı (`C-PLAYER-*`) üzerine kurulur. Kod: `Assets/_Game/Combat`, `Weapons`, `Enemies` (wave akışının klasörü sahibinin kararı). Oyuncu prefab'ına component eklemesi ve input asset değişikliği prefab sahibiyle koordine edilir. |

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
