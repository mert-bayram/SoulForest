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

## Vertical slice uygulama sırası

Bu bölüm vertical slice görevini üstlenen agent içindir. Onaylı kapsam ve kabul ölçütleri `Context/ROADMAP.md`, mekanikler `Context/GAME_DESIGN.md`, başlangıç yetenekleri `Context/CONTENT_CATALOG.md` içindedir. Buradaki sıra bir uygulama önerisidir; tamamlanmış iş veya otomatik görev sahipliği değildir. Başlamadan önce `Context/TASKS.md` içinde benzersiz görev ID'si, sorumlu kişi ve düzenlenecek ortak sahne/prefab sahipliğini kaydet.

1. Güncel `main` üzerinden görev branch'i aç. Unity 6000.6.12f1 ile projeyi aç; Console ve derlemeyi kontrol et. NGO, Multiplayer Services/Relay ve çoklu oyuncu test paketlerini uygun sürümlerle kur; servis yapılandırmasını doğrula. Paket ve ortak arayüz değişikliklerini ilgili sahiplerle koordine et.
2. Önce en küçük ağ döngüsünü çalıştır: Host oda açar ve kod gösterir, ikinci oyuncu kodla bağlanır, ikisi aynı arenada birbirini görür ve hareket eder. Solo akış da açılır. Bu aşamayı iki Editor oyuncusuyla ve sonra ayrı bilgisayarlarda Windows build ile doğrula.
3. Tek orman açıklığını, oyuncu hareketi/koşma/zıplama/dash'i ve üç başlangıç class'ının birer karakter/silahını ekle. Knight/Broadsword, Archer/Shortbow, Mage/Wand aktiflerinin kesinleşen fayda ve yan etkilerini uygula. Henüz kararlaştırılmamış pasif, mana bedeli ve cooldown başlangıcını tasarım kararıymış gibi uydurma; engel oluşturanları görevde açıkça belirt.
4. Planlı küçük düşman gruplarını, dalga ilerlemesini ve 5. dalga boss'unu ekle. Ardından hasar, yere düşme, takım arkadaşını kaldırma ve takım yenilgisini ağ üzerinde doğrula.
5. Altın/XP paylaşımı, wave sonu level ve skill point, wave arası stat paneli ile küçük kişisel shop/eklenti havuzunu ekle. Yan Etki teması oynanışta gözlenebilir olsun. Hazırlık ve savaş geçişini test et.
6. Maç sonu istatistikleri, en az bir kalıcı geliştirme, yerel kayıt ve yeni maçta etkisini ekle. Windows build'de iki gerçek bilgisayarla tam döngüyü tekrar oyna; ardından 1 ve 4 oyunculu durumları kontrol et.

Her adımda çalışan parçayı commit/PR ile paylaş ve gerçek Editor/Play Mode/build sonucunu görev dosyasına yaz. Yetişmeyen ayrıntılar için `ROADMAP.md` önceliklerini kullan; turret, host devri, reconnect ve özel düşman itemleri ilk slice'ın koşulu değildir. `DONE` yalnız ilgili kabul ölçütleri test edildiğinde kullanılır.
