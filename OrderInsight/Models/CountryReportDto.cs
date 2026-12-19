namespace OrderInsight.Models
{
    public class CountryReportDto
    {
        public string Country { get; set; }
        public int TotalPrevious { get; set; }   // Önceki 12 aydaki sipariş sayısı
        public int TotalCurrent { get; set; }    // Son 12 aydaki sipariş sayısı
        public decimal ChangeRate { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }
}
