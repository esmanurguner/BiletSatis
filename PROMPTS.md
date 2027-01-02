# SahneBilet (RotaBilet) — Yapay Zeka Prompt ve Müdahale Günlüğü

Bu dosya geliştirme sürecindeki kritik promptların birebir metnini, oturumlarda fiilen kullanılan **Antigravity slash komutlarını**, özel ajan/beceri çağrılarını, üretilen çıktı özetlerini ve tarafımca yapılan manuel müdahale/doğrulama adımlarını kayıt altına alır.

## Kullanılan Antigravity Slash Komutları (3 Adet)

| Slash Komutu | Kullanım Amacı |
| :--- | :--- |
| `/plan` | İlk Clean Architecture mimari tasarımı, veri modeli planı ve uygulama yol haritası (`implementation_plan.md`) |
| `/grill-me` | Arayüz marka adı, arama deneyimi, koltuk seçimi, Admin paneli ve `<=420px` mobil uyum kararlarının iki turlu soru-cevapla netleştirilmesi |
| `/teamwork` | Netleştirilen arayüz ve marka kararlarının çoklu ajan ekibiyle yalnızca `Frontend/` üzerinde uygulanması ve doğrulanması |

## Kullanılan Özel Ajanlar ve Çalışma Alanı Becerileri (`SKILL.md`)

- **Özel Ajan / Rol Çağrıları:** `@bilet-katmanli-mimari` (katman sınırlarını koruma), `@guvenlik-denetci` (`bilet-solid-denetim` ve `bilet-identity-guvenlik` ile salt okunur SOLID, DTO sızıntısı, XSS, gizli anahtar ve `CS8618`/`CS8602` null güvenliği denetimi), `bilet-orkestrator`, `bilet-gelistirici`
- **Uygulanan Beceriler (`SKILL.md`):** `bilet-katmanli-mimari`, `bilet-servis-ve-dto`, `bilet-identity-guvenlik`, `bilet-veritabani-migration`, `bilet-vitrin-responsive`, `bilet-xunit-test`, `bilet-solid-denetim`

---

## Prompt 1 — İlk Mimari Planlama ve Temel Proje Tasarımı

- **Kullanılan Slash Komutu:** `/plan`
- **Prompt (Birebir Metin):**
  > Otobüs tren uçak bilet satışı projesi web sitesi yapacağım.İçinde bilet saatleri firmaların bulunduğu hangi tarihte seyehat yapılacağı nereden nereye gibi şehirlerin seçilebileceği firmalara göre bilet ücretlerinin değiştiği bir site olacak.
- **Üretilen Çıktının Özeti:**
  - `SahneBilet` çözüm yapısı Clean Architecture (`Domain` ← `Application` ← `Infrastructure` ← `API`) katmanlarıyla planlandı (`implementation_plan.md`).
  - Otobüs, tren ve uçak seferleri için kalkış/varış şehirleri, tarih, saat, firma bazlı fiyatlandırma, DTO ayrımı ve RESTful API katmanı tasarlandı.
- **Manuel Müdahale ve Doğrulama:**
  - Oluşturulan mimari plan ve katman sınırları incelendi; çözüm ve API adının `SahneBilet` olarak korunup ön yüzün yalnızca API katmanı üzerinden iletişim kurması onaylandı.
  - Veritabanı için Code-First Migrations ve `DatabaseSeeder` başlangıç verileri yapılandırıldı; derleme sonrası `0` hata/uyarı ve `14/14` xUnit birim testi çıktısı doğrulandı.

---

## Prompt 2 — 81 İl Aranabilir Şehir Seçici ve Firma Entegrasyonu

- **Kullanılan Ajan / Beceri:** `@bilet-katmanli-mimari` *(slash komutu değil, özel ajan/beceri çağrısıdır)*
- **Prompt (Birebir Metin):**
  > Nereden nereye şehir kısmına 81 ilin hepsini ekle ve tıkladığımız zaman arama kısmı gelsin.Daha sonra Googledan tüm firmaları ekle.
- **Üretilen Çıktının Özeti:**
  - Clean Architecture katman sınırları korunarak 81 il ve aranabilir şehir seçicisi (`Frontend/js/cityPicker.js`) ile 44 firma verisi sisteme entegre edildi.
  - DTO ve seed yapıları korunarak arayüzün doğrudan API'den beslenmesi sağlandı.
- **Manuel Müdahale ve Doğrulama:**
  - `@guvenlik-denetci` ile salt okunur SOLID, DTO sızıntısı, XSS, gizli anahtar ve `CS8618`/`CS8602` null güvenliği denetimi çalıştırılıp bulgular incelendi.
  - Nereden/Nereye kutularına tıklandığında arama alanının açıldığı ve şehir/firma listelerinin filtrelendiği Chrome üzerinde manuel test edildi.

---

## Prompt 3 — Ön Yüz İyileştirme Kararlarının Netleştirilmesi

- **Kullanılan Slash Komutu:** `/grill-me`
- **Prompt (Birebir Metin):**
  > Mevcut otobüs, tren ve uçak bileti satış projemin yalnızca Frontend/ arayüzünde değişiklik ve iyileştirme yapmak istiyorum. Henüz hiçbir dosyayı değiştirme; isteklerimi netleştirmek için bana kısa ve anlaşılır sorular sor.
- **Üretilen Çıktının Özeti:**
  - Kod değiştirilmeden iki turlu soru-cevap oturumu yürütüldü.
  - Ön yüz markasının `RotaBilet` (`RB`, *Otobüs • Tren • Uçak Bilet Portalı*) olması, arama deneyimi, koltuk seçimi ekranı, Admin paneli görünümü ve `<=420px` mobil uyum kararları netleştirildi; backend ve çözüm adının `SahneBilet` olarak kalması kararlaştırıldı.
- **Manuel Müdahale ve Doğrulama:**
  - Sorular tek tek yanıtlanarak değişiklik kapsamı yalnızca `Frontend/` klasörü ile sınırlandı; `src/`, `tests/`, `docs/`, `README.md`, `AGENTS.md`, `.agents/` ve `Frontend/js/api.js` kapsam dışı bırakıldı.

---

## Prompt 4 — Çoklu Ajan Ekibiyle Ön Yüzün Yenilenmesi ve Doğrulama

- **Kullanılan Slash Komutu:** `/teamwork`
- **Prompt (Birebir Metin):**
  > Az önceki /grill-me oturumunda netleştirdiğimiz tüm arayüz ve marka kararlarını yalnızca Frontend/ klasöründe uygula.
- **Üretilen Çıktının Özeti:**
  - Yalnızca `Frontend/` güncellendi: `index.html`, `css/styles.css`, `js/admin.js`, `js/app.js`, `js/cityPicker.js`, `js/formatters.js`, `js/seatMap.js`, `js/state.js` ve yeni eklenen `js/companyPicker.js`.
  - **Arama ve Karşılaştırma:** `Bugün` / `Yarın` hızlı tarih butonları, aktif ulaşım sekmesine bağlı aranabilir firma filtresi (`#companyPicker`), sefer kartlarında `En Ucuz` / `En Hızlı` rozetleri ve rota zaman çizelgesi eklendi.
  - **Koltuk Seçimi:** Araç tipine özel kabin çerçeveleri (`cabin-bus`, `cabin-train`, `cabin-flight`), masaüstünde sağda/mobilde altta özet paneli, `Bilgilerimle Doldur` ve `Seçimi Temizle` butonları eklendi.
  - **Admin Paneli:** Mevcut API listelerinden istemci tarafında hesaplanan özet sayaç kartları (`Sefer`, `Firma`, `Şehir`, `Sipariş`), `#adminSearchInput` anlık araması, masaüstünde (`>=768px`) tablo ve mobilde (`<=767px`) kart görünümü eklendi.
- **Manuel Müdahale ve Doğrulama:**
  - Görsel incelemede tespit edilen ayrıntılar için ince ayar yaptırıldı: kesilen yer tutucular `"Tüm İller"` / `"Tüm Firmalar"` olarak sadeleştirilip 2 satırlı kompakt 12 kolonlu gride geçirildi; koltuk legend kutucuklarının kenarlık/dolgu belirginliği güçlendirildi; sol kabin kutusu ortalanıp boş koltuk metni `"Koltuk haritasından en fazla 6 koltuk seçebilirsiniz."` yapıldı; `Toplam Tutar` ile `İletişim E-postası` arasına boşluk ve ayırıcı çizgi eklendi.
  - `64/64` canlı headless Edge (CDP) kabul testi, `14/14` xUnit birim testi, `0` derleme hatası/uyarısı ve XSS taraması geçti; `1280x800`, `768x900` ve `360x780` kırılımlarında yatay taşma olmadığı (`scrollWidth <= innerWidth`) doğrulandı.
  - Ortamda `node` kurulu olmadığı için `node --check` çalıştırılamadı (sözdizimi canlı Edge üzerinde doğrulandı).
  - `UserProfileDto` telefon alanı döndürmediği için `Bilgilerimle Doldur` özelliği telefonsuz oturum ve misafir elle doldurma senaryolarında test edildi; yerel geliştirme doğrulaması API için `http://localhost:5050`, arayüz için `http://localhost:5500` üzerinde yapıldı.

---

## Prompt 5 — Gidiş-Dönüş Akışının Sadeleştirilmesi

- **Kullanılan Komut / Yöntem:** Standart takip promptu (slash komutu kullanılmadı; manuel akış testi sonrası açılan iyileştirme)
- **Prompt (Birebir Metin):**
  > Yalnızca Frontend/ klasöründe Gidiş-Dönüş akışını sade ve akıcı hâle getir; src/, tests/, docs/, README.md, PROMPTS.md, AGENTS.md ve .agents/ dosyalarına dokunma, commit atma. "Müsait günler" gibi ek bir yazı satırı ekleme.
  >
  > 1. Gidiş-Dönüş seçildiğinde dönüş tarihi varsayılanını "Gidiş Tarihi + 1 gün" yap.
  > 2. Gidiş seferinin koltukları kaydedilince kullanıcıyı "Dönüş Seferleri" bölümüne yönlendir; dönüş koltuğu kaydedilince #checkoutModal penceresini otomatik aç.
  > 3. Seçili tarihte sefer yoksa "Önceki/Sonraki Gün" butonları ile tarih güncellettir.
  > 4. Mevcut XSS kurallarını ve saat dönüşümünü bozma.
- **Üretilen Çıktının Özeti:**
  - Yalnızca `Frontend/` güncellenerek Gidiş-Dönüş seçildiğinde dönüş tarihinin otomatik `"Gidiş Tarihi + 1 gün"` olarak ayarlanması, gidiş koltuğu kaydı sonrası `"Dönüş Seferleri"` bölümüne yönlendirme, dönüş koltuğu sonrası `#checkoutModal` penceresinin otomatik açılması ve boş tarihte `"Önceki/Sonraki Gün"` butonları eklendi.
  - XSS koruması ve saat dönüşümü bozulmadan korundu.
- **Manuel Müdahale ve Doğrulama:**
  - Kapsam sınırı ve arayüzde `"Müsait günler"` gibi gereksiz ek satır oluşturulmaması şartı doğrudan promptta kısıt olarak tanımlandı.
  - `src/`, `tests/`, `docs/` ve dokümantasyon dosyalarına dokunulmadan değişiklik yalnızca ön yüzde tutuldu.

---

## Prompt 6 — Yönetim Paneli Sıralama ve Kullanılabilirlik Düzeltmesi

- **Kullanılan Komut / Yöntem:** Standart takip promptu (slash komutu kullanılmadı; manuel Chrome testi sonrası açılan iyileştirme)
- **Prompt (Birebir Metin):**
  > Yalnızca Frontend/ klasöründe Yönetim Paneli sıralamasını düzenle; src/, tests/, docs/, README.md, PROMPTS.md, AGENTS.md ve .agents/ dosyalarına dokunma, commit atma.
  >
  > 1. Yönetim Paneli'nde "Yönetim Listesinde Ara" kutusunun hemen altında "Kayıtlı Seferler" tablosu görünsün; "Yeni Sefer Ekle" formu ise tablonun altına taşınsın.
  > 2. Firmalar, Şehirler ve Tüm Siparişler sekmelerinde de benzer şekilde ekleme formu tablonun üstündeyse hepsinde tutarlı olarak "arama kutusu -> liste/tablo -> yeni ekleme formu" sırasını uygula.
  > 3. Mevcut element ID'lerini, JS event bağlantılarını, form doğrulamalarını, Pasife Al / Sil / Seferi Oluştur işlevlerini, XSS güvenliğini (textContent / createElement) ve UTC->TR (+3) saat dönüşümünü koru. Gerekirse index.html önbellek sürümünü (?v=6) artır.
  >
  > Bitince değişen dosyaları ve canlı Edge (1280x800 + 360x780) doğrulama sonucunu kısaca raporla (gerçek/seed kayıtlarını silme veya yeni kayıt oluşturma).
- **Üretilen Çıktının Özeti:**
  - Yönetim Paneli'nde tüm sekmelerde *"arama kutusu → liste/tablo → yeni ekleme formu"* sırası tutarlı hâle getirildi.
  - Mevcut element ID'leri, form doğrulamaları, `Pasife Al` / `Sil` / `Seferi Oluştur` işlevleri, XSS güvenliği ve UTC → TR (+3) saat dönüşümü korundu.
- **Manuel Müdahale ve Doğrulama:**
  - Değişiklik öncesinde Chrome'da `"Yönetim Listesinde Ara"` kutusuna `Adana` yazıldığında **`Kayıtlı Seferler (2)`** (`ASA-804`, `VF-908`) tablosunun büyük **`Yeni Sefer Ekle`** formunun altında kaldığı manuel test sırasında tespit edildi ve bu sıralama düzeltmesi istendi.
  - Güncelleme sonrasında tarayıcıda `Ctrl + F5` ile önbellek yenilenerek sekmelerin yeni sırası ve anlık arama filtresi manuel olarak kontrol edilip onaylandı.

---

## Ajan Yapılandırması ve Depo Hijyeni Kontrolleri

- `.agents/` dizinindeki ajan ve dosya adlandırmaları (`bilet-orkestrator`, `bilet-gelistirici`, `guvenlik-denetci` vb.) eski etkinlik temalı ifadelerden temizlenerek `AGENTS.md` ve `rules.md` ile uyumlu hâle getirildi.
- Kök dizinde MIT `LICENSE` dosyası yer almakta olup `.gitignore` dosyasında `bin/`, `obj/`, `.vs/`, `node_modules/`, `*.db` ve `*.sqlite` girdileri kontrol edildi.
- Proje dokümantasyonunda yer alacak `docs/` klasöründe ER diyagramı ve API koleksiyonu yapısı planlandı.

## Manuel Ekran Görüntüsü ve Gizlilik Kontrolleri

`assets/` klasöründeki `.gitkeep` dosyası korunarak, tarayıcı sekmesi, adres çubuğu, Windows görev çubuğu veya gerçek kişisel bilgi (e-posta/telefon/şifre) içermeyen 3 temiz ekran görüntüsü manuel olarak alınıp kaydedildi:

- `assets/rotabilet-masaustu.png` — Çıkış yapılmış ana sayfa ve sefer listesi (`Giriş Yap / Kayıt Ol` görünür; `Kamil Koç` ve `En Ucuz` rozetli `Metro Turizm` kartları)
- `assets/rotabilet-mobil.png` — Chrome DevTools `360×1050` görünümünden `Capture screenshot` ile alınan, logodan `Sefer Ara` / `Temizle` butonlarına kadar yatay taşmasız mobil ekran görüntüsü
- `assets/rotabilet-koltuk.png` — `Kamil Koç (KML-201)` seferinde seçili `2C` koltuğu ve fiyat özeti (yalnızca `ornek@eposta.com` ve `0555 000 00 00` yer tutucuları)

Gerçek e-posta veya telefon bilgisi görünebilecek oturum içi `Biletlerim` ekranı depo görsellerine dahil edilmedi.