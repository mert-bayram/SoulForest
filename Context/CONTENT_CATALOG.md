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
| WPN-WAND / Weapon Ability 9 | Mana anında tamamen dolar | Kullanım sırasında 1 sn hareket edilemez; hasar azaltımı yok | Kullanım kilidi 1 sn, cooldown 10 sn; genel başlangıç kuralı açık |

Q ve E mana tüketir; normal saldırı ücretsizdir. Mana bedelleri ve Wand E'nin sıfır manada kullanılabilirliği ayrıca netleştirilecek. Knight kalkanları görsel simgedir; 3 tüketilebilir kalkan yükü tanımlanmadı. Mage Q, turret'in kendi statlarını kullanma kararını sessizce değiştirmez.

## Karakter yer tutucuları

Başlangıç karakterleri class'ın ilk karakteridir. Aşağıdaki eşleme içerik kayıtlarını ayırır; henüz asset/nihai isim onayı değildir. Aynı class'ta animasyonlar ortak, stat/pasif/aktif/görünüş farklıdır.

| ID | Class / geçici ad | Aktif | Cooldown | Pasif / başlangıç silahı |
| --- | --- | --- | --- | --- |
| CHAR-KNIGHT-01 | Knight / Garen | Character Ability 1; yukarıdaki kalkan | 12 sn | Character Passive 1: TBD / Broadsword |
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
| WPN-BROADSWORD | Knight Broadsword | Weapon Ability 1; alan vuruşu | 5 sn | Weapon Passive 1: TBD |
| WPN-KATANA | Knight Katana | Weapon Ability 2: TBD | 5 sn yer tutucu | Weapon Passive 2: TBD |
| WPN-SCYTHE | Knight Scythe | Weapon Ability 3: TBD | 5 sn yer tutucu | Weapon Passive 3: TBD |
| WPN-LONGBOW | Archer Longbow | Weapon Ability 4: TBD | 5 sn yer tutucu | Weapon Passive 4: TBD |
| WPN-SHORTBOW | Archer Shortbow | Weapon Ability 5; hız/menzil | 4 sn | Weapon Passive 5: TBD |
| WPN-CROSSBOW | Archer Crossbow | Weapon Ability 6: TBD | 5 sn yer tutucu | Weapon Passive 6: TBD |
| WPN-STAFF | Mage Asa | Weapon Ability 7: TBD | 5 sn yer tutucu | Weapon Passive 7: TBD |
| WPN-BOOK | Mage Büyü kitabı | Weapon Ability 8: TBD | 5 sn yer tutucu | Weapon Passive 8: TBD |
| WPN-WAND | Mage Wand / Değnek | Weapon Ability 9; mana dolumu/hareket kilidi | 10 sn | Weapon Passive 9: TBD |

Mage sağ tık her silah için ayrı tasarlanacak. Bütün boş pasif/aktiflere olumlu ve olumsuz özellik birlikte tanımlanmalı; 5 sn yalnız henüz tanımlanmamış aktiflerin geçici cooldown'ıdır, gerçek tasarımın üzerine yazılmaz.

## Eklenti yer tutucuları

Her nadirlikte 10 boş kayıt. Satın alma fiyatları nadirliğin sabit shop ürününe aittir; oyuncu alım başına 3 seçenekten birini seçer. Etkiler boş, slice için küçük bir alt havuz tasarlanacak.

| ID | İsim | Nadirlik / satın alma bedeli | Pozitif etki | Yan etki |
| --- | --- | --- | --- | --- |
| AUG-SILVER-01 | Gümüş Eklenti 1 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-02 | Gümüş Eklenti 2 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-03 | Gümüş Eklenti 3 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-04 | Gümüş Eklenti 4 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-05 | Gümüş Eklenti 5 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-06 | Gümüş Eklenti 6 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-07 | Gümüş Eklenti 7 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-08 | Gümüş Eklenti 8 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-09 | Gümüş Eklenti 9 | Gümüş / 500 gold | TBD | TBD |
| AUG-SILVER-10 | Gümüş Eklenti 10 | Gümüş / 500 gold | TBD | TBD |
| AUG-GOLD-01 | Altın Eklenti 1 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-02 | Altın Eklenti 2 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-03 | Altın Eklenti 3 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-04 | Altın Eklenti 4 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-05 | Altın Eklenti 5 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-06 | Altın Eklenti 6 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-07 | Altın Eklenti 7 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-08 | Altın Eklenti 8 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-09 | Altın Eklenti 9 | Altın / 1000 gold | TBD | TBD |
| AUG-GOLD-10 | Altın Eklenti 10 | Altın / 1000 gold | TBD | TBD |
| AUG-PRISMATIC-01 | Prizmatik Eklenti 1 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-02 | Prizmatik Eklenti 2 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-03 | Prizmatik Eklenti 3 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-04 | Prizmatik Eklenti 4 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-05 | Prizmatik Eklenti 5 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-06 | Prizmatik Eklenti 6 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-07 | Prizmatik Eklenti 7 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-08 | Prizmatik Eklenti 8 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-09 | Prizmatik Eklenti 9 | Prizmatik / 2000 gold | TBD | TBD |
| AUG-PRISMATIC-10 | Prizmatik Eklenti 10 | Prizmatik / 2000 gold | TBD | TBD |

## Diğer içerik

- Boss 1, Boss 2, Boss 3: isim, davranış ve statlar TBD; sıra sabit ve döngülü. Slice'ta Boss 1.
- Zombi, iskelet, canlı mantar: örnek düşman türleri, stat/AI/drop ayrıntıları TBD.
- Elite türleri: ayrı düşmanlar; sayı ve içerik henüz sınırlandırılmadı.
- Özel mantar drop'u: tutma/yeme/forcefeed fikri; ayrıntılı tasarım ve etkiler TBD.
- Shop pasif eşyaları, kalıcı upgrade listesi, fiyat/XP eğrileri: TBD.
