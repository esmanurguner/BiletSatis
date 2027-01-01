using SahneBilet.Application.DTOs.TicketOrders;
using SahneBilet.Application.Services;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;
using SahneBilet.Domain.Exceptions;
using SahneBilet.Tests.Fakes;
using Xunit;

namespace SahneBilet.Tests.Services;

public sealed class TicketOrderServiceTests
{
    private static (TicketOrderService Service, FakeTripRepository TripRepo, FakeTicketOrderRepository OrderRepo) CreateSut(
        DateTimeOffset? fixedUtcNow = null)
    {
        var timeProvider = new FixedTimeProvider(fixedUtcNow ?? new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var tripRepo = new FakeTripRepository();
        var orderRepo = new FakeTicketOrderRepository();
        var unitOfWork = new FakeUnitOfWork();

        var service = new TicketOrderService(
            orderRepo,
            tripRepo,
            new TicketPricingCalculator(),
            new PnrGenerator(),
            unitOfWork,
            timeProvider);

        return (service, tripRepo, orderRepo);
    }

    private static Trip BuildSampleTrip(
        int id,
        int originId,
        int destId,
        DateTime depUtc,
        DateTime arrUtc,
        decimal basePrice,
        decimal surcharge,
        SeatLayoutType layoutType = SeatLayoutType.Bus2Plus1)
    {
        var ist = new City { Id = originId, Name = originId == 1 ? "İstanbul" : "Ankara", Code = originId == 1 ? "IST" : "ANK" };
        var ank = new City { Id = destId, Name = destId == 2 ? "Ankara" : "İstanbul", Code = destId == 2 ? "ANK" : "IST" };
        var company = new Company { Id = 1, Name = "Kamil Koç", TransportMode = TransportMode.Bus, BrandColor = "#0077C8", IsActive = true };

        var seats = new SeatLayoutGenerator().GenerateSeats(layoutType, 12).ToList();
        for (var i = 0; i < seats.Count; i++)
        {
            seats[i].Id = id * 100 + i + 1;
            seats[i].TripId = id;
        }

        return new Trip
        {
            Id = id,
            TripCode = $"TST-{id}",
            TransportMode = TransportMode.Bus,
            CompanyId = company.Id,
            Company = company,
            OriginCityId = originId,
            OriginCity = ist,
            DestinationCityId = destId,
            DestinationCity = ank,
            DepartureTerminal = "Esenler Otogarı",
            ArrivalTerminal = "AŞTİ Otogarı",
            DepartureTimeUtc = depUtc,
            ArrivalTimeUtc = arrUtc,
            BasePrice = basePrice,
            BusinessSurcharge = surcharge,
            SeatLayoutType = layoutType,
            TotalSeats = seats.Count,
            AvailableSeats = seats.Count,
            IsActive = true,
            Seats = seats
        };
    }

    [Fact]
    public async Task PurchaseTicketAsync_WhenOneWaySeatsAvailable_LocksSeatsCalculatesServerPriceAndCreatesPnr()
    {
        // Arrange
        var (service, tripRepo, _) = CreateSut();
        var trip = BuildSampleTrip(
            id: 1,
            originId: 1,
            destId: 2,
            depUtc: new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc),
            arrUtc: new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc),
            basePrice: 800m,
            surcharge: 150m,
            SeatLayoutType.Bus2Plus1);
        tripRepo.Seed(trip);

        var request = new PurchaseTicketRequestDto
        {
            TripType = TripType.OneWay,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto>
            {
                new() { SeatNumber = "1A", PassengerName = "Ayşe Yılmaz" }, // Comfort (+150) => 950
                new() { SeatNumber = "1B", PassengerName = "Mehmet Kaya" }  // Standard => 800
            },
            ContactEmail = "ayse@ornek.com",
            ContactPhone = "05551112233"
        };

        // Act
        var result = await service.PurchaseTicketAsync("user-1", request);

        // Assert
        Assert.Equal(8, result.PnrCode.Length);
        Assert.Equal(OrderStatus.Confirmed, result.Status);
        Assert.Equal(1750m, result.TotalAmount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(trip.TotalSeats - 2, trip.AvailableSeats);
        Assert.True(trip.Seats.First(s => s.SeatNumber == "1A").IsBooked);
        Assert.True(trip.Seats.First(s => s.SeatNumber == "1B").IsBooked);
    }

    [Fact]
    public async Task PurchaseTicketAsync_WhenRoundTripValid_BooksBothDirectionsAndSumsTotalPrice()
    {
        // Arrange
        var (service, tripRepo, _) = CreateSut();
        var outbound = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 7, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc),
            basePrice: 700m, surcharge: 100m, SeatLayoutType.Bus2Plus1);
        var inbound = BuildSampleTrip(2, 2, 1,
            new DateTime(2027, 1, 3, 15, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 3, 20, 0, 0, DateTimeKind.Utc),
            basePrice: 750m, surcharge: 100m, SeatLayoutType.Bus2Plus1);
        tripRepo.Seed(outbound, inbound);

        var request = new PurchaseTicketRequestDto
        {
            TripType = TripType.RoundTrip,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1B", PassengerName = "Ali Demir" } },
            ReturnTripId = 2,
            ReturnSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1A", PassengerName = "Ali Demir" } },
            ContactEmail = "ali@ornek.com",
            ContactPhone = "05559998877"
        };

        // Act
        var result = await service.PurchaseTicketAsync("user-1", request);

        // Assert
        Assert.Equal(TripType.RoundTrip, result.TripType);
        Assert.Equal(1550m, result.TotalAmount); // 700 + (750 + 100)
        Assert.Equal(outbound.TotalSeats - 1, outbound.AvailableSeats);
        Assert.Equal(inbound.TotalSeats - 1, inbound.AvailableSeats);
    }

    [Fact]
    public async Task PurchaseTicketAsync_WhenSeatAlreadyBooked_ThrowsInsufficientSeatsExceptionAndPreservesStock()
    {
        // Arrange
        var (service, tripRepo, _) = CreateSut();
        var trip = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc),
            basePrice: 600m, surcharge: 0m);
        trip.Seats.First(s => s.SeatNumber == "1A").IsBooked = true;
        trip.AvailableSeats = trip.TotalSeats - 1;
        var initialAvailable = trip.AvailableSeats;
        tripRepo.Seed(trip);

        var request = new PurchaseTicketRequestDto
        {
            TripType = TripType.OneWay,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1A", PassengerName = "Can Öz" } },
            ContactEmail = "can@ornek.com",
            ContactPhone = "05550001122"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InsufficientSeatsException>(() => service.PurchaseTicketAsync("user-1", request));
        Assert.Equal(initialAvailable, trip.AvailableSeats);
    }

    [Fact]
    public async Task PurchaseTicketAsync_WhenReturnDepartsBeforeOutboundArrives_ThrowsBusinessValidationException()
    {
        // Arrange
        var (service, tripRepo, _) = CreateSut();
        var outbound = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 16, 0, 0, DateTimeKind.Utc),
            basePrice: 700m, surcharge: 100m);
        var invalidReturn = BuildSampleTrip(2, 2, 1,
            new DateTime(2027, 1, 2, 15, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 21, 0, 0, DateTimeKind.Utc),
            basePrice: 700m, surcharge: 100m);
        tripRepo.Seed(outbound, invalidReturn);

        var request = new PurchaseTicketRequestDto
        {
            TripType = TripType.RoundTrip,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1B", PassengerName = "Deniz Ak" } },
            ReturnTripId = 2,
            ReturnSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1B", PassengerName = "Deniz Ak" } },
            ContactEmail = "deniz@ornek.com",
            ContactPhone = "05553334455"
        };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessValidationException>(() => service.PurchaseTicketAsync("user-1", request));
    }

    [Fact]
    public async Task CancelOrderAsync_WhenConfirmedOrderBelongsToOwner_ReleasesSeatsAndUpdatesStatus()
    {
        // Arrange
        var (service, tripRepo, orderRepo) = CreateSut();
        var trip = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc),
            basePrice: 800m, surcharge: 100m);
        tripRepo.Seed(trip);

        var created = await service.PurchaseTicketAsync("user-1", new PurchaseTicketRequestDto
        {
            TripType = TripType.OneWay,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1A", PassengerName = "Ece Su" } },
            ContactEmail = "ece@ornek.com",
            ContactPhone = "05554443322"
        });

        // OrderRepository needs Trip navigation for GetByIdWithDetailsAsync in fake
        var storedOrder = await orderRepo.GetByIdWithDetailsAsync(created.Id);
        foreach (var item in storedOrder!.TicketItems)
        {
            item.Trip = trip;
        }

        // Act
        var cancelled = await service.CancelOrderAsync(created.Id, "user-1", isAdmin: false);

        // Assert
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.CancelledAtUtc);
        Assert.Equal(trip.TotalSeats, trip.AvailableSeats);
        Assert.False(trip.Seats.First(s => s.SeatNumber == "1A").IsBooked);
    }

    [Fact]
    public async Task CancelOrderAsync_WhenCalledByDifferentNonAdminUser_ThrowsForbiddenException()
    {
        // Arrange
        var (service, tripRepo, _) = CreateSut();
        var trip = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc),
            basePrice: 800m, surcharge: 100m);
        tripRepo.Seed(trip);

        var created = await service.PurchaseTicketAsync("owner-user", new PurchaseTicketRequestDto
        {
            TripType = TripType.OneWay,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1B", PassengerName = "Mert Can" } },
            ContactEmail = "mert@ornek.com",
            ContactPhone = "05552223344"
        });

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.CancelOrderAsync(created.Id, "other-user", isAdmin: false));
    }

    [Fact]
    public async Task PurchaseTicketAsync_WhenCompanyIsInactive_ThrowsBusinessValidationException()
    {
        // Arrange
        var (service, tripRepo, _) = CreateSut();
        var trip = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc),
            basePrice: 800m, surcharge: 100m);
        trip.Company!.IsActive = false;
        tripRepo.Seed(trip);

        var request = new PurchaseTicketRequestDto
        {
            TripType = TripType.OneWay,
            OutboundTripId = 1,
            OutboundSeats = new List<SeatSelectionRequestDto> { new() { SeatNumber = "1A", PassengerName = "Selin Ak" } },
            ContactEmail = "selin@ornek.com",
            ContactPhone = "05556667788"
        };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessValidationException>(() => service.PurchaseTicketAsync("user-1", request));
    }

    [Fact]
    public async Task CancelOrderAsync_WhenTripAlreadyDepartedAndNotAdmin_ThrowsBusinessValidationException()
    {
        // Arrange
        var (service, tripRepo, orderRepo) = CreateSut(new DateTimeOffset(2027, 1, 2, 10, 0, 0, TimeSpan.Zero));
        var pastTrip = BuildSampleTrip(1, 1, 2,
            new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc),
            basePrice: 800m, surcharge: 100m);
        tripRepo.Seed(pastTrip);

        var order = new TicketOrder
        {
            Id = 50,
            PnrCode = "PAST1234",
            UserId = "user-1",
            TripType = TripType.OneWay,
            OrderDateUtc = new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc),
            TotalAmount = 800m,
            Status = OrderStatus.Confirmed,
            TicketItems = new List<TicketItem>
            {
                new()
                {
                    Id = 1,
                    TicketOrderId = 50,
                    TripId = 1,
                    Trip = pastTrip,
                    TripSeatId = pastTrip.Seats.First().Id,
                    SeatNumber = "1B",
                    PassengerName = "Ece Su",
                    UnitPrice = 800m
                }
            }
        };
        orderRepo.Seed(order);

        // Act & Assert
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            service.CancelOrderAsync(50, "user-1", isAdmin: false));
    }
}
