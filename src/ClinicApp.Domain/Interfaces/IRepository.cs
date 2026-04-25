using System.Linq.Expressions;
using ClinicApp.Domain.Entities;

namespace ClinicApp.Domain.Interfaces;

/// <summary>
/// Обобщённый интерфейс репозитория. Скрывает детали EF Core от слоя бизнес-логики.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
