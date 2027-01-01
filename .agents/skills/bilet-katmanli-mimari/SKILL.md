---
name: bilet-katmanli-mimari
description: "SahneBilet projesinde Clean Architecture katman sınırları (Domain, Application, Infrastructure, API), Generic Repository deseni ve Dependency Injection yaşam sürelerini (AddScoped, AddTransient, AddSingleton) kurgulamak için kullanılır. Yeni modül, entity veya klasör yapısı planlanırken devreye alınır."
---

# Bilet Katmanlı Mimari Tasarım Yeteneği

Bu yetenek, **SahneBilet** uygulamasının spagetti koda dönüşmeden Clean Architecture ilkeleriyle kurulmasını ve geliştirilmesini sağlar.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [bilet-mimari](../../agents/bilet-mimari.md), [bilet-orkestrator](../../agents/bilet-orkestrator.md)
* Kurallar: [kodlama-ve-mimari-kurallari.md](../../rules/kodlama-ve-mimari-kurallari.md)

## Ne Zaman Kullanılmaz?
* Yalnızca CSS/HTML görsel hizalaması veya xUnit assertion düzenlemesi yapılırken kullanılmaz.

## 5 Adımlı Uygulama Akışı
1. **Katman Bağımlılık Yönünü Sabitle:**
   * `SahneBilet.Domain`: Hiçbir projeye bağlı değildir (Entity, Enum, BaseEntity).
   * `SahneBilet.Application`: Yalnızca `Domain`'e bağlıdır (DTO, FluentValidation, `I...Service`, `IRepository<T>`).
   * `SahneBilet.Infrastructure`: `Application` ve `Domain`'e bağlıdır (`AppDbContext`, `Repository<T>`, Identity, Migration, Seed Data).
   * `SahneBilet.API`: `Application` ve `Infrastructure`'a bağlıdır (DI kaydı, Controller, Middleware, Swagger).
2. **Domain Modellerini Yerleştir:** `City`, `Company`, `Trip`, `TripSeat`, `TicketOrder`, `TicketItem` sınıfları ve `TransportMode`, `SeatLayoutType`, `SeatClass`, `TripType`, `JourneyDirection`, `OrderStatus` enum'ları `Domain` katmanında tutulur.
3. **Generic Repository ve Birim Çalışma:** Veri erişimi için `IRepository<T>`, `ITripRepository`, `ITicketOrderRepository` ve `IUnitOfWork` sözleşmelerini `Application`'da, EF Core uygulamasını `Infrastructure`'da tanımla; `Controller` içinde asla doğrudan `DbContext` çağırma.
4. **DI Yaşam Sürelerini Doğru Seç:**
   * `AddScoped`: `AppDbContext`, `IRepository<>`, `IUnitOfWork`, `ITripService`, `ITicketOrderService`, `ICityService`, `ICompanyService` (HTTP isteği başına bir örnek).
   * `AddTransient`: Durumsuz yardımcı eşleyiciler/hesaplayıcılar (`ISeatLayoutGenerator`, `ITicketPricingCalculator`).
   * `AddSingleton`: Değişmeyen ayar/katalog önbelleği veya salt okunur durumsuz yardımcı sınıflar (`IPnrGenerator`, `TimeProvider`) (`DbContext` kesinlikle Singleton yapılmaz).
5. **Dokümantasyon ve Devir:** Yeni katman/bağımlılık eklenirse [er-diyagrami.md](../../../docs/er-diyagrami.md) ve [AGENTS.md](../../../AGENTS.md) içindeki ağaç güncellenir.

## Kısıtlar
* `Domain` içine EF Core, ASP.NET Core veya JSON serileştirme öznitelikleri sızdırma.
* Katmanlar arası döngüsel proje referansı oluşturma.
