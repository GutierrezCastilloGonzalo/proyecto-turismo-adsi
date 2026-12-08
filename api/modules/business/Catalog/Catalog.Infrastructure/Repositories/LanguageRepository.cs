using System.Linq.Expressions;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

public sealed class LanguageRepository(DbContext context)
    : EntityRepository<Language>(context),
        ILanguageRepository
{
    protected override Expression<Func<Language, string?>>[] SearchProperties =>
        [e => e.Code, e => e.Name];

    protected override Dictionary<string, Expression<Func<Language, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = e => e.Code,
            ["name"] = e => e.Name,
            ["isDefault"] = e => e.IsDefault,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "code";
    protected override SortDirection DefaultSortDirection => SortDirection.Asc;

    public Task<Language?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = Language.NormalizeCode(code);
        return Context.Set<Language>().FirstOrDefaultAsync(x => x.Code == normalized, ct);
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = Language.NormalizeCode(code);
        return Context.Set<Language>().AnyAsync(x => x.Code == normalized, ct);
    }

    public Task<Language?> GetDefaultAsync(CancellationToken ct = default) =>
        Context.Set<Language>().FirstOrDefaultAsync(x => x.IsDefault, ct);
}
