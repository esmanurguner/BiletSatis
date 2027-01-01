using SahneBilet.Application.DTOs.Trips;
using SahneBilet.Application.Services;
using SahneBilet.Application.Validators;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;
using SahneBilet.Domain.Exceptions;
using SahneBilet.Tests.Fakes;
using Xunit;

namespace SahneBilet.Tests.Services;

public sealed class TripAndValidatorTests
{
    [Fact]
    public async Task SearchTripsAsync_WhenFilteredByRouteDateAndSortedByPriceAsc_ReturnsSortedCompanyOffers()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero));
        var tripRepo = new FakeTripRepository();
        var companyRepo = new InMemoryRepository<Company>();
        var cityRepo = new InMemoryRepository<City>();

        var ist = new City { Id = 1, Name = "İstanbul", Code = "IST" };
        var ank = new City { Id = 2, Name = "Ankara", Code = "ANK" };
        var c1 = new Company { Id = 1, Name = "Kamil Koç", TransportMode = TransportMode.Bus, IsActive = true };
        var c2 = new Company { Id = 2, Name = "Metro Turizm", TransportMode = TransportMode.Bus, IsActive = true };
        cityRepo.Seed(ist, ank);
        companyRepo.Seed(c1, c2);

        tripRepo.Seed(
            new Trip
            {
                Id = 10,
                TripCode = "KML-10",
                TransportMode = TransportMode.Bus,
                CompanyId = 1,
                Company = c1,
                OriginCityId = 1,
                OriginCity = ist,
                DestinationCityId = 2,
                DestinationCity = ank,
                DepartureTimeUtc = new DateTime(2027, 1, 2, 7, 0, 0, DateTimeKind.Utc), // TR 10:00
                ArrivalTimeUtc = new DateTime(2027, 1, 2, 13, 0, 0, DateTimeKind.Utc),
                BasePrice = 850m,
                BusinessSurcharge = 150m,
                TotalSeats = 24,
                AvailableSeats = 20,
                IsActive = true
            },
            new Trip
            {
                Id = 11,
                TripCode = "MTR-11",
                TransportMode = TransportMode.Bus,
                CompanyId = 2,
                Company = c2,
                OriginCityId = 1,
                OriginCity = ist,
                DestinationCityId = 2,
                DestinationCity = ank,
                DepartureTimeUtc = new DateTime(2027, 1, 2, 9, 0, 0, DateTimeKind.Utc), // TR 12:00
                ArrivalTimeUtc = new DateTime(2027, 1, 2, 15, 0, 0, DateTimeKind.Utc),
                BasePrice = 690m,
                BusinessSurcharge = 0m,
                TotalSeats = 24,
                AvailableSeats = 24,
                IsActive = true
            });

        var service = new TripService(
            tripRepo,
            companyRepo,
            cityRepo,
            new SeatLayoutGenerator(),
            new TicketPricingCalculator(),
            new FakeUnitOfWork(),
            timeProvider);

        // Act
        var result = await service.SearchTripsAsync(new TripSearchQueryDto
        {
            TransportMode = TransportMode.Bus,
            OriginCityId = 1,
            DestinationCityId = 2,
            DepartureDate = new DateOnly(2027, 1, 2),
            SortBy = "price_asc"
        });

        // Assert
        Assert.Equal(2, result.OutboundTrips.Count);
        Assert.Equal("Metro Turizm", result.OutboundTrips[0].CompanyName);
        Assert.Equal(690m, result.OutboundTrips[0].BasePrice);
        Assert.Equal("Kamil Koç", result.OutboundTrips[1].CompanyName);
    }

    [Fact]
    public async Task SearchTripsAsync_WhenOriginEqualsDestination_ThrowsBusinessValidationException()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero));
        var service = new TripService(
            new FakeTripRepository(),
            new InMemoryRepository<Company>(),
            new InMemoryRepository<City>(),
            new SeatLayoutGenerator(),
            new TicketPricingCalculator(),
            new FakeUnitOfWork(),
            timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            service.SearchTripsAsync(new TripSearchQueryDto { OriginCityId = 1, DestinationCityId = 1 }));
    }

    [Fact]
    public async Task CreateTripAsync_WhenValid_GeneratesSeatMapAndSetsInitialAvailability()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero));
        var tripRepo = new FakeTripRepository();
        var companyRepo = new InMemoryRepository<Company>();
        var cityRepo = new InMemoryRepository<City>();

        companyRepo.Seed(new Company { Id = 1, Name = "TCDD YHT", TransportMode = TransportMode.Train, IsActive = true });
        cityRepo.Seed(new City { Id = 1, Name = "İstanbul", Code = "IST" }, new City { Id = 2, Name = "Ankara", Code = "ANK" });

        var service = new TripService(
            tripRepo,
            companyRepo,
            cityRepo,
            new SeatLayoutGenerator(),
            new TicketPricingCalculator(),
            new FakeUnitOfWork(),
            timeProvider);

        // Act
        var created = await service.CreateAsync(new CreateTripRequestDto
        {
            TripCode = "yht-900",
            CompanyId = 1,
            OriginCityId = 1,
            DestinationCityId = 2,
            DepartureTerminal = "Söğütlüçeşme YHT",
            ArrivalTerminal = "Ankara YHT",
            DepartureTimeUtc = new DateTime(2027, 1, 3, 10, 0, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2027, 1, 3, 14, 30, 0, DateTimeKind.Utc),
            BasePrice = 550m,
            BusinessSurcharge = 250m,
            SeatLayoutType = SeatLayoutType.Train2Plus2,
            TotalSeats = 16
        });

        // Assert
        Assert.Equal("YHT-900", created.Trip.TripCode);
        Assert.Equal(TransportMode.Train, created.Trip.TransportMode);
        Assert.Equal(16, created.Trip.TotalSeats);
        Assert.Equal(16, created.Trip.AvailableSeats);
        Assert.Equal(16, created.Seats.Count);
        Assert.Contains(created.Seats, s => s.SeatClass == SeatClass.Business && s.Price == 800m);
        Assert.Contains(created.Seats, s => s.SeatClass == SeatClass.Standard && s.Price == 550m);
    }

    [Fact]
    public async Task CreateTripValidator_WhenDepartureDateIsInPast_FailsValidation()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2027, 1, 5, 12, 0, 0, TimeSpan.Zero));
        var validator = new CreateTripRequestValidator(timeProvider);

        var dto = new CreateTripRequestDto
        {
            TripCode = "TK-100",
            CompanyId = 1,
            OriginCityId = 1,
            DestinationCityId = 2,
            DepartureTerminal = "IST",
            ArrivalTerminal = "ESB",
            DepartureTimeUtc = new DateTime(2027, 1, 4, 12, 0, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2027, 1, 4, 13, 15, 0, DateTimeKind.Utc),
            BasePrice = 1500m,
            BusinessSurcharge = 500m,
            SeatLayoutType = SeatLayoutType.Flight3Plus3
        };

        // Act
        var result = await validator.ValidateAsync(dto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTripRequestDto.DepartureTimeUtc));
    }

    [Fact]
    public async Task GetByIdAsync_WhenTripIsInactiveAndPublic_ThrowsNotFoundException()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero));
        var tripRepo = new FakeTripRepository();
        tripRepo.Seed(new Trip
        {
            Id = 99,
            TripCode = "OFF-99",
            IsActive = false,
            Company = new Company { Id = 1, Name = "Pasif Firma", IsActive = true }
        });

        var service = new TripService(
            tripRepo,
            new InMemoryRepository<Company>(),
            new InMemoryRepository<City>(),
            new SeatLayoutGenerator(),
            new TicketPricingCalculator(),
            new FakeUnitOfWork(),
            timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(99, includeInactive: false));
    }

    [Fact]
    public async Task UpdateAsync_WhenTripHasOrdersAndRouteChanged_ThrowsConflictException()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero));
        var tripRepo = new FakeTripRepository();
        var companyRepo = new InMemoryRepository<Company>();
        var cityRepo = new InMemoryRepository<City>();

        var c1 = new Company { Id = 1, Name = "Kamil Koç", TransportMode = TransportMode.Bus, IsActive = true };
        var ist = new City { Id = 1, Name = "İstanbul", Code = "IST" };
        var ank = new City { Id = 2, Name = "Ankara", Code = "ANK" };
        var izm = new City { Id = 3, Name = "İzmir", Code = "IZM" };
        companyRepo.Seed(c1);
        cityRepo.Seed(ist, ank, izm);

        tripRepo.Seed(new Trip
        {
            Id = 77,
            TripCode = "KML-77",
            TransportMode = TransportMode.Bus,
            CompanyId = 1,
            Company = c1,
            OriginCityId = 1,
            DestinationCityId = 2,
            DepartureTimeUtc = new DateTime(2027, 1, 3, 10, 0, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2027, 1, 3, 16, 0, 0, DateTimeKind.Utc),
            BasePrice = 800m,
            IsActive = true
        });
        tripRepo.MarkHasOrders(77);

        var service = new TripService(
            tripRepo,
            companyRepo,
            cityRepo,
            new SeatLayoutGenerator(),
            new TicketPricingCalculator(),
            new FakeUnitOfWork(),
            timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(77, new UpdateTripRequestDto
        {
            TripCode = "KML-77",
            CompanyId = 1,
            OriginCityId = 1,
            DestinationCityId = 3, // Değiştirildi!
            DepartureTerminal = "Esenler",
            ArrivalTerminal = "İzmir",
            DepartureTimeUtc = new DateTime(2027, 1, 3, 10, 0, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2027, 1, 3, 17, 0, 0, DateTimeKind.Utc),
            BasePrice = 850m,
            BusinessSurcharge = 100m,
            IsActive = true
        }));
    }
}
