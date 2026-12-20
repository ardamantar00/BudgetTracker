using System.Linq.Expressions;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.DataAccess.Context;
using BudgetTracker.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace BudgetTracker.DataAccess.Concrete;

/// <summary>
/// EF Core tabanlı Generic Repository uygulaması.
/// </summary>
public class EfRepository<T> : IRepository<T> where T : class
{
    protected readonly BudgetTrackerDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public EfRepository(BudgetTrackerDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public IQueryable<T> Query() => _dbSet.AsQueryable();

    public async Task<T?> GetByIdAsync(string id) => await _dbSet.FindAsync(id);

    public async Task<List<T>> GetAllAsync(Expression<Func<T, bool>>? predicate = null)
    {
        return predicate is null
            ? await _dbSet.ToListAsync()
            : await _dbSet.Where(predicate).ToListAsync();
    }

    public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        => await _dbSet.FirstOrDefaultAsync(predicate);

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate)
        => await _dbSet.AnyAsync(predicate);

    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public async Task AddRangeAsync(IEnumerable<T> entities) => await _dbSet.AddRangeAsync(entities);

    public void Update(T entity) => _dbSet.Update(entity);

    public void Remove(T entity) => _dbSet.Remove(entity);

    public void RemoveRange(IEnumerable<T> entities) => _dbSet.RemoveRange(entities);
}

/// <summary>
/// Unit of Work somut uygulaması.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly BudgetTrackerDbContext _context;

    public UnitOfWork(BudgetTrackerDbContext context)
    {
        _context = context;
        Users = new EfRepository<User>(_context);
        Transactions = new EfRepository<Transaction>(_context);
        BudgetLimits = new EfRepository<BudgetLimit>(_context);
        SavingsGoals = new EfRepository<SavingsGoal>(_context);
        Badges = new EfRepository<Badge>(_context);
    }

    public IRepository<User> Users { get; }
    public IRepository<Transaction> Transactions { get; }
    public IRepository<BudgetLimit> BudgetLimits { get; }
    public IRepository<SavingsGoal> SavingsGoals { get; }
    public IRepository<Badge> Badges { get; }

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

    public void Dispose() => _context.Dispose();
}
