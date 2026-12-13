using System.Globalization;
using Microsoft.Extensions.Logging;
using ProjectGasStation.Repositories;
using ProjectGasStation.Reports.Builders;

namespace ProjectGasStation.Reports
{
    public class ExcelOperationsReport
    {
        private readonly ISellerRepository _sellerRepository;

        private readonly IFuelSaleRepository _fuelSaleRepository;

        private readonly IFuelSupplyRepository _fuelSupplyRepository;

        private readonly ILogger<ExcelOperationsReport> _logger;

        public ExcelOperationsReport(
            ISellerRepository sellerRepository,
            IFuelSaleRepository fuelSaleRepository,
            IFuelSupplyRepository fuelSupplyRepository,
            ILogger<ExcelOperationsReport> logger)
        {
            _sellerRepository = sellerRepository ?? throw new ArgumentNullException(nameof(sellerRepository));
            _fuelSaleRepository = fuelSaleRepository ?? throw new ArgumentNullException(nameof(fuelSaleRepository));
            _fuelSupplyRepository = fuelSupplyRepository ?? throw new ArgumentNullException(nameof(fuelSupplyRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Build(string filePath, int sellerId, DateTime dateFrom, DateTime dateTo)
        {
            if (dateFrom.Date > dateTo.Date)
            {
                throw new InvalidOperationException("Начальная дата не может быть больше конечной");
            }

            _logger.LogInformation(
                "Формирование Excel-отчёта: filePath={FilePath}, sellerId={SellerId}, dateFrom={DateFrom}, dateTo={DateTo}",
                filePath,
                sellerId,
                dateFrom,
                dateTo);

            try
            {
                var seller = _sellerRepository.ReadSellerById(sellerId);
                if (seller == null)
                {
                    throw new InvalidOperationException($"Продавец с идентификатором {sellerId} не найден");
                }

                var sales = _fuelSaleRepository
                    .ReadFuelSales(dateFrom.Date, dateTo.Date.AddDays(1).AddTicks(-1), sellerId: sellerId)
                    .Where(sale => sale.Quantity > 0)
                    .ToList();

                var supplies = _fuelSupplyRepository
                    .ReadFuelSupplies(dateFrom.Date, dateTo.Date.AddDays(1).AddTicks(-1), sellerId: sellerId)
                    .ToList();

                var lines = new List<(DateTime Date, string[] Values)>();

                foreach (var sale in sales)
                {
                    lines.Add((sale.SaleDate, new[]
                    {
                        sale.SaleDate.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                        sale.Fuel?.Name ?? "—",
                        sale.Quantity.ToString(CultureInfo.InvariantCulture),
                        sale.TotalSum.ToString("F2", CultureInfo.InvariantCulture),
                        string.Empty,
                        string.Empty
                    }));
                }

                foreach (var supply in supplies)
                {
                    var count = supply.FuelSupplyFuels.Sum(item => item.Count);
                    lines.Add((supply.SupplyDate, new[]
                    {
                        supply.SupplyDate.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        supply.Supplier?.CompanyName ?? "—",
                        count.ToString(CultureInfo.InvariantCulture)
                    }));
                }

                var rows = lines
                    .OrderBy(line => line.Date)
                    .Select(line => line.Values)
                    .ToList();

                var totalSaleQuantity = sales.Sum(sale => sale.Quantity);
                var totalSaleSum = sales.Sum(sale => sale.TotalSum);
                var totalSupplyQuantity = supplies.Sum(supply => supply.FuelSupplyFuels.Sum(item => item.Count));

                using var builder = new ExcelBuilder(filePath, "Операции");
                builder.AddTitle("Отчёт по операциям продавца");
                builder.AddText($"Продавец: {seller.LastName} {seller.FirstName}");
                builder.AddText($"Период: {dateFrom:dd.MM.yyyy} — {dateTo:dd.MM.yyyy}");
                builder.AddTable(
                    new[]
                    {
                        "Дата",
                        "ГСМ (продажа)",
                        "Кол-во (продажа)",
                        "Сумма (продажа)",
                        "Поставщик (поставка)",
                        "Кол-во (поставка)"
                    },
                    rows,
                    new[] { 20.0, 22.0, 16.0, 16.0, 28.0, 18.0 });

                builder.AddTotalRow(new[]
                {
                    "Итого",
                    string.Empty,
                    totalSaleQuantity.ToString(CultureInfo.InvariantCulture),
                    totalSaleSum.ToString("F2", CultureInfo.InvariantCulture),
                    string.Empty,
                    totalSupplyQuantity.ToString(CultureInfo.InvariantCulture)
                });

                builder.Save();

                _logger.LogInformation(
                    "Excel-отчёт сохранён: {FilePath}, продаж={SaleCount}, поставок={SupplyCount}, итоговая сумма={TotalSum}",
                    filePath,
                    sales.Count,
                    supplies.Count,
                    totalSaleSum);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при формировании Excel-отчёта: {FilePath}", filePath);
                throw;
            }
        }
    }
}
