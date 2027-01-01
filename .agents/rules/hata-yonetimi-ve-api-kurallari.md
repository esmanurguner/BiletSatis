---
trigger: glob
description: "ASP.NET Core Controller, Middleware, Exception ve Program.cs dosyalarında merkezi hata yönetimi, RESTful HTTP durum kodları ve Swagger belgelendirme kurallarını zorlar."
globs: "**/Controllers/**, **/Middleware/**, **/Exceptions/**, **/Program.cs"
---

# Hata Yönetimi ve RESTful API Kuralları

* **Merkezi Hata Yönetimi:** Tüm beklenmeyen ve alan istisnaları Global Exception Handling middleware (veya `IExceptionHandler`) ile yakalanır; her Controller içine dağınık `try-catch` blokları yazılmaz.
* **Standart Hata Yanıtı:** Hatalar `ProblemDetails` benzeri tutarlı JSON biçiminde (`status`, `title`, `detail`, `traceId`) döndürülür. Canlı (Production) ortamında stack trace veya iç SQL detayı istemciye sızdırılmaz.
* **Doğru HTTP Durum Kodları:**
  * `200 OK` (okuma/güncelleme), `201 Created` (oluşturma + `Location`), `204 No Content` (silme)
  * `400 Bad Request` (doğrulama hatası), `401 Unauthorized` (oturum yok), `403 Forbidden` (yetki yok)
  * `404 Not Found` (kayıt yok), `409 Conflict` (yetersiz kontenjan/çakışma), `500 Internal Server Error` (beklenmeyen hata)
* **RESTful Tasarım:** URL'ler çoğul ve küçük harflidir (`/api/trips`, `/api/cities`, `/api/companies`, `/api/ticket-orders`, `/api/auth`). Fiil içeren yol (`/api/getAllTrips`) yerine HTTP metotları kullanılır.
* **Swagger / OpenAPI:** Tüm uç noktalar Swagger üzerinden belgelenir; `Bearer` JWT güvenlik şeması tanımlanarak arayüzden test edilebilir durumda tutulur.
* **İlgili Skill:** [bilet-servis-ve-dto](../skills/bilet-servis-ve-dto/SKILL.md).
