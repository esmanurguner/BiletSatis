---
trigger: glob
description: "Frontend HTML, CSS ve JavaScript dosyalarında mobil öncelikli düzen, yalnızca API iletişimi, 4 UI durumu (loading/empty/error/success) ve XSS önleme kurallarını uygular."
globs: "Frontend/**, **/*.html, **/*.css, **/*.js"
---

# UI ve Responsive Tasarım Kuralları

* **Yalnızca API İletişimi:** Frontend doğrudan veritabanına bağlanmaz; tüm veri `API_BASE_URL` üzerinden RESTful API çağrılarıyla alınır ve gönderilir.
* **Ekran Kırılımları:** Arayüz `360px` (mobil), `768px` (tablet) ve `1280px+` (masaüstü) genişliklerinde yatay taşma veya üst üste binme olmadan çalışmalıdır.
* **4 Zorunlu Durum:** Her asenkron veri görünümü `loading`, `empty`, `error` (Tekrar Dene aksiyonlu) ve `success` durumlarını açıkça gösterir.
* **Güvenli DOM:** API yanıtındaki metinler `innerHTML` ile doğrudan HTML'e basılmaz; `textContent` / `createElement` kullanılarak XSS riski önlenir.
* **Erişilebilirlik:** Her form girişinin ilişkili `<label>` etiketi, açıklayıcı placeholder ve klavye odak (`focus-visible`) stili bulunur; görsellerde `alt` metni zorunludur.
* **Görsel Tutarlılık:** Tekrarlanan renkler, boşluklar ve yazı boyutları `:root` CSS değişkenleri üzerinden yönetilir.
* **İlgili Skill:** [bilet-vitrin-responsive](../skills/bilet-vitrin-responsive/SKILL.md).
