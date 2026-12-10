using Microsoft.Extensions.Logging;
using ProjectGasStation.Repositories;
using ProjectGasStation.Reports.Builders;

namespace ProjectGasStation.Reports
{
    public class PdfSalesChartReport
    {
        private readonly IFuelSaleRepository _fuelSaleRepository;

        private readonly ILogger<PdfSalesChartReport> _logger;

        public PdfSalesChartReport(IFuelSaleRepository fuelSaleRepository, ILogger<PdfSalesChartReport> logger)
        {
            _fuelSaleRepository = fuelSaleRepository ?? throw new ArgumentNullException(nameof(fuelSaleRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Build(string filePath, DateTime date)
        {
            _logger.LogInformation("Формирование PDF-отчёта: filePath={FilePath}, date={Date}", filePath, date);

            try
            {
                var sales = _fuelSaleRepository
                    .ReadFuelSales(date.Date, date.Date.AddDays(1).AddTicks(-1))
                    .ToList();

                var points = sales
                    .GroupBy(sale => sale.Fuel?.Name ?? "Без названия")
                    .Select(group => (Label: group.Key, Value: (double)group.Sum(sale => sale.Quantity)))
                    .Where(point => point.Value > 0)
                    .OrderByDescending(point => point.Value)
                    .ToList();

                if (points.Count == 0)
                {
                    throw new InvalidOperationException($"За {date:dd.MM.yyyy} нет данных о продажах");
                }

                using var builder = new PdfBuilder();
                builder.AddTitle("Отчёт по продажам ГСМ");
                builder.AddText($"Дата: {date:dd.MM.yyyy}");
                builder.AddText($"Всего продаж: {sales.Sum(sale => sale.Quantity)}");
                builder.AddPieChart("Распределение количества продаж по видам топлива", points);
                builder.Save(filePath);

                _logger.LogInformation(
                    "PDF-отчёт сохранён: {FilePath}, категорий={CategoryCount}, всего={TotalQuantity}",
                    filePath,
                    points.Count,
                    sales.Sum(sale => sale.Quantity));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при формировании PDF-отчёта: {FilePath}", filePath);
                throw;
            }
        }
    }
}
