# Yol haritası

2026-12-09: Kullanıcı toplam 3 gün bulunduğunu, yarına kadar vertical slice yapılacağını, kalan sürede eklenebildiği kadar özellik ekleneceğini onayladı. “Yarın” bu kayıt tarihine göre 2026-12-10; kesin teslim saati ve jam bitiş saati TBD. Aşağıdakiler uygulama planıdır, tamamlanma raporu değildir.

## İlk hedef — vertical slice

Onaylanan kapsam:

- Windows tek orman arenası; 1–4 kişilik co-op, host ve kodla katılım, solo akış.
- Her class'tan 1 başlangıç karakteri ve 1 silah: Knight/Broadsword, Archer/Shortbow, Mage/Wand.
- Oynanabilir aktif/pasiflerde pozitif etki + yan etki; kesinleşen aktifler CONTENT_CATALOG.md'de. Pasifler ve küçük eklenti havuzunun etkileri açık tasarım işi.
- Normal düşman dalgaları ve 5. dalgada bir boss.
- Altın/XP paylaşımı, maç içi level/stat gelişimi, küçük shop/eklenti havuzu.
- Down/revive, takım yenilgisi ve maç sonu ekranı.
- Maç sonu XP'siyle en az bir kalıcı geliştirme satın alma, kayıt ve yeniden oynama.

Uygulama sırası ve işe göre okuma rehberi [DEVELOPMENT_ORDER.md](DEVELOPMENT_ORDER.md) içindedir. Agent sırayı kullanıcıya anlatır; geliştirici çalışacağı kısmı seçer. Sıra otomatik sahiplik ataması değildir; iş adıyla takip yeterlidir.

### Kabul / doğrulama ölçütleri

- Windows build'de en az iki ayrı istemci host/kodla aynı arenaya bağlanır; 1 ve 4 oyunculu durumlar da teslim öncesi test edilir.
- Üç başlangıç class'ı ve silahı oynanabilir; olumlu/olumsuz etkiler gözlenebilir; açık cooldown ve içerik kararları uygulamadan önce netleştirilmiş olur.
- Dalga akışı, 5. dalgada boss ve tekrar dalgaya geçiş çalışır; XP/altın paylaşımı ve level/stat puanı gözlenir.
- Shop/eklenti seçimi build'i değiştirir; geçişte açık menüler doğru kapanır.
- Revive ile takım arkadaşı kaldırılır; herkesin düşmesi maçı bitirir; solo kayıp çalışır.
- Sonuçtan bir kalıcı upgrade alınıp yeni maçta etkisi görülür; yeniden açılışta kayıt korunur.
- Editor/Play Mode ve uygun build/ağ testlerinin gerçek sonuçları ilgili uygulama görevlerine kaydedilir. Bu belgede sonuçlar NOT_TESTED.

## Sonraki aşama — kalan jam süresi

Onaylı tam hedefleri ekle; çalışan slice'ı bozacak kapsam büyümesinden kaçın:

- Turret satın alma, yerleştirme, taşıma, regen ve ortak tamir.
- Host devri/duraklama, reconnect, durum korunması, banka transferi ve offline sonuç ödülü.
- Public/Private lobi listesi, kick, hazır kilitleri ve ayrıntılı sonuç/lobi akışları; teslim olma oylaması.
- Ortak banka, dükkân silah listesinin (Yakında slotları) ve Şeytanın Gözü havuzunun genişlemesi.
- Karakter açma, kalıcı gelişim çeşitleri, class başına toplam 3 karakter, toplam 3 boss, farklı elite'ler.
- Özgün düşman itemleri; mantar tutma/yeme/forcefeed gibi mekanikler.
- Denge, görsel/ses, performans, build paketleme.

Tam oyun tasarımı GAME_DESIGN.md'de korunur. Slice dışındaki öğeler otomatik iptal değildir; banka ve ayrıntılı shop/lobi alt kapsamı uygulama görevleri açılırken belirlenir. Yetişmeyen özelliklerde scope azaltma yetkisi kullanıcı tarafından verildi; yapılan kesinti/erteleme görev ve tasarım kaydında açıkça gösterilmeli.

## Riskler ve sonraki iş

Host devri + reconnect + offline ödül, temel Relay bağlantısından ayrı geliştirme/test yüküdür. Sınırsız turret, düşman ölçeklemesi ve maç boyu kalan pickup'lar için performans doğrulaması gerekir; kullanıcı onayı olmadan tasarım sınırı eklenmez. Üç günde içerik sayısından önce co-op / yan etki / incremental döngüsü korunur.

Kimin hangi kısmı seçtiği ve iş durumu TASKS.md içinde tutulur; bu plan tamamlanma veya sahiplik kaydı değildir.
