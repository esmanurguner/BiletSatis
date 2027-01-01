---
trigger: model_decision
description: "API endpoint, DTO, FluentValidation, ASP.NET Core Identity, rol yetkilendirme (Admin/User), CORS, bağlantı dizesi veya gizli anahtar içeren görevlerde devreye girer."
---

# Güvenlik, Kimlik Doğrulama ve DTO Kuralları

* **Entity Sızıntısı Yasağı:** `Domain` entity sınıfları (`ApplicationUser`, `City`, `Company`, `Trip`, `TripSeat`, `TicketOrder`, `TicketItem` vb.) Controller'lardan doğrudan döndürülmez ve doğrudan `[FromBody]` olarak alınmaz; her zaman Request/Response DTO kullanılır.
* **Sunucu Tarafı Hesaplama:** Bilet sipariş tutarı, kabin sınıfı farkı ve kullanıcı kimliği (`userId`) istemciden güvenilmez; `userId` claim'den, toplam tutar veritabanındaki güncel `Trip.BasePrice`, `Trip.BusinessSurcharge` ve `TripSeat.SeatClass` üzerinden hesaplanır.
* **Doğrulama:** Tüm giriş DTO'ları FluentValidation (veya Data Annotations) ile doğrulanır; geçersiz istekler servis/DB katmanına ulaşmadan `400 Bad Request` alır.
* **Gizli Bilgi Yasağı:** Connection String, JWT anahtarı, API key ve Admin şifresi koda veya Git deposuna sabit yazılmaz. Şablon olarak `appsettings.example.json` (veya `.env.example`) bulundurulur.
* **Rol Tabanlı Yetkilendirme:** En az `Admin` ve `User` rolleri bulunur. Kayıt (`register`) akışı yalnızca `User` rolü verir. Ekle/Güncelle/Sil (`POST`/`PUT`/`DELETE`) şehir/firma/sefer uç noktaları `[Authorize(Roles = "Admin")]` ile korunur.
* **CORS Güvenliği:** Canlı ortamda yalnızca yapılandırmadaki Frontend alan adına izin verilir; joker `AllowAnyOrigin()` + `AllowCredentials()` kullanılamaz.
* **İlgili Skill ve Denetçi:** [bilet-identity-guvenlik](../skills/bilet-identity-guvenlik/SKILL.md), [guvenlik-denetci](../agents/guvenlik-denetci.md).
