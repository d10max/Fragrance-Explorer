using FragranceExplorer.DAL.Context;
using FragranceExplorer.DAL.Entities;
using FragranceExplorer.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FragranceExplorer.DAL.Repositories.Realizations;

public class BrandRepository : IBrandRepository
{
    private readonly FragranceDbContext _context;

    public BrandRepository(FragranceDbContext context)
    {
        _context = context;
    }

    public async Task<BrandEntity?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Brands
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<IReadOnlyList<BrandEntity>> GetHousesAsync(
        bool onlyCurated = true,
        int? take = null,
        CancellationToken ct = default)
    {
        IQueryable<BrandEntity> query = _context.Brands.AsNoTracking();

        if (onlyCurated)
        {
            query = query.Where(b => b.ArchiveCount > 0 || b.Location != null);
        }

        query = query
            .OrderByDescending(b => b.Rating)
            .ThenByDescending(b => b.ArchiveCount)
            .ThenBy(b => b.Name);

        if (take.HasValue && take.Value > 0)
        {
            query = query.Take(take.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetPerfumeCountsByBrandIdsAsync(
        IEnumerable<int> brandIds,
        CancellationToken ct = default)
    {
        var ids = brandIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, int>();
        }

        return await _context.Perfumes
            .AsNoTracking()
            .Where(p => ids.Contains(p.BrandId))
            .GroupBy(p => p.BrandId)
            .Select(g => new { BrandId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BrandId, x => x.Count, ct);
    }

    public async Task<BrandEntity?> GetByIdOrSlugAsync(string idOrSlug, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idOrSlug))
        {
            return null;
        }

        var trimmed = idOrSlug.Trim();
        if (int.TryParse(trimmed, out var id))
        {
            return await _context.Brands
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id, ct);
        }

        var normalizedSlug = trimmed.ToLowerInvariant();
        return await _context.Brands
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Slug == normalizedSlug
                    || EF.Functions.ILike(b.Name, trimmed)
                    || (b.DisplayName != null && EF.Functions.ILike(b.DisplayName, trimmed)),
                ct);
    }
}
