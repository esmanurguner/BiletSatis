using SahneBilet.Application.DTOs.Cities;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Application.Mapping;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Exceptions;

namespace SahneBilet.Application.Services;

public sealed class CityService : ICityService
{
    private readonly IRepository<City> _cityRepository;
    private readonly IRepository<Trip> _tripRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CityService(
        IRepository<City> cityRepository,
        IRepository<Trip> tripRepository,
        IUnitOfWork unitOfWork)
    {
        _cityRepository = cityRepository;
        _tripRepository = tripRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CityDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var cities = await _cityRepository.GetAllAsync(cancellationToken);
        return cities.OrderBy(c => c.Name).Select(c => c.ToDto()).ToList();
    }

    public async Task<CityDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var city = await _cityRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Şehir bulunamadı (Id: {id}).");
        return city.ToDto();
    }

    public async Task<CityDto> CreateAsync(CreateCityRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var exists = await _cityRepository.AnyAsync(
            c => c.Name.ToLower() == normalizedName.ToLower() || c.Code == normalizedCode,
            cancellationToken);

        if (exists)
        {
            throw new ConflictException("Bu isim veya şehir koduna sahip bir kayıt zaten mevcut.");
        }

        var city = new City
        {
            Name = normalizedName,
            Code = normalizedCode,
            HasBusTerminal = request.HasBusTerminal,
            HasTrainStation = request.HasTrainStation,
            HasAirport = request.HasAirport
        };

        await _cityRepository.AddAsync(city, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return city.ToDto();
    }

    public async Task<CityDto> UpdateAsync(int id, UpdateCityRequestDto request, CancellationToken cancellationToken = default)
    {
        var city = await _cityRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Şehir bulunamadı (Id: {id}).");

        var normalizedName = request.Name.Trim();
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var duplicate = await _cityRepository.AnyAsync(
            c => c.Id != id && (c.Name.ToLower() == normalizedName.ToLower() || c.Code == normalizedCode),
            cancellationToken);

        if (duplicate)
        {
            throw new ConflictException("Başka bir şehir aynı isim veya kodu kullanıyor.");
        }

        city.Name = normalizedName;
        city.Code = normalizedCode;
        city.HasBusTerminal = request.HasBusTerminal;
        city.HasTrainStation = request.HasTrainStation;
        city.HasAirport = request.HasAirport;

        _cityRepository.Update(city);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return city.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var city = await _cityRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Şehir bulunamadı (Id: {id}).");

        var hasTrips = await _tripRepository.AnyAsync(
            t => t.OriginCityId == id || t.DestinationCityId == id,
            cancellationToken);

        if (hasTrips)
        {
            throw new ConflictException("Bu şehre bağlı seferler bulunduğu için silinemez.");
        }

        _cityRepository.Remove(city);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
