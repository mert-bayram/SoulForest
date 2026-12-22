# SoulForest

[English](README.md) · **Türkçe**

[Fragmanı izle](https://www.youtube.com/watch?v=g9hA5-JIu0Q) · [Windows x64 için indir](https://github.com/mert-bayram/SoulForest/releases/latest) · [Teknik bilgiler](#teknik-bilgiler)

SoulForest, 1–4 oyuncu için tasarlanmış, birinci şahıs bakış açısıyla oynanan bir hayatta kalma oyunudur. Oyun, takım çalışmasını (co-op) maçtan maça devam eden kademeli gelişimle (incremental) birleştirir. Oyunun ilk sürümünü **Bursa Game Jam 2026**’da iki günde geliştirdik. SoulForest, etkinlikte **En İyi Müzik** ödülünü aldı.

SoulForest Türkçe ve İngilizce olarak oynanabilir.

[![SoulForest fragmanını YouTube’da izle. Büyücü orman açıklığında altıncı dalgaya karşı savaşıyor.](docs/screenshots/mage.png)](https://www.youtube.com/watch?v=g9hA5-JIu0Q)

## Yan Etki

Ay ışığının aydınlattığı bir orman açıklığında, tek başınıza veya en fazla üç arkadaşınızla sonsuz düşman dalgalarına karşı savaşırsınız. Her beşinci dalgada bir boss karşınıza çıkar. Oyunda **3 sınıf, 9 silah ve 63 eklenti** bulunur.

Etkinliğin *Yan Etki* teması, karakterinizi geliştirirken yaptığınız seçimlere yansır. Size avantaj sağlayan bir eklenti, bir sonraki dalgayı tüm takım için zorlaştırabilir.

- **Dalga sırasında** düşmanlarla savaşır ve hayatta kalmaya çalışırsınız.
- **Dalgalar arasında** ekipmanınızı geliştirir ve bir sonraki mücadeleye hazırlanırsınız.
- **Maçlar arasında** kalıcı geliştirmelerle güçlenerek sonraki maçlara avantajlı başlarsınız.

<p align="center">
  <a href="docs/screenshots/knight.png"><img src="docs/screenshots/knight.png" width="49%" alt="Şövalye tırpanıyla boss saldırısını karşılıyor"></a>
  <a href="docs/screenshots/archer.png"><img src="docs/screenshots/archer.png" width="49%" alt="Okçu orman açıklığında uzaktan nişan alıyor"></a>
</p>

## Windows’ta oynama

[Son sürümün](https://github.com/mert-bayram/SoulForest/releases/latest) **Assets** bölümünden Windows x64 ZIP dosyasını indirin. Arşivin tamamını bir klasöre çıkarıp `SoulForest.exe` dosyasını çalıştırın. Oyun dosyalarını aynı klasörde tutun.

## Teknik bilgiler

SoulForest, **C#** ile **Unity 6000.6.12f1** üzerinde geliştirildi. Görüntü işleme için **Universal Render Pipeline** kullanılıyor. Windows sürümü x86-64 mimarisi için derleniyor.

### Çok oyunculu yapı ve oturum kurtarma

[GameSession](Assets/_Game/Network/GameSession.cs), oyuncuları Unity Multiplayer Services ve Relay üzerinden birbirine bağlar. Oyunculardan birinin bilgisayarı sunucu görevini üstlenir. [WaveDirector](Assets/_Game/Enemies/WaveDirector.cs), Netcode for GameObjects ile dalga akışını tüm istemcilerde eşitler.

Sunucu, [sıkıştırılmış maç kayıtlarını](Assets/_Game/Network/GameSession.Recovery.cs) istemcilerle paylaşır. Sunucu görevini başka bir oyuncu devralırsa [maçı son kayıttan sürdürebilir](Assets/_Game/Enemies/WaveDirector.Recovery.cs).

### Savaş ve animasyon

Sunucu [saldırıları doğrular ve hasarı hesaplar](Assets/_Game/Combat/KnightCombat.cs). Her istemci, ağ üzerinden paylaşılan zamanlama bilgisiyle silah animasyonlarını kendi cihazında oynatır. [Karakter animasyon sistemi](Assets/_Game/Player/MaviMotion.cs), hareket ve savaş durumuna göre karakterin pozunu gerçek zamanlı olarak hesaplar. Böylece saldırı animasyonları karakterin hareketiyle uyumlu görünür.

### Kalıcı kayıtlar ve dil desteği

- [Kalıcı ilerleme sistemi](Assets/_Game/Economy/PersistentProgress.cs), geliştirmeleri çok oyunculu oturum kaydından ayrı olarak Unity PlayerPrefs içinde JSON biçiminde saklar.
- [GameLocaleSelector](Assets/_Game/UI/GameLocaleSelector.cs) her cihazda kullanılacak dili belirler. Arayüz, metinleri Unity Localization aracılığıyla [Türkçe ve İngilizce metin tablolarından](Assets/_Game/Localization) okur.
- [Editör testleri](Assets/_Game/Tests/Editor) temel oyun sistemlerinin işleyişini ve birbirleriyle etkileşimini doğrular.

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
