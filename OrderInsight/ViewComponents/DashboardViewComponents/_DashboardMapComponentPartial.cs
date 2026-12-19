using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInsight.Context;
using OrderInsight.Models;

namespace OrderInsight.ViewComponents.DashboardViewComponents
{
    public class _DashboardMapComponentPartial : ViewComponent
    {
        private readonly OrderInsightContext _context;

        public _DashboardMapComponentPartial(OrderInsightContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Not: Sorgu 2023 ve 2024 yıllarını karşılaştırıyordu ve tarihler SQL'in içine sabit yazılmıştı.
            // "Son 12 ay" ile "ondan önceki 12 ay"ı karşılaştıracak şekilde değiştirdim, tarihleri de parametre olarak gönderiyorum.
            var periodEnd = DateTime.Today.AddDays(1);
            var currentStart = periodEnd.AddYears(-1);
            var previousStart = currentStart.AddYears(-1);

            var result = new List<CountryReportDto>();

            // Not: Bu kısım EF yerine ADO.NET ile (ham SQL + DataReader) yazılmış bir örnek.
            // Bağlantıyı EF'in kullandığı bağlantıdan alıyoruz, o yüzden ayrı connection string gerekmiyor.
            using (var command = _context.Database.GetDbConnection().CreateCommand())
            {
                // NULLIF: önceki dönemde hiç siparişi olmayan ülkede sıfıra bölme hatası olmasın diye.
                // DECIMAL(9,2): eskiden (5,2) idi, %1000'i geçen bir artışta taşma hatası veriyordu.
                command.CommandText = @"SELECT 
                        t1.CustomerCountry AS Country,
                        t1.TotalPrevious,
                        t2.TotalCurrent,
                        CAST(((t2.TotalCurrent - t1.TotalPrevious) * 100.0 / NULLIF(t1.TotalPrevious, 0)) AS DECIMAL(9,2)) AS ChangeRate
                    FROM
                    (
                        SELECT 
                            c.CustomerCountry, 
                            COUNT(*) AS TotalPrevious
                        FROM Orders o
                        INNER JOIN Customers c ON o.CustomerId = c.CustomerId
                        WHERE o.OrderDate >= @previousStart AND o.OrderDate < @currentStart
                        GROUP BY c.CustomerCountry
                    ) AS t1
                    INNER JOIN
                    (
                        SELECT 
                            c.CustomerCountry, 
                            COUNT(*) AS TotalCurrent
                        FROM Orders o
                        INNER JOIN Customers c ON o.CustomerId = c.CustomerId
                        WHERE o.OrderDate >= @currentStart AND o.OrderDate < @periodEnd
                        GROUP BY c.CustomerCountry
                    ) AS t2
                    ON t1.CustomerCountry = t2.CustomerCountry
                    ORDER BY t2.TotalCurrent DESC;";

                AddParameter(command, "@previousStart", previousStart);
                AddParameter(command, "@currentStart", currentStart);
                AddParameter(command, "@periodEnd", periodEnd);

                _context.Database.OpenConnection();

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var countryName = reader.GetString(0);

                        result.Add(new CountryReportDto
                        {
                            Country = countryName,
                            TotalPrevious = Convert.ToInt32(reader.GetValue(1)),
                            TotalCurrent = Convert.ToInt32(reader.GetValue(2)),
                            ChangeRate = reader.IsDBNull(3) ? 0 : Math.Round(Convert.ToDecimal(reader.GetValue(3)), 2),
                            Latitude = CountryCoordinates.GetLat(countryName),
                            Longitude = CountryCoordinates.GetLon(countryName)
                        });
                    }
                }
            }

            ViewBag.PreviousLabel = $"{previousStart:dd.MM.yyyy} - {currentStart.AddDays(-1):dd.MM.yyyy}";
            ViewBag.CurrentLabel = $"{currentStart:dd.MM.yyyy} - {periodEnd.AddDays(-1):dd.MM.yyyy}";

            return View(result);
        }

        private static void AddParameter(System.Data.Common.DbCommand command, string name, DateTime value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
    }
}
