using FragranceExplorer.DAL.Entities;
using FragranceExplorer.DAL.Entities.MathDataEntities;
using FragranceExplorer.DAL.Models;

namespace FragranceExplorer.DAL.Repositories.Interfaces;

public interface IPerfumeRepository
{
    Task<PerfumeEntity?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IEnumerable<PerfumeEntity>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default);

    Task<IEnumerable<PerfumeFormulaData>> GetAllFormulasAsync(CancellationToken ct = default);

    Task<IEnumerable<PerfumeSearchData>> GetAllForSearchAsync(CancellationToken ct = default);

    Task<PerfumeEntity?> GetByIdOrSlugAsync
    (string idOrSlug, CancellationToken ct = default);

    Task<PagedResult<PerfumeEntity>> GetCatalogPageAsync
    (PerfumeCatalogFilter filter, CancellationToken ct = default);

    Task<IReadOnlyDictionary<string, int>> GetFamilyCountsAsync
    (int? brandId = null, CancellationToken ct = default);

    Task<IReadOnlyList<PerfumeEntity>> GetFallbackSimilarPerfumesAsync
    (int excludePerfumeId, IEnumerable<int> excludeIds, string? family,
    int brandId, int count, CancellationToken ct = default);
}
