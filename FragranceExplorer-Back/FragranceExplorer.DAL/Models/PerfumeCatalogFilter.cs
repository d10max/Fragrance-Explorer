namespace FragranceExplorer.DAL.Models;

public record PerfumeCatalogFilter(
    string? Search = null,
    string? Family = null,
    string? Concentration = null,
    string? House = null,
    bool SortAscending = false, 
    int Page = 1,
    int PageSize = 12,
    int? BrandId = null
);