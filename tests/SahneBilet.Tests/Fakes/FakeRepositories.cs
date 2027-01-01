using System.Linq.Expressions;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Domain.Common;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Tests.Fakes;

public sealed class FixedTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;
}

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCallCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCallCount++;
        return Task.FromResult(1);
    }

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default) =>
        action(cancellationToken);
}

public class InMemoryRepository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly List<T> Items = new();
    private int _nextId = 1;

    public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

    public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<T>>(Items.ToList());

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.AsQueryable().Any(predicate));

    public virtual Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        if (entity.Id == 0)
        {
            entity.Id = _nextId++;
        }

        Items.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(T entity)
    {
        var idx = Items.FindIndex(x => x.Id == entity.Id);
        if (idx >= 0)
        {
            Items[idx] = entity;
        }
    }

    public void Remove(T entity) => Items.Remove(entity);

    public void Seed(params T[] entities)
    {
        foreach (var e in entities)
        {
            if (e.Id == 0)
            {
                e.Id = _nextId++;
            }
            else if (e.Id >= _nextId)
            {
                _nextId = e.Id + 1;
            }

            Items.Add(e);
        }
    }
}

public sealed class FakeTripRepository : InMemoryRepository<Trip>, ITripRepository
{
    private readonly HashSet<int> _tripsWithOrders = new();
    private int _nextSeatId = 100;

    public void MarkHasOrders(int tripId) => _tripsWithOrders.Add(tripId);

    public override Task AddAsync(Trip entity, CancellationToken cancellationToken = default)
    {
        foreach (var seat in entity.Seats)
        {
            if (seat.Id == 0)
            {
                seat.Id = _nextSeatId++;
            }
        }

        return base.AddAsync(entity, cancellationToken);
    }

    public Task<IReadOnlyList<Trip>> SearchAsync(
        TransportMode? transportMode,
        int? originCityId,
        int? destinationCityId,
        DateTime? departureStartUtc,
        DateTime? departureEndUtc,
        int? companyId,
        bool onlyActiveAndUpcoming,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Trip> query = Items;

        if (onlyActiveAndUpcoming)
        {
            query = query.Where(t => t.IsActive && t.DepartureTimeUtc > utcNow && (t.Company?.IsActive ?? true));
        }

        if (transportMode.HasValue)
        {
            query = query.Where(t => t.TransportMode == transportMode.Value);
        }

        if (originCityId.HasValue)
        {
            query = query.Where(t => t.OriginCityId == originCityId.Value);
        }

        if (destinationCityId.HasValue)
        {
            query = query.Where(t => t.DestinationCityId == destinationCityId.Value);
        }

        if (departureStartUtc.HasValue && departureEndUtc.HasValue)
        {
            query = query.Where(t => t.DepartureTimeUtc >= departureStartUtc.Value && t.DepartureTimeUtc < departureEndUtc.Value);
        }

        if (companyId.HasValue)
        {
            query = query.Where(t => t.CompanyId == companyId.Value);
        }

        return Task.FromResult<IReadOnlyList<Trip>>(query.ToList());
    }

    public Task<Trip?> GetWithSeatsAsync(int tripId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(t => t.Id == tripId));

    public Task<IReadOnlyList<Trip>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Trip>>(Items.ToList());

    public Task<bool> HasOrdersAsync(int tripId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_tripsWithOrders.Contains(tripId));
}

public sealed class FakeTicketOrderRepository : InMemoryRepository<TicketOrder>, ITicketOrderRepository
{
    public Task<IReadOnlyList<TicketOrder>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TicketOrder>>(
            Items.Where(o => o.UserId == userId).OrderByDescending(o => o.OrderDateUtc).ToList());

    public Task<IReadOnlyList<TicketOrder>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TicketOrder>>(Items.OrderByDescending(o => o.OrderDateUtc).ToList());

    public Task<TicketOrder?> GetByIdWithDetailsAsync(int orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(o => o.Id == orderId));

    public Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(o => o.PnrCode == pnrCode));
}
