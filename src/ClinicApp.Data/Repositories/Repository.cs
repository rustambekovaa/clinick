using System.Linq.Expressions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicApp.Data.Repositories;

/// <summary>
/// Обобщённая реализация репозитория поверх EF Core.
/// Сохраняет принцип DRY: CRUD-операции пишутся один раз, а не для каждой сущности.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ClinicDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(ClinicDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);

    public virtual async Task<IEnumerable<T>> GetAllAsync() => await _dbSet.AsNoTracking().ToListAsync();

    public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        await _dbSet.Where(predicate).AsNoTracking().ToListAsync();

    public virtual async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public virtual void Update(T entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbSet.Update(entity);
    }

    public virtual void Remove(T entity) => _dbSet.Remove(entity);
}
