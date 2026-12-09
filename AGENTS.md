# AI çalışma protokolü

Bu repository sayısı önceden sınırlanmamış geliştiriciler ve bağımsız AI agent'ları için ortak, sürümlü proje hafızasıdır. Önceki sohbetler veya yerel hafıza ortak bilgi sayılmaz. Oyun motoru Unity 6000.6.12f1 olarak seçildi. Tema Yan Etki; Windows için 1–4 oyunculu co-op/incremental tasarım ve vertical slice kapsamı Context/GAME_DESIGN.md ile Context/ROADMAP.md içinde kayıtlıdır. Gameplay uygulama görevlerinin sahipleri henüz atanmadı.

## AI ile geliştirme

- Oyun kodu, sahneler, asset düzenlemeleri ve proje belgeleri AI agent'ları tarafından hazırlanır. İnsan ekip üyeleri hedefleri belirler, işi koordine eder, sonucu test eder ve değişiklikleri gözden geçirir.
- Her agent işe başlamadan önce bu dosyayı ve ilgili `Context/` kayıtlarını okur; yaptığı değişiklikleri aynı depoda commit/PR ile paylaşır. Sohbet geçmişini tek başına ortak karar kaynağı saymaz.
- AI tarafından üretilen kod ve asset'ler Unity Editor açılışı veya uygun bir testle doğrulanmadan `DONE` sayılmaz. Kullanılan dış asset ve lisans bilgilerini ilgili görevde kaydedin.

## Oturum başlangıcı

1. `AGENTS.md`, `Context/INDEX.md`, `Context/CURRENT_STATE.md` ve `Context/TASKS.md` dosyalarını oku.
2. `git status --short --branch`, `git branch -vv` ve `git remote -v` ile yerel durumu kontrol et. Uygunsa `git fetch` yapıp uzak branch ile farkı incele; fetch yerel branch'i güncellemez.
3. Görevi, Task ID'sini ve sahibini belirle. `INDEX.md` yardımıyla yalnızca ilgili bağlam dosyalarını, ardından ilgili kaynak kodu oku.
4. Eksik veya çelişkili bilgi varsa geliştirmeden önce kullanıcıya bildir.

## Bilginin kaynağı

- Uygulanmış davranış için kaynak kod; onaylı tasarım hedefi için `GAME_DESIGN.md`; teknik kararlar için `DECISIONS.md`; sistemler arası arayüzler için `CONTRACTS.md` esas alınır. Çelişkiyi raporla, sessizce çözme.
- Planlanan, uygulanmış ve doğrulanmış durumları ayır. Test edilmemiş işi doğrulanmış gösterme. Repo dışı kararları ortak karar sayma.
- Bütün context dosyalarını her görevde okuma veya değiştirme. Değişen kodla ilişkili context'i mümkünse aynı commit'te tut.

## Sahiplik ve entegrasyon

- Her görevin benzersiz ID'si ve bir sorumlu sahibi olmalı; katkıda bulunanlar ayrıca yazılabilir. Ekip büyüklüğüne veya sabit geliştirici kodlarına dayalı ID kullanma. Atanmış işi veya başka geliştiricinin sistemini izinsiz üstlenme; kapsam dışı refactoring ve gereksiz bağımlılık ekleme.
- Ortak dosya ve birden fazla sistemi etkileyen işleri ilgili bütün sahiplerle koordine et. Sahiplik erişim kilidi değildir.
- Public interface, imza, event, veri yapısı, enum, ortak sınıf, bağımlılık ve iletişim değişikliklerini `CONTRACTS.md` üzerinden koordine et. Breaking change için ihtiyacı ve etkilenen sistemleri yaz, öneri olarak kaydet, kullanıcı onayı ve ekip koordinasyonu sonrası uygula; ardından contract ve sistem belgelerini güncelle.

## Görev bitişi

Değişiklikleri incele; mümkünse Unity Editor açılışı, Play Mode veya build/test çalıştır ve sonucu kaydet. Yalnız etkilenen görev, sistem, durum, karar, hata ve handoff dosyalarını güncelle. Başka geliştiricileri etkileyen değişiklik için handoff oluştur. `DONE` yalnız kabul ölçütleri karşılanınca kullanılır.

## Kapsam ve mekanik değişiklikleri

İlk oyun kapsamı ve mekanikleri belirlendiğinde uygulamaya başlanabilir; bu kararlar Game Jam boyunca değiştirilebilir. Yeni, değişen veya çıkarılan mekaniği `GAME_DESIGN.md` ve ilgili görevde kaydet; çalışan core loop, takvim, sistemler ve contract'lar üzerindeki etkisini hızlıca değerlendir. Gerekli sahiplerle koordine edip önceliği yeniden belirle. Yalnız planlananı uygulanmış gösterme; değişiklik doğrulanınca mevcut durumu güncelle. Ayrıntılı akış `WORKFLOW.md` içindedir.

## Git güvenliği

Başlamadan önce status kontrol et. Kullanıcının commit edilmemiş değişikliklerini silme. Yetkisiz force push, hard reset, branch silme, commit, push veya merge yapma. Çakışmaları anlamadan çözme. Secret veya credential commit etme. Güncel olmayan context riskini bildir. Pull, merge ve rebase öncesinde yerel değişiklikleri ve yetkiyi dikkate al.

## Game Jam önceliği

Çalışan oyun > temel gameplay loop > sistem uyumu > stabilite > teslim tarihi > sürdürülebilirlik > ek özellik/polish. Gereksiz karmaşıklık, erken optimizasyon ve kapsam büyümesinden kaçın.
