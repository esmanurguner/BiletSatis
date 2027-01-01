---
trigger: always_on
description: "SahneBilet tüm kodlama ve Clean Architecture kurallarını (dil standardı, katman yönü, null güvenliği ve derleme doğrulaması) her oturumda zorunlu kılar."
---

# Kodlama ve Mimari Kuralları

Bu kurallar SahneBilet çalışma alanının her adımında geçerlidir.

* **Mimari Sınır:** Bağımlılık yönü yalnızca `API -> Infrastructure/Application -> Domain` şeklindedir. `Domain` hiçbir alt/üst projeye bağımlı olamaz.
* **İsimlendirme ve Dil:** Kod içi sınıf, metot, değişken ve dosya adları **İngilizce** (`PascalCase` / `camelCase`); yorumlar, özetler, commit mesajları ve kullanıcıya gösterilen hata/arayüz metinleri **Türkçe** yazılır.
* **Arayüz ve Asenkron Standart:** İş servis arayüzleri `I` önekiyle (`ITripService`, `ITicketOrderService`), veritabanı/ağ I/O metotları `Async` sonekiyle (`SearchTripsAsync`, `PurchaseTicketAsync`) adlandırılır.
* **Null Güvenliği:** Nullable reference types (`<Nullable>enable</Nullable>`) açık tutulur; `CS8618` ve `CS8602` uyarıları bastırılmaz (`#pragma` ile gizlemek yerine `required`, başlangıç değeri veya açık null kontrolü uygulanır).
* **DI Yaşam Süresi:** `DbContext` ve Repository/Service sınıfları `AddScoped` ile kaydedilir; `DbContext` asla `AddSingleton` yapılmaz.
* **Doğrulama:** Kod değiştiren ajan görevini bitirmeden `dotnet build` çalıştırmalı ve yeni hata/uyarı bırakmamalıdır.
* **İlgili Belgeler:** [bilet-katmanli-mimari](../skills/bilet-katmanli-mimari/SKILL.md) ve [bilet-servis-ve-dto](../skills/bilet-servis-ve-dto/SKILL.md).
