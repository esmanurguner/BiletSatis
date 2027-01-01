namespace SahneBilet.Application.Interfaces.Repositories;

/// <summary>
/// Çoklu tablo işlemlerini tek bir atomik transaction sınırında yönetir.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
