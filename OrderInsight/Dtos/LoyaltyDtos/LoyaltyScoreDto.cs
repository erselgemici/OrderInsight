namespace OrderInsight.Dtos.LoyaltyDtos
{
    public class LoyaltyScoreDto
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string City { get; set; }
        public int TotalOrders { get; set; }
        public double TotalSpent { get; set; }
        public DateTime? LastOrderDate { get; set; }
        public double LoyaltyScore { get; set; }
    }
}
