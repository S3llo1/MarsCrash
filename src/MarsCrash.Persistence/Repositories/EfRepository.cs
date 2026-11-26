using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Persistence.Repositories;

public static class SpecificationEvaluator<TEntity> where TEntity : class
{
    public static IQueryable<TEntity> GetQuery(IQueryable<TEntity> input, ISpecification<TEntity> spec)
    {
        var query = spec.AsNoTracking ? input.AsNoTracking() : input;
        if (spec.Criteria is not null) query = query.Where(spec.Criteria);
        query = spec.Includes.Aggregate(query, (current, inc) => current.Include(inc));
        query = spec.IncludeStrings.Aggregate(query, (current, inc) => current.Include(inc));
        if (spec.OrderBy is not null) query = query.OrderBy(spec.OrderBy);
        else if (spec.OrderByDescending is not null) query = query.OrderByDescending(spec.OrderByDescending);
        if (spec.Skip is int skip) query = query.Skip(skip);
        if (spec.Take is int take) query = query.Take(take);
        return query;
    }
}

public sealed class EfRepository<TEntity, TKey>(MarsCrashDbContext db) : IRepository<TEntity, TKey>
    where TEntity : EntityBase<TKey>
    where TKey : notnull
{
    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default)
        => await db.Set<TEntity>().FirstOrDefaultAsync(e => e.Id.Equals(id), ct);

    public async Task<TEntity?> FirstOrDefaultAsync(ISpecification<TEntity> spec, CancellationToken ct = default)
        => await SpecificationEvaluator<TEntity>.GetQuery(db.Set<TEntity>(), spec).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<TEntity>> ListAsync(ISpecification<TEntity> spec, CancellationToken ct = default)
        => await SpecificationEvaluator<TEntity>.GetQuery(db.Set<TEntity>(), spec).ToListAsync(ct);

    public async Task<int> CountAsync(ISpecification<TEntity> spec, CancellationToken ct = default)
    {
        IQueryable<TEntity> query = db.Set<TEntity>().AsNoTracking();
        if (spec.Criteria is not null) query = query.Where(spec.Criteria);
        return await query.CountAsync(ct);
    }

    public async Task AddAsync(TEntity entity, CancellationToken ct = default)
        => await db.Set<TEntity>().AddAsync(entity, ct);

    public void Update(TEntity entity) => db.Set<TEntity>().Update(entity);
    public void Remove(TEntity entity) => db.Set<TEntity>().Remove(entity);
}

public sealed class SqlMarsIdGenerator(MarsCrashDbContext db) : IMarsIdGenerator
{
    public async Task<string> NextMarsIdAsync(string provinceCode, CancellationToken ct = default)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT NEXT VALUE FOR dbo.MarsReportSeq;";
        var seq = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));

        return $"{provinceCode.ToUpperInvariant()}-{DateTime.UtcNow:yyyy}-{seq:D6}";
    }
}