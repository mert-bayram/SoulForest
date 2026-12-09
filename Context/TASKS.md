# Görev index'i

Durumlar: `BACKLOG`, `READY`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`, `CANCELLED`. `DONE` yalnız kabul ölçütleri sağlanınca kullanılır; test edilemeyen koşulları açıkça yazın.

| Task ID | Title | Owner | Priority | Status | Dependencies | Task file |
| --- | --- | --- | --- | --- | --- | --- |
| TASK-20261208-unity-setup-a7c4 | Unity başlangıç projesini mevcut depoya ekle | Codex (AI) | HIGH | DONE | NONE | [Tasks/TASK-20261208-unity-setup-a7c4.md](Tasks/TASK-20261208-unity-setup-a7c4.md) |
| TASK-20261209-design-context-f6b2 | Onaylı oyun tasarımını ortak bağlama aktar | Codex (AI, bu oturum) | HIGH | REVIEW | Unity başlangıç projesi | [Tasks/TASK-20261209-design-context-f6b2.md](Tasks/TASK-20261209-design-context-f6b2.md) |
| TASK-20261209-unity-ai-integration-d8a1 | Unity ve Codex entegrasyonu | Codex (AI) | HIGH | DONE | Unity ve tasarım belgeleri | [Tasks/TASK-20261209-unity-ai-integration-d8a1.md](Tasks/TASK-20261209-unity-ai-integration-d8a1.md) |
| TASK-20261209-slice-guidance-c3e9 | Vertical slice uygulama sırasını agent protokolüne ekle | Codex (AI) | HIGH | DONE | ROADMAP ve GAME_DESIGN | [Tasks/TASK-20261209-slice-guidance-c3e9.md](Tasks/TASK-20261209-slice-guidance-c3e9.md) |

Yeni görevlerde ayrıntı gerektiğinde `Tasks/TEMPLATE.md` dosyasını `Tasks/<Task-ID>.md` olarak kopyalayın ve bu index'e ekleyin. ID'yi ekip sayısına bağlamayın: GitHub issue varsa `TASK-<issue-numarası>` kullanın; issue yoksa çakışma olasılığını azaltan `TASK-<YYYYMMDD>-<kısa-konu>-<rastgele-4-karakter>` biçimini kullanıp index'te benzersizliğini kontrol edin. Bir sorumlu sahibi ve gerekirse birden çok katkıda bulunan kişi belirtin. Mekanik değişiklikleri de normal görev olarak izleyin.
