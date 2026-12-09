# Görev: Onaylı oyun tasarımını ortak bağlama aktar

| Alan | Değer |
| --- | --- |
| Task ID | TASK-20261209-design-context-f6b2 |
| Owner | Codex (AI, bu oturum) |
| Status | REVIEW |
| Priority | HIGH |
| Objective | Kullanıcının kesinleştirdiği mekanikleri, Yan Etki temasını ve onaylı vertical slice kapsamını depoya aktar |
| Scope | Tasarım, içerik yer tutucuları, kararlar, mimari hedef, mevcut durum, roadmap ve handoff |
| Out of scope | Unity kodu/asset/paket kurulumu; main merge; açık tasarım sorularını kullanıcı adına kesinleştirme |
| Dependencies | Kullanıcının bu oturumda verdiği tasarım kararları; Unity başlangıç görevi tamamlandı |
| Relevant contracts | Henüz uygulanmış API yok; CONTRACTS.md koordinasyon gündemi |
| Acceptance criteria | Son kararlar önceki çelişen önerilerin yerini alır; slice/tam hedef ayrılır; 30 boş eklenti kaydı; belirlenmiş aktif değerleri; açık sorular görünür; kırık yerel belge linki yok |
| Testing requirements | Markdown diff, link ve katalog adet kontrolü; gameplay değişmediği için Unity testi uygulanmaz |
| Verification results | Yerel Markdown link kontrolü: 0 kırık; eklenti sayımı: 10 gümüş + 10 altın + 10 prizmatik; git diff --check son kontrolü aşağıda |
| Remaining work | Kullanıcı belge incelemesi; ayrı görevlerde uygulama ve gerçek oyun testleri |
| Handoff requirements | Handoffs/20261209-design-to-implementation.md |

## Uygulama notları

Kapsam 3 gün; yarına slice, sonra genişleme. Host devri/reconnect/turret/özel itemler slice sonrası hedef. Son düzeltmeler esas: turretlerde geçiş collision yok; shop alım sonrası slot boş; ödül hasar/süreye bağlı; wave arası varsayılan 60 sn. Açık cooldown sorusu cevaplanmadı.

İlk fetch izin nedeniyle çalışmadı. Sonraki kullanıcı izniyle fetch başarılı; HEAD ve origin/main eşit. Belgeler codex/game-design-context üzerinde paylaşılır; main merge kapsam dışında.


## Doğrulama kaydı

- Son tasarım düzeltmeleri ve 6 başlangıç aktifinin sayısal değerleri kaynak konuşmaya göre gözden geçirildi.
- Yerel Markdown bağlantıları kontrol edildi: 0 kırık bağlantı.
- Katalogda her nadirlik için 10 olmak üzere 30 boş eklenti kaydı doğrulandı.
- Markdown tablo/son satır biçimi düzeltildi; son git diff --check sonucu temiz.
- Yalnız Markdown dosyaları değişti; Unity/Play Mode/build çalıştırılmadı. Gameplay doğrulanmış veya DONE gösterilmedi.
- Belge görevi REVIEW; kullanıcı commit/push izni verdi. Paylaşım branch: codex/game-design-context.
