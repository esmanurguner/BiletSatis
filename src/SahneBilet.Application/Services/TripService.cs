using SahneBilet.Application.DTOs.Trips;
using SahneBilet.Application.Helpers;
using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Application.Mapping;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Exceptions;

namespace SahneBilet.Application.Services;

public sealed class TripService : ITripService
{
    private readonly ITripRepository _tripRepository;
    private readonly IRepository<Company> _companyRepository;
    private readonly IRepository<City> _cityRepository;
    private readonly ISeatLayoutGenerator _seatLayoutGenerator;
    private readonly ITicketPricingCalculator _pricingCalculator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public TripService(
        ITripRepository tripRepository,
        IRepository<Company> companyRepository,
        IRepository<City> cityRepository,
        ISeatLayoutGenerator seatLayoutGenerator,
        ITicketPricingCalculator pricingCalculator,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _tripRepository = tripRepository;
        _companyRepository = companyRepository;
        _cityRepository = cityRepository;
        _seatLayoutGenerator = seatLayoutGenerator;
        _pricingCalculator = pricingCalculator;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<TripSearchResultDto> SearchTripsAsync(TripSearchQueryDto query, CancellationToken cancellationToken = default)
    {
        if (query.OriginCityId.HasValue && query.DestinationCityId.HasValue
            && query.OriginCityId.Value == query.DestinationCityId.Value)
        {
            throw new BusinessValidationException("Kalkış ve varış şehirleri aynı olamaz.");
        }

        if (query.DepartureDate.HasValue && query.ReturnDate.HasValue
            && query.ReturnDate.Value < query.DepartureDate.Value)
        {
            throw new BusinessValidationException("Dönüş tarihi gidiş tarihinden önce olamaz.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        DateTime? depStart = null;
        DateTime? depEnd = null;
        if (query.DepartureDate.HasValue)
        {
            (depStart, depEnd) = TurkeyTimeHelper.GetUtcBoundsForDate(query.DepartureDate.Value);
        }

        var outboundRaw = await _tripRepository.SearchAsync(
            query.TransportMode,
            query.OriginCityId,
            query.DestinationCityId,
            depStart,
            depEnd,
            query.CompanyId,
            onlyActiveAndUpcoming: true,
            utcNow: nowUtc,
            cancellationToken: cancellationToken);

        var outboundTrips = SortTrips(outboundRaw, query.SortBy).Select(t => t.ToListItemDto()).ToList();

        var isRoundTrip = query.ReturnDate.HasValue && query.OriginCityId.HasValue && query.DestinationCityId.HasValue;
        IReadOnlyList<TripListItemDto> returnTrips = Array.Empty<TripListItemDto>();

        if (isRoundTrip)
        {
            var (retStart, retEnd) = TurkeyTimeHelper.GetUtcBoundsForDate(query.ReturnDate!.Value);
            var returnRaw = await _tripRepository.SearchAsync(
                query.TransportMode,
                query.DestinationCityId,
                query.OriginCityId,
                retStart,
                retEnd,
                query.CompanyId,
                onlyActiveAndUpcoming: true,
                utcNow: nowUtc,
                cancellationToken: cancellationToken);

            returnTrips = SortTrips(returnRaw, query.SortBy).Select(t => t.ToListItemDto()).ToList();
        }

        return new TripSearchResultDto
        {
            OutboundTrips = outboundTrips,
            ReturnTrips = returnTrips,
            IsRoundTrip = isRoundTrip
        };
    }

    public async Task<IReadOnlyList<TripListItemDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default)
    {
        var trips = await _tripRepository.GetAllWithDetailsAsync(cancellationToken);
        return trips
            .OrderByDescending(t => t.DepartureTimeUtc)
            .Select(t => t.ToListItemDto())
            .ToList();
    }

    public async Task<TripDetailDto> GetByIdAsync(int id, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetWithSeatsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Sefer bulunamadı (Id: {id}).");

        if (!includeInactive && (!trip.IsActive || trip.Company is { IsActive: false }))
        {
            throw new NotFoundException($"Sefer bulunamadı (Id: {id}).");
        }

        return MapDetail(trip);
    }

    public async Task<IReadOnlyList<TripSeatDto>> GetSeatsByTripIdAsync(int tripId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetWithSeatsAsync(tripId, cancellationToken)
            ?? throw new NotFoundException($"Sefer bulunamadı (Id: {tripId}).");

        if (!includeInactive && (!trip.IsActive || trip.Company is { IsActive: false }))
        {
            throw new NotFoundException($"Sefer bulunamadı (Id: {tripId}).");
        }

        return trip.Seats
            .OrderBy(s => s.RowIndex)
            .ThenBy(s => s.ColumnIndex)
            .Select(s => s.ToDto(trip, _pricingCalculator))
            .ToList();
    }

    public async Task<TripDetailDto> CreateAsync(CreateTripRequestDto request, CancellationToken cancellationToken = default)
    {
        var company = await _companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new NotFoundException($"Firma bulunamadı (Id: {request.CompanyId}).");

        if (!company.IsActive)
        {
            throw new BusinessValidationException("Pasif durumdaki bir firmaya yeni sefer eklenemez.");
        }

        var originCity = await _cityRepository.GetByIdAsync(request.OriginCityId, cancellationToken)
            ?? throw new NotFoundException($"Kalkış şehri bulunamadı (Id: {request.OriginCityId}).");

        var destinationCity = await _cityRepository.GetByIdAsync(request.DestinationCityId, cancellationToken)
            ?? throw new NotFoundException($"Varış şehri bulunamadı (Id: {request.DestinationCityId}).");

        var seats = _seatLayoutGenerator.GenerateSeats(request.SeatLayoutType, request.TotalSeats);

        var trip = new Trip
        {
            TripCode = request.TripCode.Trim().ToUpperInvariant(),
            TransportMode = company.TransportMode,
            CompanyId = company.Id,
            OriginCityId = originCity.Id,
            DestinationCityId = destinationCity.Id,
            DepartureTerminal = request.DepartureTerminal.Trim(),
            ArrivalTerminal = request.ArrivalTerminal.Trim(),
            DepartureTimeUtc = TurkeyTimeHelper.EnsureUtc(request.DepartureTimeUtc),
            ArrivalTimeUtc = TurkeyTimeHelper.EnsureUtc(request.ArrivalTimeUtc),
            BasePrice = Math.Round(request.BasePrice, 2, MidpointRounding.AwayFromZero),
            BusinessSurcharge = Math.Round(request.BusinessSurcharge, 2, MidpointRounding.AwayFromZero),
            SeatLayoutType = request.SeatLayoutType,
            TotalSeats = seats.Count,
            AvailableSeats = seats.Count,
            IsActive = request.IsActive,
            Seats = seats.ToList()
        };

        await _tripRepository.AddAsync(trip, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _tripRepository.GetWithSeatsAsync(trip.Id, cancellationToken)
            ?? throw new NotFoundException($"Oluşturulan sefer okunamadı (Id: {trip.Id}).");

        return MapDetail(created);
    }

    public async Task<TripDetailDto> UpdateAsync(int id, UpdateTripRequestDto request, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetWithSeatsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Sefer bulunamadı (Id: {id}).");

        var company = await _companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new NotFoundException($"Firma bulunamadı (Id: {request.CompanyId}).");

        if (!company.IsActive)
        {
            throw new BusinessValidationException("Pasif durumdaki bir firma sefere atanamaz.");
        }

        _ = await _cityRepository.GetByIdAsync(request.OriginCityId, cancellationToken)
            ?? throw new NotFoundException($"Kalkış şehri bulunamadı (Id: {request.OriginCityId}).");

        _ = await _cityRepository.GetByIdAsync(request.DestinationCityId, cancellationToken)
            ?? throw new NotFoundException($"Varış şehri bulunamadı (Id: {request.DestinationCityId}).");

        var normalizedDepartureUtc = TurkeyTimeHelper.EnsureUtc(request.DepartureTimeUtc);
        var hasOrders = await _tripRepository.HasOrdersAsync(id, cancellationToken);
        if (hasOrders && (trip.CompanyId != company.Id
                          || trip.OriginCityId != request.OriginCityId
                          || trip.DestinationCityId != request.DestinationCityId
                          || trip.DepartureTimeUtc != normalizedDepartureUtc))
        {
            throw new ConflictException(
                "Bilet satılmış seferin firma, güzergah veya kalkış saati değiştirilemez; yalnızca ücret ve aktiflik durumu güncellenebilir.");
        }

        trip.TripCode = request.TripCode.Trim().ToUpperInvariant();
        trip.CompanyId = company.Id;
        trip.TransportMode = company.TransportMode;
        trip.OriginCityId = request.OriginCityId;
        trip.DestinationCityId = request.DestinationCityId;
        trip.DepartureTerminal = request.DepartureTerminal.Trim();
        trip.ArrivalTerminal = request.ArrivalTerminal.Trim();
        trip.DepartureTimeUtc = normalizedDepartureUtc;
        trip.ArrivalTimeUtc = TurkeyTimeHelper.EnsureUtc(request.ArrivalTimeUtc);
        trip.BasePrice = Math.Round(request.BasePrice, 2, MidpointRounding.AwayFromZero);
        trip.BusinessSurcharge = Math.Round(request.BusinessSurcharge, 2, MidpointRounding.AwayFromZero);
        trip.IsActive = request.IsActive;

        _tripRepository.Update(trip);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _tripRepository.GetWithSeatsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Sefer bulunamadı (Id: {id}).");

        return MapDetail(updated);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Sefer bulunamadı (Id: {id}).");

        if (await _tripRepository.HasOrdersAsync(id, cancellationToken))
        {
            throw new ConflictException("Bu sefere ait bilet siparişi bulunduğu için silinemez; seferi pasife alabilirsiniz.");
        }

        _tripRepository.Remove(trip);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private TripDetailDto MapDetail(Trip trip) => new()
    {
        Trip = trip.ToListItemDto(),
        Seats = trip.Seats
            .OrderBy(s => s.RowIndex)
            .ThenBy(s => s.ColumnIndex)
            .Select(s => s.ToDto(trip, _pricingCalculator))
            .ToList()
    };

    private static IEnumerable<Trip> SortTrips(IReadOnlyList<Trip> trips, string? sortBy) =>
        (sortBy ?? string.Empty).ToLowerInvariant() switch
        {
            "price_asc" => trips.OrderBy(t => t.BasePrice).ThenBy(t => t.DepartureTimeUtc),
            "price_desc" => trips.OrderByDescending(t => t.BasePrice).ThenBy(t => t.DepartureTimeUtc),
            "duration_asc" => trips.OrderBy(t => t.ArrivalTimeUtc - t.DepartureTimeUtc).ThenBy(t => t.BasePrice),
            _ => trips.OrderBy(t => t.DepartureTimeUtc).ThenBy(t => t.BasePrice)
        };
}
