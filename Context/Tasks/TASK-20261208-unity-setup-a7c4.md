# Görev: Unity başlangıç projesi

| Alan | Değer |
| --- | --- |
| Task ID | TASK-20261208-unity-setup-a7c4 |
| Title | Unity başlangıç projesini mevcut depoya ekle |
| Owner | Codex (AI) |
| Contributors | NONE |
| Status | REVIEW |
| Priority | HIGH |
| Objective | Mevcut public Walogamejam deposunu Unity'de açılabilir ve AI ekip çalışmasına uygun hale getirmek |
| Scope | Universal 3D proje dosyaları, Git ignore/LFS kuralları, ortak proje kayıtları |
| Out of scope | Oyun mekaniği, tema, hedef platform ve build |
| Dependencies | Unity 6000.6.12f1 |
| Relevant contracts | NONE |
| Expected files or systems | Assets, Packages, ProjectSettings, .gitignore, .gitattributes, Context |
| Acceptance criteria | Repo kökünde Unity projesi açılır; üretilen cache dosyaları Git'e girmez; doğru public origin'e gönderilir |
| Testing requirements | Unity Editor açılışı ve Git durum/remote kontrolü |
| Implementation notes | Oyun içeriği henüz kararlaştırılmadı. İnsanlar hedef/test/review, AI agent'ları geliştirme yapar. |
| Verification results | Unity 6000.6.12f1 batchmode açılışı, paket yükleme ve script derlemesi başarılı; `Library/` ve `Temp/` Git ignore kontrolünden geçti; `origin` doğru depoyu gösteriyor |
| Remaining work | Daldaki değişiklikleri GitHub'a gönderip PR ile ana dala birleştir |
| Handoff requirements | Ekip aynı Unity Editor sürümünü kullanmalı |
