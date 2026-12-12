# Unity–Codex ekip kurulumu

## Yeni klonda oyun modelleri

Unity’yi açmadan önce depo dizininde `git lfs install --local` ve `git lfs pull` çalıştırın. `git lfs ls-files` çıktısında model ve dokuların yanında `*` görünür. Zemin modeli işaretçi olarak kalırsa Unity `plane.fbx` dosyasını içe aktaramaz ve ForestArena’da düşman doğumu durabilir.

## Doğrulanan ortam (2026-12-09)

- Unity Editor 6000.6.12f1, Unity CLI 1.3.0.
- Resmî unity@unity-agent-plugin 0.1.10-beta kurulu ve enabled.
- Ek unity-pipeline skill'i kullanıcı düzeyinde kurulu (kaynak commit 47a7723ca7f8d4e8fccd26eeb9bb98ab29716ae3).
- Projede com.unity.pipeline 1.0.1; Packages/manifest.json ve packages-lock.json ile paylaşılır.
- CLI ile batchmode Editor ready doğrulandı. C# değerlendirme Editor sürümünü ve isCompiling=false sonucunu döndürdü. Batchmode başlangıcında aktif sahne boş (0 root); oyun sahnesi veya gameplay testi yapılmadı.
- Console: 0 hata, 0 uyarı; compilationFailed=false. Test Editor'ü sonra kapatıldı.
- MCP ayrıca yapılandırılmadı: shell erişimi olan Codex için resmî skill doğrudan CLI öneriyor.
- Kullanılan referanslar: unity-cli.md, references/integration-advanced.md, references/projects-templates.md; unity-pipeline/SKILL.md.
- Plugin lisansı Unity Companion License; Pipeline LICENSE.md: Unity Terms of Service. Dış oyun asset'i eklenmedi.

## Her ekip üyesinin bilgisayarında

Proje paketleri Git ile gelir; CLI ve agent plugin her bilgisayara ayrı kurulur:

~~~powershell
winget install --id Unity.CLI --exact
codex plugin marketplace add Unity-Technologies/unity-agent-plugin
codex plugin add unity@unity-agent-plugin
unity skill install codex --skill unity-pipeline
~~~

Yeni terminal ve yeni Codex oturumu açın. Projeyi Unity 6000.6.12f1 ile açıp import/derleme bitmesini bekleyin. Farklı kurulum sürümü çıkarsa ekip sürümlerini karşılaştırın; Editor sürümünü değiştirmeyin.

Proje klasöründen:

~~~powershell
unity --version
codex plugin list --marketplace unity-agent-plugin --json
unity status --project-path .
unity command editor status --caller plugin --skill unity-cli --project-path .
unity command console status --caller plugin --skill unity-cli --project-path .
~~~

Windows uygulama alias'ı PATH'de henüz görünmüyorsa yeni terminal açın. Bu bilgisayardaki doğrulamada kullanıcı WindowsApps/unity.exe alias'ı kullanıldı.

## Çalışma kuralı

Her agent yalnız kendi checkout/Editor'ünü hedefler; --project-path ile açıkça seçin. Aynı Editor'e aynı anda birden fazla yazan agent bağlamayın. Kod düzenlemelerini dosya üzerinden, sahne/prefab değişikliklerini Editor komutları üzerinden yapın. Console'u temizlemeyin; hata ve uyarıları okuyun. Paket bağlantısı gameplay doğrulaması değildir.

Plugin'in becerileri yeni Codex oturumunda yüklenir. Hâlihazırda açık oturum otomatik yenilenmezse Codex'i yeniden açın. API anahtarı, bağlantı token'ı ve yerel kullanıcı ayarları repoya eklenmez.

## Kaynaklar

- https://docs.unity.com/en-us/ai/unity-plugin/codex
- https://docs.unity.com/en-us/unity-cli/use-unity-cli
- https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package

Branch: codex/unity-ai-integration, tasarım commit'i 71d2dfd üzerine kuruldu. Oyun kodu veya NGO/Relay bu görevde eklenmedi.
