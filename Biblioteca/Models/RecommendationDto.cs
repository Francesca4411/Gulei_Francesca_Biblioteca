namespace Biblioteca.Models
{
    public record RecommendationDto(
        int BookId,
        string Title,
        float Score,
        bool Fallback
    )
    {
        public string Method => Fallback
            ? "R1 - Popularitate"
            : "MatrixFactorization";
    }
}