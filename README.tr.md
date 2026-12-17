# SoulForest

[English](README.md) · **Türkçe**

[Windows x64 için indir](https://github.com/mert-bayram/SoulForest/releases/latest) · [Kontroller](#kontroller) · [Teknik bilgiler](#teknik-bilgiler)

SoulForest, 1–4 oyuncu için tasarlanmış, birinci şahıs bakış açısıyla oynanan bir hayatta kalma oyunudur. Oyun, takım çalışmasını (co-op) maçtan maça devam eden kademeli gelişimle (incremental) birleştirir. Oyunun ilk sürümünü **Bursa Game Jam 2026**’da iki günde geliştirdik. SoulForest, etkinlikte **En İyi Müzik** ödülünü aldı.

## Yan Etki

Ay ışığının aydınlattığı bir orman açıklığında, tek başınıza veya en fazla üç arkadaşınızla sonsuz düşman dalgalarına karşı savaşırsınız. Her beşinci dalgada bir boss karşınıza çıkar. Oyunda **3 sınıf, 9 silah ve 63 eklenti** bulunur.

Etkinliğin *Yan Etki* teması, dalgalar arasında yaptığınız anlaşmalarda kendini gösterir. Şeytanın Gözü’ne altın ödediğinizde üç eklentiden birini seçersiniz. Bazı seçimlerin bedelini tüm takım öder. Örneğin *Kurt Çağrısı* verdiğiniz hasarı %20 artırır, ancak boss dalgaları dışında her dalgada takımın karşısına fazladan bir elit düşman çıkar.

- **Dalga sırasında** son vuruşu kimin yaptığına bakılmaksızın altın ve deneyim tüm takıma paylaştırılır. Yere düşen arkadaşlarınızı kaldırarak savaşa devam edebilirsiniz. Herkes yere düştüğünde maç biter.
- **Dalgalar arasında** yetenek puanlarınızı harcayabilir, silahlarınızı geliştirebilir ve taret yerleştirebilirsiniz. Takım arkadaşlarınızın ihtiyaç duyduğu altını ortak bankaya yatırabilirsiniz.
- **Maçtan sonra** kazandığınız kalıcı deneyimi sonraki maçlarda da geçerli olacak geliştirmelere harcayabilirsiniz. Oyun bu ilerlemeyi bilgisayarınıza kaydeder.

## Windows’ta oynama

[Son sürümün](https://github.com/mert-bayram/SoulForest/releases/latest) **Assets** bölümünden Windows x64 ZIP dosyasını indirin. Arşivin tamamını bir klasöre çıkarıp `SoulForest.exe` dosyasını çalıştırın. Oyun dosyalarını aynı klasörde tutun.

SoulForest, sistem dili Türkçe ise Türkçe, diğer durumlarda İngilizce açılır. **Ayarlar → Dil** bölümünden dili değiştirebilir veya **Sistem dili** seçeneğine dönebilirsiniz. Oyun tercihinizi bu bilgisayarda saklar.

**Oyuncu adı** alanını doldurun ve **Oyna → Oyna** yolunu izleyin.

| Oyun modu | Menü adımları |
| --- | --- |
| Tek oyunculu | Sınıfınızı seçip **Tek oyunculu** düğmesine basın. |
| Maç oluşturma | **Çok oyunculu → Maç oluştur** yolunu izleyin. Açık veya özel oda seçin, **Lobiyi oluştur** düğmesine basın ve kodu paylaşın. |
| Maça katılma | **Çok oyunculu → Maça gir** yolunu izleyin. Listeden açık bir oda seçin veya oda kodunu girip **Katıl** düğmesine basın. |

Çevrimiçi oynarken takım arkadaşlarınızla aynı sürümü kullanın. Lobide sınıfınızı seçip **Hazırım** düğmesine basın. Herkes hazır olduğunda maç başlar.

## Kontroller

| Tuş | İşlev |
| --- | --- |
| WASD / Boşluk | Hareket / Zıplama |
| Sol Ctrl / Sol Shift | Atılma / Çömelme veya kayma |
| Sol fare tuşu | Saldırı. Yayı germek için basılı tutun, oku atmak için bırakın. |
| Sağ fare tuşu | Yayla nişan alma |
| Q / E | Sınıf yeteneği / Silah yeteneği |
| F | Etkileşim, takım arkadaşını kaldırma veya taret tamiri |
| H | Taret taşıma |
| B / R | Mağazayı açıp kapatma / Dalgalar arasında hazır durumunu değiştirme |

Ayarları değiştirmek veya ana menüye dönmek için mağazayı açıp çark simgesine tıklayın.

## Teknik bilgiler

SoulForest, **C#**, **Unity 6000.6.12f1** ve **Universal Render Pipeline** kullanır. Windows sürümü x86-64 mimarisi için derlenir.

| Sistem | Uygulama |
| --- | --- |
| [Ağ altyapısı](Assets/_Game/Network) | Oyunculardan biri maça ev sahipliği yapar. Netcode for GameObjects oyun durumunu eşitler. Unity Multiplayer Services, oyuncuları Relay üzerinden bağlar. Ev sahibi ayrılırsa başka bir oyuncu görevi devralabilir ve mevcut dalga yeniden başlayabilir. |
| [Dalga yönetimi](Assets/_Game/Enemies/WaveDirector.cs) | Düşmanların ortaya çıkışını, boss dalgalarını ve takım eklentilerinin sonraki dalgalara etkisini ev sahibinin bilgisayarı yönetir. |
| [İlerleme](Assets/_Game/Economy) | Silahlar, eklentiler ve ortak banka maç boyunca geçerlidir. Kalıcı geliştirmeler oyuncunun bilgisayarında saklanır. |

### Kaynak koddan çalıştırma

1. [Projenin kullandığı Unity Editor sürümünü](ProjectSettings/ProjectVersion.txt) ve [Git LFS](https://git-lfs.com/) aracını kurun.
2. Depoyu klonlayıp büyük dosyaları indirin.

   ```sh
   git lfs install
   git clone https://github.com/mert-bayram/SoulForest.git
   cd SoulForest
   git lfs pull
   ```

3. Projeyi Unity Hub üzerinden açın. Paketlerin yüklenmesini ve dosyaların içe aktarılmasını bekleyin.
4. [MainMenu](Assets/_Game/Scenes/MainMenu.unity) sahnesini açıp **Play** düğmesine basın. Maç başladığında oyun [ForestArena](Assets/_Game/Scenes/ForestArena.unity) sahnesini yükler.

Windows için derleme almak üzere **File → Build Profiles** menüsünden **Windows** platformunu ve **x86-64** mimarisini seçin. Sahne listesinde **MainMenu** ilk, **ForestArena** ikinci sırada olmalıdır.

## Ses ve yazı tipi

Oyunun müzikleri SoulForest için bestelendi. Ses efektlerinde [Kenney](https://kenney.nl/assets) ve [80 CC0 RPG ses efekti paketi](https://opengameart.org/content/80-cc0-rpg-sfx) kaynaklarından yararlanıldı. [MedievalSharp](Assets/_Game/Fonts/MedievalSharp/OFL.txt) yazı tipi SIL Open Font License kapsamında dağıtılır.
