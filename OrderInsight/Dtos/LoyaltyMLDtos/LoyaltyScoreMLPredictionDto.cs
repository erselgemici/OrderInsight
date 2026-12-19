using Microsoft.ML.Data;

namespace OrderInsight.Dtos.LoyaltyMLDtos
{
    public class LoyaltyScoreMLPredictionDto
    {
        [ColumnName("Score")]
        public float LoyaltyScore { get; set; }
    }
}
