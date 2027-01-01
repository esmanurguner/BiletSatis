---
name: bilet-vitrin-responsive
description: "SahneBilet Frontend/ klasöründe mobil öncelikli (360px/768px/1280px) HTML5/CSS3/JS otobüs, tren ve uçak sefer vitrini, görsel koltuk seçimiyle bilet satın alma akışı, 4 UI durumu (loading, empty, error, success) ve REST API istemci katmanı geliştirmek için kullanılır."
---

# Bilet Vitrin Responsive UI Yeteneği

Bu yetenek, otobüs, tren ve uçak bilet satış vitrininin hem masaüstünde hem mobilde temiz, güvenli ve yalnızca API üzerinden çalışmasını sağlar.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [vitrin-tasarimci](../../agents/vitrin-tasarimci.md)
* Kurallar: [ui-ve-responsive-kurallari.md](../../rules/ui-ve-responsive-kurallari.md), [guvenlik-ve-dto-kurallari.md](../../rules/guvenlik-ve-dto-kurallari.md)

## 5 Adımlı Uygulama Akışı
1. **API İstemci Modülü:** `Frontend/js/api.js` içinde tek merkezî `API_BASE_URL` (`config.js` üzerinden) tanımla; `Authorization` başlığını, JSON ayrıştırmasını ve `401`/`403`/`ProblemDetails` hata çevirisini buradan yönet.
2. **Mobil Öncelikli Düzen:** CSS Grid/Flexbox ile `360px` (mobil tek kolon), `768px` (tablet 2 kolon) ve `1280px` (masaüstü 3–4 kolon) kart ızgarası ve responsive koltuk haritası kur; sabit piksel genişliğiyle yatay taşma üretme.
3. **4 Durum Ekranı:** Her veri ekranında ayrı DOM kapsayıcısı oluştur:
   * `loading`: İskelet/spinner ve açıklayıcı metin.
   * `empty`: Seçili güzergah/tarihte sefer veya alınmış bilet yok mesajı + filtreyi temizle butonu.
   * `error`: Anlaşılır Türkçe hata mesajı + `Tekrar Dene` butonu.
   * `success`: Firma/fiyat karşılaştırma kartları, koltuk seçimi veya PNR bilet onay kartı.
4. **Güvenli DOM Üretimi:** API'den gelen firma adı, şehir, terminal veya yolcu adlarını `textContent` ile yerleştir; HTML birleştirme yapma.
5. **Erişilebilirlik ve Akış Testi:** Form alanlarına `<label>`, butonlara net metin/odak halkası ve yeterli renk kontrastı ver; giriş, sefer arama, koltuk seçimi, PNR bilet alma, Biletlerim iptali ve Admin CRUD akışını uçtan uca kontrol et.

## Kısıtlar
* `Frontend/` içinde doğrudan veritabanı bağlantısı, mock sabit veriyle API'yi atlama veya gerçek sunucu anahtarı bulundurma.
* İstemci tarafında rol kontrolünü tek güvenlik katmanı sayma (API her zaman son sözü söyler).
