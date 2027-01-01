using System.Linq.Expressions;
using SahneBilet.Domain.Common;

namespace SahneBilet.Application.Interfaces.Repositories;

/// <summary>
/// Tüm varlıklar için temel veri erişim sözleşmesi.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
}
