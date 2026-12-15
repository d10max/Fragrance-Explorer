using FragranceExplorer.DAL.Context;
using FragranceExplorer.DAL.Entities;
using FragranceExplorer.DAL.Models;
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
            query = query.Where(b => (b.ArchiveCount > 0 || b.Location != null) && b.Perfumes.Any());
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
        if (int.TryParse(trimmed, out var id) && id > 0)
        {
            return await _context.Brands
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id, ct);
        }

        var normalizedSlug = trimmed.ToLowerInvariant();
        var dashIndex = normalizedSlug.IndexOf('-');

        if (dashIndex > 0 &&
            int.TryParse(normalizedSlug[..dashIndex], out var compositeId) &&
            compositeId > 0)
        {
            var slugPart = normalizedSlug[(dashIndex + 1)..];
            var compositeMatch = await _context.Brands
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == compositeId && b.Slug == slugPart, ct);

            if (compositeMatch is not null)
            {
                return compositeMatch;
            }
        }

        return await _context.Brands
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Slug == normalizedSlug
                    || EF.Functions.ILike(b.Name, trimmed)
                    || (b.DisplayName != null && EF.Functions.ILike(
                        b.DisplayName, trimmed)),
                ct);
    }

    public async Task<IReadOnlyList<BrandEntity>> GetBySlugsAsync(
        IEnumerable<string> slugs,
        CancellationToken ct = default)
    {
        var normalizedSlugs = slugs
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (normalizedSlugs.Count == 0)
        {
            return [];
        }

        var brands = await _context.Brands
            .AsNoTracking()
            .Where(b => normalizedSlugs.Contains(b.Slug))
            .ToListAsync(ct);

        var brandsBySlug = brands.ToDictionary(b => b.Slug, StringComparer.OrdinalIgnoreCase);

        return normalizedSlugs
            .Where(brandsBySlug.ContainsKey)
            .Select(slug => brandsBySlug[slug])
            .ToList();
    }

    public async Task<BrandPerfumeStats> GetBrandStatsAsync(
        int brandId,
        CancellationToken ct = default)
    {
        var groups = await _context.Perfumes
            .AsNoTracking()
            .Where(p => p.BrandId == brandId)
            .GroupBy(p => p.Family)
            .Select(g => new
            {
                Family = g.Key,
                Count = g.Count(),
                RatedCount = g.Count(p => p.Rating > 0),
                RatingSum = g.Where(p => p.Rating > 0).Sum(p => p.Rating)
            })
            .ToListAsync(ct);

        var totalCount = groups.Sum(g => g.Count);
        if (totalCount == 0)
        {
            return new BrandPerfumeStats(
                0,
                0.0,
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["All"] = 0 });
        }

        var ratedCount = groups.Sum(g => g.RatedCount);
        var averageRating = ratedCount > 0
            ? Math.Round(groups.Sum(g => g.RatingSum) / ratedCount, 2)
            : 0.0;
        var familyCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["All"] = totalCount
        };

        foreach (var group in groups)
        {
            if (string.IsNullOrWhiteSpace(group.Family))
            {
                continue;
            }

            familyCounts[group.Family] = familyCounts.GetValueOrDefault(group.Family) + group.Count;
        }

        return new BrandPerfumeStats(totalCount, averageRating, familyCounts);
    }
}
