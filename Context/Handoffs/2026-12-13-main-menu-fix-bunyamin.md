# Soul Forest ana menü devri

- **Dal** `MainMenuFixBunyamin`
- **Sahne** `Assets/_Game/Scenes/MainMenu.unity`
- **Unity** `6000.6.12f1`

## Dalı açma

Yeni bir çalışma kopyasında veya dalı daha önce açmadıysan:

```sh
git fetch origin MainMenuFixBunyamin:refs/remotes/origin/MainMenuFixBunyamin
git switch --track origin/MainMenuFixBunyamin
git lfs pull
```

Dal zaten yereldeyse `git switch MainMenuFixBunyamin` ile geç ve `git pull --ff-only origin MainMenuFixBunyamin` ile güncelle. Mevcut yerel değişikliklerin varsa ayrı bir çalışma kopyası kullan.

## Akış ve kaynaklar

- İlk ekranda altın plaket oyuncu adı alanı. Alan boşken **Oyuncu adı** gösterir. **Oyna** için bir isim gerekir.
- İlk **Oyna** düğmesi **Oyna**, **Kodeks** ve **Geri** ekranını açar. İkinci **Oyna** oyun modu seçimine geçer. **Geri** ve **Esc** bir önceki ekrana döner.
- İki başlangıç ekranında **Soul Forest** yazısı mezar taşının altında. **Ayarlar**, sağ alt yandaki dişliyle açılır ve geri dönünce açıldığı ekrana gelir.
- Satır düzeni `Assets/_Game/UI/MainMenu/MainMenu.uxml` içinde. Mezar taşının iç yüzüne göre grup hizası `MainMenu.uss` içindeki `.main-menu__panel--landing` dolgusuyla, taş düğmelerin yazı hizası `.menu-slab` dolgusuyla ayarlanır. Dişli, panelle aynı satırın alt kenarına hizalanır.
- Düğme grafikleri `MenuSkin.cs` tarafından kırpılır ve en-boy oranları korunur. Ayarlar simgesi `Assets/_Game/Art/UI/setting.png` dosyasıdır. Özgün çizim `codex/gorsel-assetler` dalındaki `Gorsel-Assetler/setting.png` dosyasından alındı.

## Doğrulama

Yapı ve dosya referansları kaynakta kontrol edildi. Cloud ortamında geçerli Unity lisansı bulunamadığından Play Mode doğrulanamadı. Unity’de **MainMenu** sahnesini 16:9 Game View ile çalıştırıp boş ve dolu plaket, her iki ekrandaki yazı hizası, dişlinin tıklanabilirliği ve **Geri** akışını kontrol et. Ardından daha dar bir Game View boyutunda panel ve dişlinin görünür kaldığını kontrol et.
