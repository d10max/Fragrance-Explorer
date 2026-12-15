using FragranceExplorer.DAL.Context;
using FragranceExplorer.DAL.Entities;
using FragranceExplorer.DAL.Entities.MathDataEntities;
using FragranceExplorer.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using FragranceExplorer.DAL.Models;

namespace FragranceExplorer.DAL.Repositories.Realizations;

public class PerfumeRepository : IPerfumeRepository
{
    private readonly FragranceDbContext _context;

    public PerfumeRepository(FragranceDbContext context)
    {
        _context = context;
    }

    public async Task<PerfumeEntity?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await BuildFullQuery()
        .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IEnumerable<PerfumeEntity>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return [];
        }

        return await BuildFullQuery()
        .Where(p => idList.Contains(p.Id))
        .ToListAsync(ct);
    }

    public async Task<IEnumerable<PerfumeFormulaData>> GetAllFormulasAsync(CancellationToken ct = default)
    {
        return await _context.Perfumes
            .AsNoTracking()
            .AsSplitQuery()
            .Select(p => new PerfumeFormulaData(
                p.Id,
                p.People,
                p.Rating,
                p.PerfumeNotes
                    .Select(pn => new NoteWeightData(pn.NoteId, pn.Weight, pn.Layer))
                    .ToList(),
                p.PerfumeAccords
                    .Select(pa => new AccordWeightData(pa.AccordId, pa.Weight))
                    .ToList()
            ))
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<PerfumeSearchData>> GetAllForSearchAsync(CancellationToken ct = default)
    {
        return await _context.Perfumes
            .AsNoTracking()
            .Select(p => new PerfumeSearchData(
                p.Id,
                p.Name,
                p.Brand.Name,
                p.People,
                p.Rating))
            .ToListAsync(ct);
    }

    private IQueryable<PerfumeEntity> BuildFullQuery() =>
    _context.Perfumes
        .AsNoTracking()
        .AsSplitQuery()
        .Include(p => p.Brand)
        .Include(p => p.PerfumeNotes)
        .ThenInclude(pn => pn.Note)
        .Include(p => p.PerfumeAccords)
        .ThenInclude(pa => pa.Accord);


    public async Task<PerfumeEntity?> GetByIdOrSlugAsync(string idOrSlug, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idOrSlug))
        {
            return null;
        }

        var trimmed = idOrSlug.Trim();
        if (int.TryParse(trimmed, out var id) && id > 0)
        {
            return await BuildFullQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        }

        var normalizedSlug = trimmed.ToLowerInvariant();
        var dashIndex = normalizedSlug.IndexOf('-');
        if (dashIndex > 0 &&
            int.TryParse(normalizedSlug[..dashIndex], out var compositeId) &&
            compositeId > 0)
        {
            var slugPart = normalizedSlug[(dashIndex + 1)..];
            var compositeMatch = await BuildFullQuery()
            .FirstOrDefaultAsync(p => p.Id == compositeId && p.Slug == slugPart, ct);

            if (compositeMatch is not null)
            {
                return compositeMatch;
            }
        }

        return await BuildFullQuery()
        .Where(p => p.Slug == normalizedSlug)
        .OrderByDescending(p => p.People)
        .ThenByDescending(p => p.Rating)
        .ThenBy(p => p.Id)
        .FirstOrDefaultAsync(ct);
    }


    public async Task<PagedResult<PerfumeEntity>> GetCatalogPageAsync
    (PerfumeCatalogFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Max(1, filter.PageSize);

        IQueryable<PerfumeEntity> query = _context.Perfumes.AsNoTracking();

        if (filter.BrandId.HasValue)
        {
            var brandId = filter.BrandId.Value;
            query = query.Where(p => p.BrandId == brandId);
        }
        else if (!string.IsNullOrWhiteSpace(filter.House))
        {
            var house = filter.House.Trim();
            var houseSlug = house.ToLowerInvariant();
            query = query.Where(p =>
            p.Brand.Slug == houseSlug ||
            EF.Functions.ILike(p.Brand.Name, house));
        }

        if (!string.IsNullOrWhiteSpace(filter.Family) &&
        !filter.Family.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var family = filter.Family.Trim();
            query = query.Where(p => p.Family == family);
        }

        if (!string.IsNullOrWhiteSpace(filter.Concentration) &&
        !filter.Concentration.Equals("All Concentrations", StringComparison.OrdinalIgnoreCase))
        {
            var pattern = $"%{filter.Concentration.Trim()}%";
            query = query.Where(p =>
            p.Concentration != null &&
            EF.Functions.ILike(p.Concentration, pattern));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
        var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(p =>
            EF.Functions.ILike(p.Name, pattern) ||
            EF.Functions.ILike(p.Brand.Name, pattern) ||
            p.PerfumeNotes.Any(pn => EF.Functions.ILike(pn.Note.Name, pattern)));
        }

        var totalCount = await query.CountAsync(ct);
        
        if (totalCount == 0)
        {
            return new PagedResult<PerfumeEntity>([], 0, page, pageSize);
        }

        var orderedQuery = filter.SortAscending
        ? query
            .OrderBy(p => p.Rating <= 0)
            .ThenBy(p => p.Rating)
            .ThenByDescending(p => p.People)
            .ThenBy(p => p.Id)
        : query
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.People)
            .ThenBy(p => p.Id);

        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Brand)
            .Include(p => p.PerfumeNotes)
            .ThenInclude(pn => pn.Note)
            .AsSplitQuery()
            .ToListAsync(ct);

        return new PagedResult<PerfumeEntity>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyDictionary<string, int>> GetFamilyCountsAsync
    (int? brandId = null, CancellationToken ct = default)
    {
        IQueryable<PerfumeEntity> query = _context.Perfumes.AsNoTracking();

        if (brandId.HasValue)
        {
            var id = brandId.Value;
            query = query.Where(p => p.BrandId == id);
        }

        var groups = await query
        .GroupBy(p => p.Family)
        .Select(g => new { Family = g.Key, Count = g.Count() })
        .ToListAsync(ct);

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["All"] = groups.Sum(g => g.Count),
            ["Woody"] = 0,
            ["Citrus"] = 0,
            ["Fresh"] = 0,
            ["Spicy"] = 0
        };

        foreach (var group in groups)
        {
            if (string.IsNullOrWhiteSpace(group.Family))
            {
                continue;
            }

            counts[group.Family] = counts.GetValueOrDefault(group.Family) + group.Count;
        }

        return counts;
    }

    public async Task<IReadOnlyList<PerfumeEntity>> GetFallbackSimilarPerfumesAsync
    (int excludePerfumeId, IEnumerable<int> excludeIds, string? family, int brandId,
    int count, CancellationToken ct = default)
    {
        if (count <= 0)
        {
            return [];
        }

        var excluded = excludeIds
        .Append(excludePerfumeId)
        .Distinct()
        .ToList();

        IQueryable<PerfumeEntity> query = _context.Perfumes.AsNoTracking()
        .Where(p => !excluded.Contains(p.Id));

        if (!string.IsNullOrWhiteSpace(family))
        {
            var targetFamily = family.Trim();
            query = query
            .Where(p => p.BrandId == brandId || p.Family == targetFamily)
            .OrderByDescending(p => p.Family == targetFamily)
            .ThenByDescending(p => p.BrandId == brandId)
            .ThenByDescending(p => p.Rating)
            .ThenByDescending(p => p.People)
            .ThenBy(p => p.Id);
        }
        else
        {
            query = query
            .Where(p => p.BrandId == brandId)
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.People)
            .ThenBy(p => p.Id);
        }

        return await query.Take(count).Include(p => p.Brand).Include(p => p.PerfumeNotes)
        .ThenInclude(pn => pn.Note).AsSplitQuery().ToListAsync(ct);
    }
}

