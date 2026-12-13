# İçerik kataloğu

Bu dosya GAME_DESIGN.md'nin içerik ekidir; onaylı değerleri ve boş yer tutucuları tutar. 2026-12-09: tamamı PLANNED, henüz Unity asset'i veya çalışan yetenek değildir. İsimler geçici; görsel/model/lisans seçimi yapılmadı.

## Kesinleşen başlangıç aktifleri

| ID / geçici ad | Pozitif etki ve sunum | Negatif etki | Süre / cooldown |
| --- | --- | --- | --- |
| CHAR-KNIGHT-01 / Character Ability 1 | Çevrede 3 küçük kalkan simgesi; alınan hasar %80 azalır | Verilen hasar %20 azalır | Etki 8 sn, cooldown 12 sn; cooldown başlangıcı açık |
| CHAR-ARCHER-01 / Character Ability 4 | Hareket hızı +%50; tüm dash hakları anında dolar; dash yenilenmesi 2 sn | Güçlenme biter bitmez 5 sn hareket hızı normalin %50'si | Güçlenme 10 sn; bittiğinde 15 sn cooldown başlar, ilk 5 sn yavaşlamayla örtüşür |
| CHAR-MAGE-01 / Character Ability 7 | Verilen tüm hasar +%50 | Tüm mana bedelleri +%30 | Etki 8 sn, cooldown 12 sn; başlangıcı açık |
| WPN-BROADSWORD / Weapon Ability 1 | İki elle kılıç kaldırıp yere vurma; darbe alanında basit düşmanları tek vuruşta öldürecek hasar | Vuruştan sonra 1 sn hareket ve dash kullanılamaz | Cooldown 5 sn; alan/hasar ve vuruş zamanlaması açık |
| WPN-SHORTBOW / Weapon Ability 5 | Projectile speed çok artar, oklar mermi gibi neredeyse anında ulaşır; hitscan kararı değildir | Ok menzili %50 azalır; hasar azaltımı yok | Etki 4 sn, cooldown 4 sn; başlangıcı açık |
| WPN-WAND / Weapon Ability 9 | Takımyıldız manayı doldurur ve 25 m içindeki hedeflere sırayla üç yıldız atar | Kullanım sırasında 1 sn hareket edilemez; hasar azaltımı yok | Kullanım kilidi 1 sn, cooldown 10 sn; genel başlangıç kuralı açık |

Q ve E mana tüketir; normal saldırı ücretsizdir. Mana bedelleri ve Wand E'nin sıfır manada kullanılabilirliği ayrıca netleştirilecek. Knight kalkanları görsel simgedir; 3 tüketilebilir kalkan yükü tanımlanmadı. Mage Q, turret'in kendi statlarını kullanma kararını sessizce değiştirmez.

## Karakter yer tutucuları

Başlangıç karakterleri class'ın ilk karakteridir. Aşağıdaki eşleme içerik kayıtlarını ayırır; henüz asset/nihai isim onayı değildir. Aynı class'ta animasyonlar ortak, stat/pasif/aktif/görünüş farklıdır.

| ID | Class / geçici ad | Aktif | Cooldown | Pasif / başlangıç silahı |
| --- | --- | --- | --- | --- |
| CHAR-KNIGHT-01 | Knight / Garen | Character Ability 1; yukarıdaki kalkan | 12 sn | Character Passive 1: TBD / Doublesword (`WeaponKind.Broadsword`) |
| CHAR-KNIGHT-02 | Knight / Dante | Character Ability 2: TBD | 5 sn yer tutucu | Character Passive 2: TBD / TBD |
| CHAR-KNIGHT-03 | Knight / Gus | Character Ability 3: TBD | 5 sn yer tutucu | Character Passive 3: TBD / TBD |
| CHAR-ARCHER-01 | Archer / Ishida | Character Ability 4; yukarıdaki hız/dash | 15 sn, etki sonrası | Character Passive 4: TBD / Shortbow |
| CHAR-ARCHER-02 | Archer / Ashe | Character Ability 5: TBD | 5 sn yer tutucu | Character Passive 5: TBD / TBD |
| CHAR-ARCHER-03 | Archer / Mia | Character Ability 6: TBD | 5 sn yer tutucu | Character Passive 6: TBD / TBD |
| CHAR-MAGE-01 | Mage / Gandalf | Character Ability 7; yukarıdaki hasar/mana | 12 sn | Character Passive 7: TBD / Wand |
| CHAR-MAGE-02 | Mage / Harry Potter | Character Ability 8: TBD | 5 sn yer tutucu | Character Passive 8: TBD / TBD |
| CHAR-MAGE-03 | Mage / Bilgecan Dede | Character Ability 9: TBD | 5 sn yer tutucu | Character Passive 9: TBD / TBD |

## Silah yer tutucuları

| ID | Silah | Aktif | Cooldown | Pasif |
| --- | --- | --- | --- | --- |
| WPN-BROADSWORD | Knight Doublesword (başlangıç silahı; model 2026-12-12: Mert’in `Weapons/Models/weaponbundle.fbx` → `weaponbundle/Doublesword.prefab`, kendi boyu 2,0 m; oyunda 1,5 m: ölçek yalnız tutuşta, Player.prefab `Sword Grip/Doublesword Grip` ve pickup `Doublesword` kabı ×0,7509; kabza ortası tutuş noktasında; `WeaponKind.Broadsword`. Eski `Doublesword.fbx` ve `Broadsword.fbx` projede duruyor, kullanılmıyor) | Weapon Ability 1; üçüncü şahısta 360° dönerek çoklu alan saldırısı (1,5 sn, 0,25 sn’de bir 28 × abilityPower, 2,5 m yarıçap, hareket serbest; normal menzil 2,5 m) | 5 sn | Weapon Passive 1: TBD |
| WPN-KATANA | Knight Katana (dükkân Silahlar sekmesi 2. kartı, 400 altın; Sv.1→5 yükseltme "Dükkân silahları"; model: `weaponbundle/Katana.prefab`, oyunda 0,94 m, tutuş `Sword Grip/Katana Grip` ×0,6977; eski `Katana.fbx` kullanılmıyor; `WeaponKind.Katana`) | E: sağa yatık şarjlı, sola hafif çapraz aşağı ani darbe + geniş kısa menzilli kesik dalgası (Sv.1: yakın 60–130, dalga 41–75 × abilityPower, 7,5 m menzil, 6,4 m genişlik; seviye başına +%20 yakın, +%25 dalga, +0,8 m menzil, +0,5 m genişlik; engelde durur) | 5 sn | Weapon Passive 2: TBD |
| WPN-SCYTHE | Knight Scythe | Weapon Ability 3: TBD | 5 sn yer tutucu | Weapon Passive 3: TBD |
| WPN-LONGBOW | Archer Longbow | Weapon Ability 4: TBD | 5 sn yer tutucu | Weapon Passive 4: TBD |
| WPN-SHORTBOW | Archer Shortbow | Weapon Ability 5; hız/menzil | 4 sn | Weapon Passive 5: TBD |
| WPN-CROSSBOW | Archer Crossbow | Weapon Ability 6: TBD | 5 sn yer tutucu | Weapon Passive 6: TBD |
| WPN-STAFF | Mage Asa (Weapons/Models/firire_asa.fbx, `WeaponKind.Staff`) | Kızıl ateş topu 0,16 sn yüklenir, 32 m/sn hızla gider, 29 temel hasar ve 2,4 m çevrede diğer düşmanlara %40 hasar verir. E mana dolumu | 10 sn (Starwand E) | Weapon Passive 7: TBD · yan etki (+/−) TBD |
| WPN-BOOK | Mage Stargrimoire (Weapons/Models/stargrimore.fbx — weaponbundle'da kitap mesh'i yok, `WeaponKind.Grimoire`) | Normal saldırı: nişan noktasına gökten yıldız düşer (menzil 30, 0,6 sn düşüş, 3 m yarıçap, 45 × strength alan hasarı, 1,5 sn aralık; değerler Player prefab'ında). Kitap saldırıda açılır, son saldırıdan `bookOpenSeconds` (3 sn, Inspector) sonra kapanır. Her saldırı süreyi yeniler. Kapalıyken aylar görünür, açıkken her saldırıda kitap hafifçe yükselir. E şimdilik Starwand mana dolumu (Weapon Ability 8 TBD) | 10 sn (Starwand E) | Weapon Passive 8: TBD · yan etki (+/−) TBD |
| WPN-WAND | Mage Starwand / Değnek (model 2026-12-12: `weaponbundle/Starwand.prefab`, 1,0 m, tutuş ×1; eski `starwand.fbx` kullanılmıyor) | Normal saldırı 49 m/sn hızla 20 temel hasar verir ve 8 m içindeki ikinci düşmana %60 hasarla seker. E Takımyıldız, üç atış, mana dolumu ve 1 sn hareket kilidi | 10 sn | Weapon Passive 9: TBD |

Ekip kararı (2026-12-12): ekip modellerinin ölçeği değiştirilmez; FBX import scale ve modelin kendi düğüm ölçeği olduğu gibi kullanılır. Model dosyasına ve model düğümüne ölçek verilmez; gereken boyut elde/pickup tutuş objesinde ayarlanır (weaponbundle ile: Doublesword tutuşu ×0,7509 = 1,5 m, Katana tutuşu ×0,6977 = 0,94 m; Starwand, Stargrimoire, Asa birinci şahıs tutuş ölçekleri sırasıyla 0,90 / 0,55 / 0,815). İstisna: düşen yıldız efekti `FallingStar.prefab` içinde starefect 700 ölçekli (eklendiği `e0bbcc4`’ten beri; karar bekliyor).

Geçici test karakterleri (lobi): "Gandalf (Grimoire)" ve "Gandalf (Asa)" — Mage class'ı, Mage statları ve Q/E; yalnız başlangıç silahı farklı. Kalıcı seçim tasarımı belirlenince kaldırılacak.

Mage sağ tık her silah için ayrı tasarlanacak. Bütün boş pasif/aktiflere olumlu ve olumsuz özellik birlikte tanımlanmalı; 5 sn yalnız henüz tanımlanmamış aktiflerin geçici cooldown'ıdır, gerçek tasarımın üzerine yazılmaz.

## Dükkân silahları (Silahlar sekmesi)

Sınıf başına 3 kart, sıra koddaki `WeaponShop` listesindedir (yeni silah = listeye bir satır). 1. kart başlangıç silahıdır ve baştan Mevcut'tur; lobide seçilen silah da Mevcut başlar. Fiyatlar ve yükseltme değerleri geçici, `KnightCombat` Inspector'ında (“Shop weapons”).

| Sınıf | 1. kart | 2. kart (400 altın) | 3. kart (600 altın) |
| --- | --- | --- | --- |
| Knight | Doublesword | Katana | Yakında |
| Mage | Starwand | Stargrimoire | Asa |
| Archer | Shortbow | Yakında | Yakında |

Yükseltme (her silah, Sv.1 → Sv.5): 350 / 550 / 800 / 1100 altın. Seviye başına eldeki silahın normal saldırı hasarı +%20, E hasarı (Doublesword kasırgası, Katana darbe ve dalgası) +%25; Katana dalgası +0,8 m menzil, +0,25 m genişlik. Silah ve yükseltme fiyatlarına “silah fiyatları” eklentileri (Demirci Borcu) etki eder.

## Eklentiler (Şeytanın Gözü havuzu)

Bütün eklentiler tek havuzdadır: dükkânın Şeytanın Gözü sekmesinde şansla düşer (nadirlik yok; her anlaşma 150 + 50 × (dalga − 1) altın, yeterli altınla tekrar alınabilir, üç tekliften biri seçilir ve her teklif bir kez ücretsiz yenilenebilir; ayrıntı GAME_DESIGN “Hazırlık, dükkân, Şeytanın Gözü, banka”). Çekiliş sınıf filtresine uyar; sahip olunan tek kopyalık kart (Hava Adımı, Sessiz Yemin) yeniden düşmez. Diğer etkiler maç boyunca birikir. Kayıtlar koddaki sırayla `AugmentCatalog.Cards` ID'leridir: AUG-BASE-01..30 = ID 0–29, AUG-BASE-31 (Hava Adımı) = ID 30, AUG-SIDE = ID 31–63, AUG-AUTO = ID 64–72, AUG-ITEM = ID 73–75. Kodeks ve dükkân kartları kategoriye göre gösterilir (Saldırı / Savunma / Yetenek / Ekonomi; ilk artının ikonundan). Mana ile ilgili statlar (azami mana, mana %, mana yenilenmesi, mana yakma, Kan Büyüsü) mana ikonunu (`Art/UI/mana.png`, `EffectKind.Mana`) kullanır ve Yetenek grubunda sayılır. Sayılar ilk oyun testi içindir. Yetenek hızı pozitifken bekleme süresi kısalır. Yakınlık hedef gövdesinin oyuncuya en yakın noktasına göre hesaplanır.

İlham alınan eklenti listeleri. [Arena](https://wiki.leagueoflegends.com/en-us/Arena/Augments) · [ARAM Mayhem](https://arammayhem.com/augments/)

| Kayıt | Eklenti | İlham | Fayda | Yan etki |
| --- | --- | --- | --- | --- |
| AUG-BASE-01 | Küt Çelik | Blunt Force | +%12 normal saldırı hasarı | −8 azami mana |
| AUG-BASE-02 | Hafif Kabza | Deft | +%12 normal saldırı hızı | −%5 normal saldırı hasarı |
| AUG-BASE-03 | Ufuk Çentiği | Scoped Weapons | +%15 normal saldırı menzili | −8 azami can |
| AUG-BASE-04 | Ağır Yumruk | Heavy Hitter | +%16 yakın hasar (<1,5 m) | −%6 normal saldırı hızı |
| AUG-BASE-05 | Kan Yudumu | Goredrink | +2 düşmana isabet başına can | −10 azami mana |
| AUG-BASE-06 | Yağmur Ruhu | Ocean Soul | +1 can/sn | −%5 normal saldırı hasarı |
| AUG-BASE-07 | Zihinden Bedene | Mind to Matter | +20 azami can | −10 azami mana |
| AUG-BASE-08 | Son Çare | Escape Plan | +%20 can %40 altındayken hasar | −%8 normal saldırı menzili |
| AUG-BASE-09 | Gök Mührü | Blue Barrier | +%8 hasar direnci | −8 azami mana |
| AUG-BASE-10 | Son Dua | Ultimate Recursion | +%15 E yetenek hızı | −%8 Q yetenek hızı |
| AUG-BASE-31 | Hava Adımı | — | İnişe kadar bir ek hava zıplaması (tek kopya) | −8 azami mana |
| AUG-BASE-11 | Yankı Halkası | Recursion | +%22 Q ve E yetenek hızı | −15 azami mana |
| AUG-BASE-12 | Yıldız Nişancısı | Skilled Sniper | +%32 dış menzil hasarı (≥1,5 m) | −%12 yakın hasar (<1,5 m) |
| AUG-BASE-13 | Geniş Kabza | Scopier Weapons | +%28 normal saldırı menzili | −%10 normal saldırı hızı |
| AUG-BASE-14 | Ay Bedeni | Celestial Body | +45 azami can | −%12 normal saldırı hasarı |
| AUG-BASE-15 | Ruh Emici | Soul Siphon | +4 düşmana isabet başına can | −%10 hasar direnci |
| AUG-BASE-16 | Taş Darbe | Armored Impact | +%30 yakın hasar (<1,5 m) | −%12 normal saldırı menzili |
| AUG-BASE-17 | Bereket Kesesi | Donation | +%30 kişisel altın | −%12 kişisel XP |
| AUG-BASE-18 | İlk Büyü | Bread and Butter | +%35 Q yetenek hızı | −%15 E yetenek hızı |
| AUG-BASE-19 | Son Büyü | Bread and Cheese | +%35 E yetenek hızı | −%15 Q yetenek hızı |
| AUG-BASE-20 | Taşan Pınar | Overflow | +50 azami mana | −18 azami can |
| AUG-BASE-21 | Orman Devi | Goliath | +85 azami can | −%18 normal saldırı hızı |
| AUG-BASE-22 | Cam Yürek | Glass Cannon | +%45 verilen hasar | −%28 hasar direnci |
| AUG-BASE-23 | İkiz Vuruş | Dual Wield | +%65 normal saldırı hızı | −%22 normal saldırı hasarı |
| AUG-BASE-24 | Dev Avcısı | Giant Slayer | +%85 boss hasarı | −22 azami can |
| AUG-BASE-25 | Göğün Gözü | Scopiest Weapons | +%60 normal saldırı menzili | −%25 yakın hasar (<1,5 m) |
| AUG-BASE-26 | Kadim Tekrar | Infinite Recursion | +%55 Q ve E yetenek hızı | −%18 normal saldırı hasarı |
| AUG-BASE-27 | Yalın Güç | Back To Basics | +%65 normal saldırı hasarı | −%30 Q ve E yetenek hızı |
| AUG-BASE-28 | Savaş Senfonisi | Symphony of War | +%65 yakın hasar (<1,5 m) | −%25 dış menzil hasarı (≥1,5 m) |
| AUG-BASE-29 | Altın Yarığı | Goldrend | +%65 kişisel altın | −%18 hasar direnci |
| AUG-BASE-30 | Büyük Atış | Big Shot | +%70 dış menzil hasarı (≥1,5 m) | −%20 normal saldırı hızı |

## Yan Etki eklentileri (Parça A, 2026-12-12)

Kayıt sırası koddaki kart sırasıdır (`AugmentCatalog.Cards`, ID 31–63; mevcut 31 kart ve ID'leri değişmedi). [T] takımı etkiler: host `WaveDirector` dalga başında bütün oyuncuların kopyalarını toplar, kopyalar birikir. "Anlık" etkiler alındığı an bir kez uygulanır ve geri alınmaz. Sınıf: kart yalnız uygun sınıfın çekilişinde çıkar. Değerler kartta (`AugmentCatalog`); taban oranlar (ıskalama yazısı, patlama yarıçapı, nadir düşme tabanı, yer değiştirme aralığı, mana taşma hasarı) Inspector'da.

| Kayıt | Eklenti | Sınıf | Artı | Eksi |
| --- | --- | --- | --- | --- |
| AUG-SIDE-01 | Yaşlı Kök | Hepsi | +%15 azami can | +%20 düşman canı [T] |
| AUG-SIDE-02 | Kabuk Zırh | Hepsi | +%20 zırh, +20 azami can | −%20 hareket hızı |
| AUG-SIDE-03 | Ayı Pençesi | Hepsi | +%50 normal saldırı hasarı (strength) | −%100 azami mana |
| AUG-SIDE-04 | Kurt Çağrısı | Hepsi | +%8 verilen hasar | Her dalgaya +1 elite [T] |
| AUG-SIDE-05 | Diken Ucu | Archer, Mage | +1 mermi delme (ok, değnek/asa ışını) | −%20 mermi hızı (ok) |
| AUG-SIDE-06 | Vampir Sarmaşığı | Hepsi | +%10 can çalma | −%10 zırh |
| AUG-SIDE-07 | Baykuş Bilgisi | Hepsi | +%50 XP kazancı | −%20 altın kazancı |
| AUG-SIDE-08 | Saksağan Yuvası | Hepsi | +%50 altın kazancı | −%20 XP kazancı |
| AUG-SIDE-09 | Unutuş Pınarı | Hepsi | +500 altın (anlık) | 1 level kaybı, en az level 1 (anlık) |
| AUG-SIDE-10 | Değişken Ay | Hepsi | Her dalga başı rastgele 1 stat +2 kademe | Başka rastgele 1 stat −1 kademe (en az 0) |
| AUG-SIDE-11 | Cadı Pazarlığı | Hepsi | +1000 altın (anlık) | Sonraki dalgada düşman azami canı +%100 [T] |
| AUG-SIDE-12 | Hızlı Çark | Hepsi | +%50 kendi turret'lerinin saldırı hızı | +%20 turret fiyatı |
| AUG-SIDE-13 | Kara Barut | Hepsi | Kendi turret mermileri patlar (2,5 m, %50 alan hasarı) | −%20 turret saldırı hızı |
| AUG-SIDE-14 | Demirci Borcu | Hepsi | −%50 turret fiyatı | +%50 dükkân silahı ve yükseltme fiyatları |
| AUG-SIDE-15 | Yakıcı Çiy | Hepsi | +%100 mana yenilenmesi | Mana doluyken 2 can/sn kaybı (can 1'in altına inmez) |
| AUG-SIDE-16 | Kuzgun Mührü | Mage | +%50 yetenek gücü (büyü hasarı) | −%50 azami mana |
| AUG-SIDE-17 | Kan Büyüsü | Hepsi | Mana yetmezse Q/E bedeli candan ödenir, +%20 yetenek gücü | Candan ödenen bedel canı 1'e kadar düşürebilir |
| AUG-SIDE-18 | Sinek Kanadı | Hepsi | +%100 saldırı hızı | −%60 normal saldırı hasarı |
| AUG-SIDE-19 | Dev Tokmak | Hepsi | +%100 normal saldırı hasarı | −%100 saldırı hızı (aralık 2 katı) |
| AUG-SIDE-20 | Zehirli Diken | Hepsi | Vuruş başına +20 hasar | −%20 azami can |
| AUG-SIDE-21 | Yarasa Kanadı | Hepsi | +5 hava zıplaması | −2 dash hakkı (en az 0) |
| AUG-SIDE-22 | Gölge Adımı | Hepsi | +%100 dash mesafesi | +%20 dash bekleme süresi |
| AUG-SIDE-23 | Yağmacı Sürüsü | Hepsi | +%20 altın kazancı | +%20 normal düşman sayısı [T] |
| AUG-SIDE-24 | Av Mevsimi | Hepsi | +%20 XP kazancı | +%20 normal düşman sayısı [T] |
| AUG-SIDE-25 | Kadim Fısıltı | Hepsi | +5 level (anlık; skill puanı hemen) | Bütün kişisel altın kaybolur (anlık; banka etkilenmez) |
| AUG-SIDE-26 | Sabırsız Ruh | Hepsi | −%20 bütün bekleme süreleri (Q, E, dash) | −%10 verilen hasar |
| AUG-SIDE-27 | Sessiz Yemin | Hepsi | +%200 normal saldırı hasarı | Q ve E kullanılamaz (tek kopya) |
| AUG-SIDE-28 | Dev Kesici | Knight | +%50 yakın dövüş silah boyutu (görsel + vuruş menzili) | −%20 saldırı hızı |
| AUG-SIDE-29 | Mezar Soyucu | Hepsi | +%50 nadir silah düşme şansı (kendi öldürdüğün normal düşmanlardan, kendi sınıfının silahı) | −%10 altın ve −%10 XP kazancı |
| AUG-SIDE-30 | Lanetli Hazine | Hepsi | +2000 altın (anlık) | Sonraki boss olmayan dalgada normal düşman sayısı 2 katı [T] |
| AUG-SIDE-31 | Tavşan Ayağı | Hepsi | +3 dash hakkı | +%10 ıskalama ("ISKA") |
| AUG-SIDE-32 | Sis Pelerini | Hepsi | +%30 kaçınma ("KAÇINDI", gelen hasar yok) | +%10 ıskalama |
| AUG-SIDE-33 | Ruh Değişimi | Hepsi | Bütün bağlı oyunculara +750 altın (anlık) | Dalga sırasında 25–40 sn'de bir rastgele ayakta takım arkadaşıyla yer değiştirme; solo: −%15 altın kazancı |

Kurallar: Zırh yüzdesi hasar direnciyle toplanır (alınan hasar × (1 − toplam), en az ×0,1). Negatif saldırı hızı aralığı uzatır: hız çarpanı 1/(1+|x|), yani −%100 = aralık 2 katı. "Mezar Soyucu" öncesinde nadir düşme sistemi yoktu: şans = taban (Inspector, %6) × bonus (%50 → %3 / öldürme). Iskalama/kaçınma, can çalma ve vuruş başı hasar bütün silahların host'taki `DealHit`/`TakeDamage` yolundan geçer.

## Otomatik yetenek ve ok eklentileri (Parça B, 2026-12-12)

Üst üste alınabilir. Kod sırası `AugmentCatalog.Cards` ID 64–72. Sayılar `Assets/_Game/Combat/Resources/AugmentFx.asset` içinde Inspector'dan ayarlanır (aşağıdakiler varsayılan). Otomatik yetenekler yalnız aktif dalgada ve oyuncu ayaktayken çalışır, host otoriteli. Hasar `DealHit` üzerinden gider: MatchResults'a yazılır, ıskalama ve can çalma uygulanır. Eksiler geçici; ekip değiştirecek. Efektler Particle System prefab'ı (`Weapons/Effects/Augments/`), materyaller `Materials/Runtime/AugSpark.mat` ve `AugLightningRing.mat` (URP Particles/Unlit, ekip üretimi, dış asset yok). Yeniden üretmek için `Walogamejam/Build Augment FX` menüsü (asset ayarları korunur).

| Kayıt | Eklenti | Sınıf | Artı | Eksi | Kopya başına |
| --- | --- | --- | --- | --- | --- |
| AUG-AUTO-01 | Gök Öfkesi | Hepsi | 6 sn'de bir yıldırım: menzildeki (30 m) rastgele düşmana, 2,5 m alana 60 × yetenek gücü; 0,6 sn önce yerde daralan halka | %15 ihtimalle sahibinin yanına düşer: halkada kalırsa 25 hasar (kaçınma ve zırh geçerli; can 1'in altına inmez) | Bekleme ×0,75 |
| AUG-AUTO-02 | Ateş Halesi | Hepsi | 2 m yarıçapta dönen 2 ateş topu; değdiği düşmana 15 × yetenek gücü (aynı düşmana 0,5 sn'de bir) | −%15 azami mana | +2 top |
| AUG-AUTO-03 | Ok Fırtınası | Hepsi | 5 sn'de bir 360° 12 ok (ok hasarı × 0,6, menzil yarım); ok eklentilerinden etkilenir | −%10 hareket hızı | +6 ok, aralık ×0,8 |
| AUG-AUTO-04 | Yıldız Lütfu | Hepsi | 6 sn'de bir menzildeki rastgele düşmana gökten yıldız (FallingStar); hasar %50 yetenek gücü + %50 strength ile ölçeklenir | −%10 azami can | Aralık ×0,75 |
| AUG-AUTO-05 | Barut Ucu | Archer / Ok Fırtınası sahibi | Ok çarpınca 2 m patlama; çevredeki düşmanlara ok hasarının %50'si | −%15 ok hızı | Etki aynı (eksi birikir) |
| AUG-AUTO-06 | Sekme Teli | Archer / Ok Fırtınası sahibi | Ok isabetten sonra 8 m içindeki en yakın vurulmamış düşmana seker | −%15 ok hasarı | +1 sekme |
| AUG-AUTO-07 | Kemik Delgi | Archer / Ok Fırtınası sahibi | +1 düşman delme | −%10 saldırı hızı | +1 delme |
| AUG-AUTO-08 | İkiz Tüy | Archer / Ok Fırtınası sahibi | Her atışta +1 ok (5° yelpaze); Ok Fırtınası'na +1 halka | −%20 ok hasarı | +1 ok / halka |
| AUG-AUTO-09 | Rüzgâr Çemberi | Hepsi | 9 sn'de bir oyuncuyu izleyen 3 sn'lik kasırga (4 m): 0,25 sn'de bir 6 × yetenek gücü ve 1,2 m dışarı savurma | −%10 saldırı hızı | Yarıçap +%25, süre +1 sn |

Ok kartları yalnız Archer'ın ya da Ok Fırtınası sahibinin çekilişinde çıkar. Sabırsız Ruh (bekleme süresi) bu aralıkları da kısaltır. İkonlar: ok kartları kılıç (saldırı), diğerleri yetenek. Ses slotları (boş): `LightningFlash` (çakma), `Thunder` (gök gürültüsü, uyarıda), `FireballHit`, `ArrowNova`, `StarCall`, `TornadoStart`, `ArrowBlast`, `ArrowBounce`.

## Eski dükkân eşyaları (Şeytanın Gözü havuzunda, 2026-12-12)

Eski Eşyalar sekmesinin itemleri artık ayrı satın alınmaz; Şeytanın Gözü havuzunda birer artı/eksi çifti olarak düşer. Üçünün de eksisi zaten vardı, isimler korunur.

| Kayıt | Eklenti | Artı | Eksi |
| --- | --- | --- | --- |
| AUG-ITEM-01 | Kızıl Diken | +%15 normal saldırı hasarı | −5 azami mana |
| AUG-ITEM-02 | Ay Taşı | +20 azami mana | −5 azami can |
| AUG-ITEM-03 | Kabuk Tılsımı | +20 azami can | −%5 normal saldırı hasarı |

## Düşmanlar (2026-12-13; değerler prefab/WaveDirector Inspector'ında, geçici)

Kodeks “Düşmanlar” sekmesi `EnemyCatalog.Enemies` listesini ve ilk göründükleri dalgayı gösterir (ilk dalgaları EnemyTests sahneyle karşılaştırır). Taban hızlar dalga başına ×1,04 artar; tavan oyuncu taban koşusunun %95'i (8,55 m/sn). Normal düşman sayısı 6 × min(6, 1 + 0,15 × (dalga−1)) × oyuncu çarpanı.

| ID | Ad | İlk dalga / sıklık | Can | Hasar | XP | Taban hız | Davranış (özet) |
|---|---|---|---|---|---|---|---|
| ENEMY-MELEE | Yakın dövüşçü | 1, her dalga | 50 | prefab | prefab | 7,8 | Kovalar, turuncu uyarıdan sonra vurur |
| ENEMY-EYE | Uçan Göz | 1; ilk dalgada normallerin %8'i (en az 1), dalga başına +%3, en çok %30 | 34 | 16 | 12 | 6,5 | ~3,5 m yüksekte süzülür; kilitlenince kırmızı çizgi + yer dairesi (0,65 sn), 24 m/sn dalış, ~4 m ileri gidip durur; 2–3 dalış, 3 sn dinlenme |
| ENEMY-RANGED | Menzilli | 2, normallerin %35'i | 30 | prefab | prefab | 7,2 | 8–13 m'de durur, yavaş mermi |
| ENEMY-ELITE | Süvari Hayalet (elite) | 4, boss dışı her dalga 1 (+%50/ek oyuncu, Kurt Çağrısı +1) | 220 | 28 | 40 | 7,4 | Yaylarla döner (7 m), 12 m'de kilitlenir; 0,8 sn çizgi uyarısı, 22 m/sn × 16 m hücum, 11 m/sn itme; ıskalarsa U dönüşü; ölünce başlangıç silahı düşürür |
| ENEMY-BOSS | Boss | Her 5. dalga, yalnız | 600 (+%75/ek oyuncu) | prefab | prefab | 6,8 | Büyük yakın dövüşçü; ölünce dalga biter |

Ses slotları (SoundLibrary, 2026-12-13'ten beri CC0 seslerle dolu, ayrıntı AUDIO.md): her tür için hareket, saldırı uyarısı, saldırı, vuruş, ölüm (`SoundId.Melee*`, `Ranged*`, `Elite*`, `Boss*`, `FlyingEye*`).

## Diğer içerik

- **Müzik (2026-12-13):** Ekip yapımı (FL Studio, insan eseri). Ana menü/lobi `gamejammenumusic` döngüde; maç `gamejammusic1 → 2 → 4` çalma listesi, sonra başa döner. Boss dalgası ve yenilgi slotları boş. Ayrıntı: AUDIO.md.

- Boss 1, Boss 2, Boss 3: isim, davranış ve statlar TBD; sıra sabit ve döngülü. Slice'ta Boss 1. Boss dalgasında (5, 10, 15…) yalnız boss gelir; ölünce dalga biter, kalan düşmanlar ganimetsiz ölür, yerdeki ganimet hemen toplanır.
- Zombi, iskelet, canlı mantar: örnek düşman türleri, stat/AI/drop ayrıntıları TBD.
- Elite türleri: ayrı düşmanlar; sayı ve içerik henüz sınırlandırılmadı. Şu an tek elite Süvari Hayalet (yukarıdaki tablo).
- Özel mantar drop'u: tutma/yeme/forcefeed fikri; ayrıntılı tasarım ve etkiler TBD.
- Kalıcı upgrade listesi, fiyat/XP eğrileri: TBD.

## Kaynağı/lisansı teyit edilecek texture'lar (teslim öncesi)

Ekip modellerinde kullanılan, internetten gelmiş olabilecek görseller. Kaynak ve lisans **ekipten teyit edilecek**; teslimde kaynak listesine yazılmalı veya ekip yapımı/lisanssız ise değiştirilmeli. Durum: NOT_CONFIRMED.

| Dosya | Yer (Assets/_Game/Weapons/Models/Textures/…) | Kullanan model |
| --- | --- | --- |
| gold-stars-bright-yellow-white.png | Starwand/, Stargrimoire/, StarEffect/ | starwand, stargrimore, starefect |
| black leather büny.jpeg | Starwand/, Stargrimoire/, StarEffect/ | starwand, stargrimore, starefect |
| fullmoon.jpg | Stargrimoire/ | stargrimore |
| sağ sayfa.jpeg, sol sayfa.jpeg | Stargrimoire/ | stargrimore |
| whitestar.jpeg | StarEffect/ | starefect (düşen yıldız) |
| redgem1.jpg | Asa/ | firire_asa |
| flat iron.jpg | Assets/_Game/Weapons/ | Broadsword için gelmiş olabilir (asset referansı bulunamadı) |
| 16treetexture.png | Assets/_Game/Environment/Textures/ | orman ağaçları |
| black iron.png, black fabric.png, gold-stars-bright-yellow-white.png, black leather büny.jpeg, Beyaz Karanfil Çiçeği Silüeti.png | weaponbundle/Textures/ (FBX'ten çıkarıldı) | weaponbundle doublesword, katana, starwand (Karanfil kullanılmıyor). `eti.png`, `titleiimage.png` FBX'e gömülü değil |

Font: `Assets/_Game/Fonts/MedievalSharp/MedievalSharp-Regular.ttf` (MedievalSharp, wmk69, Google Fonts; SIL Open Font License 1.1, `OFL.txt` aynı klasörde). Oyundaki bütün yazılar bu fonttur; Türkçe harflerin hepsi var. Fontta olmayan ★ ✔ → işaretleri Windows'un Segoe UI Symbol fontundan çalışma anında gelir (dosya projeye eklenmedi). Eski Cinzel fontu silindi.

Dükkân UI çizimleri (`Assets/_Game/Art/UI/`: wood2, bronze_paper, silver_paper, gold_paper, sword_icon, shield, ability, reroll): ekip çizimi; `UI/Resources/ShopArt.asset` üzerinden kullanılır (wood2 dükkân tahtası, gold_paper dükkân ve Kodeks kartları, bronze/silver_paper yalnız Kodeks düşman kartları, reroll Şeytanın Gözü yenileme butonu).
| xp_orb.png | Assets/_Game/Art/Loot/ | XP küresi sprite'ı |

Not: "ny.jpeg" adlı dosya projede bulunamadı (muhtemelen "black leather büny.jpeg" kastedildi).
