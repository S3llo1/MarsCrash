using System.Linq.Expressions;
using MarsCrash.Domain.Common;

namespace MarsCrash.Application.Abstractions;

public interface ISpecification<TEntity> where TEntity : class
{
    Expression<Func<TEntity, bool>>? Criteria { get; }
    List<Expression<Func<TEntity, object>>> Includes { get; }
    List<string> IncludeStrings { get; }
    Expression<Func<TEntity, object>>? OrderBy { get; }
    Expression<Func<TEntity, object>>? OrderByDescending { get; }
    bool AsNoTracking { get; }

    /// <summary>Rows to skip / take after ordering (database paging); null = all.</summary>
    int? Skip { get; }
    int? Take { get; }
}

public interface IReadRepository<TEntity, in TKey>
    where TEntity : EntityBase<TKey>
    where TKey : notnull
{
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default);
    Task<TEntity?> FirstOrDefaultAsync(ISpecification<TEntity> spec, CancellationToken ct = default);
    Task<IReadOnlyList<TEntity>> ListAsync(ISpecification<TEntity> spec, CancellationToken ct = default);

    /// <summary>Rows matching the specification criteria (paging and includes ignored).</summary>
    Task<int> CountAsync(ISpecification<TEntity> spec, CancellationToken ct = default);
}

public interface IRepository<TEntity, in TKey> : IReadRepository<TEntity, TKey>
    where TEntity : EntityBase<TKey>
    where TKey : notnull
{
    Task AddAsync(TEntity entity, CancellationToken ct = default);
    void Update(TEntity entity);
    void Remove(TEntity entity);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}