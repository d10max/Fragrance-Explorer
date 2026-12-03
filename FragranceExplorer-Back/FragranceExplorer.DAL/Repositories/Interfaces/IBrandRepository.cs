using FragranceExplorer.DAL.Entities;

namespace FragranceExplorer.DAL.Repositories.Interfaces;

public interface IBrandRepository
{
    Task<BrandEntity?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<BrandEntity>> GetHousesAsync(
        bool onlyCurated = true,
        int? take = null,
        CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, int>> GetPerfumeCountsByBrandIdsAsync(
        IEnumerable<int> brandIds,
        CancellationToken ct = default);

    Task<BrandEntity?> GetByIdOrSlugAsync(
        string idOrSlug,
        CancellationToken ct = default);
}
 