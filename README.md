# SoulForest

**Windows · 1–4 oyuncu · Birinci şahıs · Dalga tabanlı hayatta kalma**

Dolunayın aydınlattığı bir orman açıklığında, ağaçların arasından gelen yaratıklara karşı tek başına ya da arkadaşlarınla diren. Her beşinci dalgada ormanın boss’u gelir. Takımda ayakta kalan son oyuncu da düştüğünde maç biter.

SoulForest, **Yan Etki** temasıyla bir oyun maratonunda geliştirildi. Dalgalar arasında Şeytanın Gözü’ne altın vererek üç anlaşmadan birini seçebilirsin. Her anlaşma bir güç ve onunla birlikte bir bedel getirir. Hangi bedeli göze alacağını takımının o anki durumuna göre seç.

## Sınıfını seç

| Sınıf | Başlangıç silahı | Oynanış |
| --- | --- | --- |
| Knight | Doublesword | Düşmanların arasına gir, kalkanla hasarı azalt ve dönerek çevreni temizle. |
| Mage | Frieren Asası | Alan hasarı veren ateş topları fırlat. Güçlendiğinde büyülerin daha fazla mana harcar. |
| Archer | Icebow | Yakındaki hedeflere hızlı oklar at. Uzak hedefler için yayı tam gererek menzili ve hasarı artır. |

## Bir maç nasıl ilerler?

1. **Ormanı savun.** Takımınla altın ve deneyim topla. Düşen arkadaşlarını yanlarına gidip etkileşim tuşunu basılı tutarak kaldır.
2. **Dalga arasında hazırlan.** Statlarını artır, silahlarını geliştir, taret kur veya Şeytanın Gözü ile anlaş. Ortak bankadan takım arkadaşlarına altın aktarabilirsin.
3. **Bir sonraki dalgaya geç.** Herkes hazır olduğunda bekleme süresi erken biter. Her dalgaya tam canla başlarsın.
4. **Tekrar dene.** Maç sonunda kazandığın kalıcı deneyimi yeni denemeler için geliştirmelere harca.

## Oynamaya başla

Ana menüden tek oyunculu bir oyun başlatabilir ya da bir oda oluşturabilirsin. Arkadaşların oda koduyla katılabilir. Herkese açık odalar maç arama ekranında görünür. Çevrim içi maçlarda oyunculardan biri sunucu görevini üstlenir.

| Varsayılan tuş | Eylem |
| --- | --- |
| WASD / Boşluk | Hareket / Zıplama |
| Sol Ctrl / Sol Shift | Atılma / Çömelme ve kayma |
| Sol tık | Saldırı. Okçuyla basılı tutup bırakınca ok atılır. |
| Sağ tık | Okçuyla nişan alma |
| Q / E | Sınıf yeteneği / Silah yeteneği |
| F / H | Etkileşim / Taret taşıma |
| B / R | Mağaza / Hazır ol |

## Unity ile çalıştırma

**Unity 6000.6.12f1** ve **Git LFS** gerekir. Proje Universal Render Pipeline, Netcode for GameObjects ve Unity Relay kullanır.

```bash
git lfs install
git clone https://github.com/mert-bayram/SoulForest.git
cd SoulForest
git lfs pull
```

Unity Hub üzerinden `SoulForest` klasörünü aç. Paketler yüklendikten sonra [MainMenu](Assets/_Game/Scenes/MainMenu.unity) sahnesini açıp **Play** düğmesine bas. Arena sahnesi [ForestArena](Assets/_Game/Scenes/ForestArena.unity) içinde bulunur. Çevrim içi testler için Unity Gaming Services bağlantısı ve Relay erişimi gerekir.

## Katkıda bulunanlar

[@mert-bayram](https://github.com/mert-bayram) · [@BeraFikret](https://github.com/BeraFikret) · [@HamerOfficial](https://github.com/HamerOfficial) · [@fatmaadanc](https://github.com/fatmaadanc) · Enes Burak Yazan

## Müzik, ses ve yazı tipi

Müzikler ekip tarafından bestelendi. Ses efektlerinde [Kenney](https://kenney.nl/assets) ve [rubberduck](https://opengameart.org/content/80-cc0-rpg-sfx) tarafından yayımlanan CC0 paketleri kullanıldı. [MedievalSharp](Assets/_Game/Fonts/MedievalSharp/OFL.txt) yazı tipi SIL Open Font License kapsamındadır.
