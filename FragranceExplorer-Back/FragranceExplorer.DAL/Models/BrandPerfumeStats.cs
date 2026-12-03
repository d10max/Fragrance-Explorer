namespace FragranceExplorer.DAL.Models;

public record BrandPerfumeStats(
    int TotalCount,
    double AverageRating,
    IReadOnlyDictionary<string, int> FamilyCounts
);