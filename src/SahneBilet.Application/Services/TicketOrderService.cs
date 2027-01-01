using SahneBilet.Application.DTOs.TicketOrders;
using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Application.Mapping;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;
using SahneBilet.Domain.Exceptions;

namespace SahneBilet.Application.Services;

public sealed class TicketOrderService : ITicketOrderService
{
    private readonly ITicketOrderRepository _orderRepository;
    private readonly ITripRepository _tripRepository;
    private readonly ITicketPricingCalculator _pricingCalculator;
    private readonly IPnrGenerator _pnrGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public TicketOrderService(
        ITicketOrderRepository orderRepository,
        ITripRepository tripRepository,
        ITicketPricingCalculator pricingCalculator,
        IPnrGenerator pnrGenerator,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _orderRepository = orderRepository;
        _tripRepository = tripRepository;
        _pricingCalculator = pricingCalculator;
        _pnrGenerator = pnrGenerator;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<TicketOrderResponseDto> PurchaseTicketAsync(
        string userId,
        PurchaseTicketRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedDomainException("Bilet satın almak için giriş yapmanız gerekir.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var createdOrderId = 0;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var outboundTrip = await LoadAndValidateBookableTripAsync(request.OutboundTripId, nowUtc, ct);
            var items = new List<TicketItem>();

            ReserveLeg(outboundTrip, JourneyDirection.Outbound, request.OutboundSeats, items);

            if (request.TripType == TripType.RoundTrip)
            {
                if (!request.ReturnTripId.HasValue || request.ReturnSeats is null || request.ReturnSeats.Count == 0)
                {
                    throw new BusinessValidationException("Gidiş-dönüş siparişi için dönüş seferi ve koltuk seçimi zorunludur.");
                }

                if (request.ReturnTripId.Value == request.OutboundTripId)
                {
                    throw new BusinessValidationException("Gidiş ve dönüş seferleri aynı olamaz.");
                }

                var returnTrip = await LoadAndValidateBookableTripAsync(request.ReturnTripId.Value, nowUtc, ct);
                ValidateRoundTripCompatibility(outboundTrip, returnTrip);

                ReserveLeg(returnTrip, JourneyDirection.Return, request.ReturnSeats, items);
            }

            var pnrCode = await GenerateUniquePnrAsync(ct);

            var order = new TicketOrder
            {
                PnrCode = pnrCode,
                UserId = userId,
                TripType = request.TripType,
                OrderDateUtc = nowUtc,
                TotalAmount = Math.Round(items.Sum(i => i.UnitPrice), 2, MidpointRounding.AwayFromZero),
                Status = OrderStatus.Confirmed,
                ContactEmail = request.ContactEmail.Trim(),
                ContactPhone = request.ContactPhone.Trim(),
                TicketItems = items
            };

            await _orderRepository.AddAsync(order, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            createdOrderId = order.Id;
        }, cancellationToken);

        var loadedOrder = await _orderRepository.GetByIdWithDetailsAsync(createdOrderId, cancellationToken)
            ?? throw new NotFoundException("Oluşturulan bilet siparişi bulunamadı.");

        return loadedOrder.ToDto();
    }

    public async Task<IReadOnlyList<TicketOrderResponseDto>> GetMyOrdersAsync(string userId, CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetByUserIdAsync(userId, cancellationToken);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<TicketOrderResponseDto>> GetAllOrdersAsync(CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetAllWithDetailsAsync(cancellationToken);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<TicketOrderResponseDto> GetByIdAsync(
        int orderId,
        string requesterUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Bilet siparişi bulunamadı (Id: {orderId}).");

        if (!isAdmin && !string.Equals(order.UserId, requesterUserId, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Bu bilet siparişini görüntüleme yetkiniz yok.");
        }

        return order.ToDto();
    }

    public async Task<TicketOrderResponseDto> CancelOrderAsync(
        int orderId,
        string requesterUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var order = await _orderRepository.GetByIdWithDetailsAsync(orderId, ct)
                ?? throw new NotFoundException($"Bilet siparişi bulunamadı (Id: {orderId}).");

            if (!isAdmin && !string.Equals(order.UserId, requesterUserId, StringComparison.Ordinal))
            {
                throw new ForbiddenException("Yalnızca kendi bilet siparişinizi iptal edebilirsiniz.");
            }

            if (order.Status == OrderStatus.Cancelled)
            {
                throw new ConflictException("Bu bilet siparişi zaten iptal edilmiş.");
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            if (!isAdmin && order.TicketItems.Any(i => i.Trip is not null && i.Trip.DepartureTimeUtc <= nowUtc))
            {
                throw new BusinessValidationException("Kalkış saati geçmiş seferlere ait biletler iptal edilemez.");
            }

            order.Status = OrderStatus.Cancelled;
            order.CancelledAtUtc = nowUtc;

            foreach (var itemGroup in order.TicketItems.GroupBy(i => i.TripId))
            {
                var trip = await _tripRepository.GetWithSeatsAsync(itemGroup.Key, ct);
                if (trip is null)
                {
                    continue;
                }

                var releasedCount = 0;
                foreach (var item in itemGroup)
                {
                    var seat = trip.Seats.FirstOrDefault(s => s.Id == item.TripSeatId);
                    if (seat is not null && seat.IsBooked)
                    {
                        seat.IsBooked = false;
                        releasedCount++;
                    }
                }

                trip.AvailableSeats = Math.Min(trip.TotalSeats, trip.AvailableSeats + releasedCount);
                _tripRepository.Update(trip);
            }

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        var updatedOrder = await _orderRepository.GetByIdWithDetailsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Bilet siparişi bulunamadı (Id: {orderId}).");

        return updatedOrder.ToDto();
    }

    private async Task<Trip> LoadAndValidateBookableTripAsync(int tripId, DateTime nowUtc, CancellationToken ct)
    {
        var trip = await _tripRepository.GetWithSeatsAsync(tripId, ct)
            ?? throw new NotFoundException($"Seçilen sefer bulunamadı (Id: {tripId}).");

        if (!trip.IsActive)
        {
            throw new BusinessValidationException($"Sefer ({trip.TripCode}) aktif olmadığı için bilet satın alınamaz.");
        }

        if (trip.Company is { IsActive: false })
        {
            throw new BusinessValidationException($"Firma ({trip.Company.Name}) aktif olmadığı için bilet satın alınamaz.");
        }

        if (trip.DepartureTimeUtc <= nowUtc)
        {
            throw new BusinessValidationException($"Kalkış saati geçmiş sefere ({trip.TripCode}) bilet alınamaz.");
        }

        return trip;
    }

    private static void ValidateRoundTripCompatibility(Trip outboundTrip, Trip returnTrip)
    {
        if (returnTrip.OriginCityId != outboundTrip.DestinationCityId
            || returnTrip.DestinationCityId != outboundTrip.OriginCityId)
        {
            throw new BusinessValidationException("Dönüş seferinin güzergahı gidiş seferinin tersi olmalıdır.");
        }

        if (returnTrip.DepartureTimeUtc < outboundTrip.ArrivalTimeUtc)
        {
            throw new BusinessValidationException("Dönüş seferi kalkış saati, gidiş seferi varış saatinden önce olamaz.");
        }
    }

    private void ReserveLeg(
        Trip trip,
        JourneyDirection direction,
        IReadOnlyList<SeatSelectionRequestDto> selections,
        List<TicketItem> items)
    {
        var normalizedNumbers = selections
            .Select(s => s.SeatNumber.Trim().ToUpperInvariant())
            .ToList();

        if (normalizedNumbers.Distinct(StringComparer.Ordinal).Count() != normalizedNumbers.Count)
        {
            throw new BusinessValidationException("Aynı sefer içinde aynı koltuk numarası birden fazla seçilemez.");
        }

        if (trip.AvailableSeats < selections.Count)
        {
            throw new InsufficientSeatsException($"Sefer ({trip.TripCode}) için yeterli boş koltuk bulunmuyor.");
        }

        var seatLookup = trip.Seats.ToDictionary(s => s.SeatNumber.ToUpperInvariant(), s => s, StringComparer.Ordinal);

        foreach (var selection in selections)
        {
            var seatKey = selection.SeatNumber.Trim().ToUpperInvariant();
            if (!seatLookup.TryGetValue(seatKey, out var seat))
            {
                throw new NotFoundException($"Sefer ({trip.TripCode}) içinde {seatKey} numaralı koltuk bulunamadı.");
            }

            if (seat.IsBooked)
            {
                throw new InsufficientSeatsException($"{trip.TripCode} seferinde {seat.SeatNumber} numaralı koltuk az önce başka bir yolcu tarafından alındı.");
            }

            seat.IsBooked = true;

            var serverPrice = _pricingCalculator.CalculateUnitPrice(
                trip.BasePrice,
                trip.BusinessSurcharge,
                seat.SeatClass);

            items.Add(new TicketItem
            {
                TripId = trip.Id,
                TripSeatId = seat.Id,
                Direction = direction,
                SeatNumber = seat.SeatNumber,
                SeatClass = seat.SeatClass,
                PassengerName = selection.PassengerName.Trim(),
                UnitPrice = serverPrice
            });
        }

        trip.AvailableSeats -= selections.Count;
        _tripRepository.Update(trip);
    }

    private async Task<string> GenerateUniquePnrAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var candidate = _pnrGenerator.Generate();
            if (!await _orderRepository.PnrExistsAsync(candidate, ct))
            {
                return candidate;
            }
        }

        throw new ConflictException("Benzersiz PNR kodu üretilemedi, lütfen tekrar deneyiniz.");
    }
}
