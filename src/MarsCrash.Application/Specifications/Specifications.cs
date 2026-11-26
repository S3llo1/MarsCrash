using System.Linq.Expressions;
using MarsCrash.Application.Abstractions;

namespace MarsCrash.Application.Specifications;

public abstract class BaseSpecification<TEntity> : ISpecification<TEntity> where TEntity : class
{
    public Expression<Func<TEntity, bool>>? Criteria { get; private set; }
    public List<Expression<Func<TEntity, object>>> Includes { get; } = [];
    public Expression<Func<TEntity, object>>? OrderBy { get; private set; }
    public Expression<Func<TEntity, object>>? OrderByDescending { get; private set; }
    public bool AsNoTracking { get; private set; } = true;

    protected void Where(Expression<Func<TEntity, bool>> criteria) => Criteria = criteria;
    protected void AddInclude(Expression<Func<TEntity, object>> include) => Includes.Add(include);
    public List<string> IncludeStrings { get; } = [];
    protected void AddInclude(string includeString) => IncludeStrings.Add(includeString);
    protected void ApplyOrderBy(Expression<Func<TEntity, object>> orderBy) => OrderBy = orderBy;
    protected void ApplyOrderByDescending(Expression<Func<TEntity, object>> orderByDesc) => OrderByDescending = orderByDesc;
    protected void EnableTracking() => AsNoTracking = false;

    public int? Skip { get; private set; }
    public int? Take { get; private set; }

    /// <summary>Database paging: page is 1-based.</summary>
    protected void ApplyPaging(int page, int pageSize)
    {
        Skip = (Math.Max(1, page) - 1) * pageSize;
        Take = pageSize;
    }
}