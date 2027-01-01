---
name: bilet-identity-guvenlik
description: "SahneBilet projesinde ASP.NET Core Identity (Admin ve User rolleri), kayıt/giriş/çıkış akışları, JWT veya güvenli Cookie yapılandırması, CORS ayarları ve gizli ayar şablonu (appsettings.example.json) kurulumu veya denetimi için kullanılır."
---

# Bilet Identity ve Uygulama Güvenliği Yeteneği

Bu yetenek, kimlik doğrulama, rol bazlı yetkilendirme ve canlı yayın güvenliğini standartlaştırır.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [etkinlik-gelistirici](../../agents/etkinlik-gelistirici.md), [guvenlik-denetci](../../agents/guvenlik-denetci.md)
* Kurallar: [guvenlik-ve-dto-kurallari.md](../../rules/guvenlik-ve-dto-kurallari.md)

## 5 Adımlı Uygulama Akışı
1. **Identity Kurulumu:** `ApplicationUser : IdentityUser` sınıfına `FullName` ve `CreatedAtUtc` gibi proje alanlarını ekle; `Admin` ve `User` rollerini tanımla.
2. **Auth Akışları:** `/api/auth/register` (varsayılan rol yalnızca `User`), `/api/auth/login`, `/api/auth/logout` ve `/api/auth/me` uç noktalarını DTO doğrulamasıyla kur.
3. **Rol Bazlı Yetkilendirme:**
   * Herkese açık (`AllowAnonymous`): Şehir, firma ve sefer listeleme, koltuk haritası görüntüleme.
   * Giriş yapmış kullanıcı (`[Authorize]`): Bilet satın alma, kendi PNR biletlerini görüntüleme ve iptal etme (`userId` claim üzerinden).
   * Yönetici (`[Authorize(Roles = "Admin")]`): Şehir, firma ve sefer oluşturma/güncelleme/silme ile tüm siparişleri görme.
4. **Gizli Bilgi ve Ortam Değişkeni Hijyeni:** `ConnectionStrings:DefaultConnection`, `Jwt:Key`, `Seed:AdminPassword` değerlerini ortam değişkeni veya yerel `User Secrets` / `appsettings.Development.json` içinden oku; repoya yalnızca boş/örnek değerli `appsettings.example.json` ekle.
5. **Canlı CORS Ayarı:** `Frontend` alan adını `Cors:AllowedOrigins` yapılandırmasından oku; canlıda `AllowAnyOrigin()` ile `AllowCredentials()` birleşimini kesinlikle kullanma.

## Kısıtlar
* Kayıt (`register`) endpoint'i istemciden gelen `Role` alanını kabul ederek kendini `Admin` yapmaya asla izin vermemelidir.
* Hata mesajlarında "şifre yanlış" / "e-posta kayıtlı değil" ayrımı yerine genel `"E-posta veya şifre hatalı."` mesajı döndür.
