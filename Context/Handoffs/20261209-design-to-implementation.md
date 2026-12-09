# Handoff: Tasarımdan vertical slice uygulamasına

| Alan | Değer |
| --- | --- |
| Tarih | 2026-12-09 |
| İlgili görev | TASK-20261209-design-context-f6b2 |
| Gönderen / alan | Codex belge oturumu / henüz atanacak uygulama sahipleri |
| Değişen dosyalar | GAME_DESIGN, CONTENT_CATALOG, ROADMAP, ARCHITECTURE, DECISIONS, CURRENT_STATE, CONTRACTS gündemi, görev/index ve giriş belgeleri |
| Tamamlanan | Kullanıcı kararları yerel Markdown'a aktarıldı; gameplay uygulanmadı |
| Contract etkisi | API/imza tanımlanmadı veya değiştirilmedi; koordinasyon ihtiyaçları kayıtlı |
| Alıcının yapması gereken | Önce AGENTS ve başlangıç context'i; sonra görevine ilgili tasarım/katalog; sahipli uygulama görevi açıp gerekli contract'ı koordine et |
| Açık risk | Fetch kullanıcı izniyle başarılı, başlangıç main güncel; host devri/offline ödül teknik çözümü açık |

## Öncelik

ROADMAP.md'deki slice: 1–4 co-op, 3 başlangıç karakteri/silahı, yan etkiler, wave + 5. wave boss, ödül/stat/shop, revive/yenilgi, bir kalıcı upgrade ve ikinci maç. Diğer hedefleri otomatik olarak ilk güne eklemeyin.

## Uygulama öncesi çöz

- Archer Q dışındaki cooldown başlangıcı; Wand mana bedeli/sıfır mana kullanımı.
- Üç karakter/silahın eksik pasifleri ve küçük eklenti havuzunun pozitif/negatif etkileri.
- Normal dalga bitişi ve gerekli denge değerleri.
- Multiplayer paket sürümleri, servis konfigürasyonu, otorite ve kalıcı kimlik contract'ları. NGO/Relay henüz kurulmadı.
- Host devri ve bağlantısız oyuncuya sonuç teslimi yerel kayıtla kendiliğinden çözülmüş değildir; slice sonrası teknik çalışma.

## Eski kararları geri getirmeyin

Turret geçiş engellemez; üst üste yerleşmez. Knight sağ tık blok yok. Shop satın alım sonrası slot boş. Wave arası 60 sn (10–120, adım 5). Maç sonu XP/MVP kill yerine gerçek düşman hasarı ve aktif wave'de ayakta süre. 30 sn yeniden bağlanma sınırı değil, kişisel altının bankaya aktarılma süresidir.
