using System.Linq.Expressions;
using BudgetTracker.Entities.Concrete;

namespace BudgetTracker.DataAccess.Abstract;

/// <summary>
/// Generic Repository sözleşmesi.
/// </summary>
public interface IRepository<T> where T : class
{
    IQueryable<T> Query();
    Task<T?> GetByIdAsync(string id);
    Task<List<T>> GetAllAsync(Expression<Func<T, bool>>? predicate = null);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    Task AddRangeAsync(IEnumerable<T> entities);
    void Update(T entity);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}

/// <summary>
/// Tüm veri erişim işlemlerini tek işlem (transaction) bütünlüğünde yöneten Unit of Work.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Transaction> Transactions { get; }
    IRepository<BudgetLimit> BudgetLimits { get; }
    IRepository<SavingsGoal> SavingsGoals { get; }
    IRepository<Badge> Badges { get; }
    Task<int> SaveChangesAsync();
}
