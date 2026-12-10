using System.Globalization;
using Microsoft.Extensions.Logging;
using ProjectGasStation.Entities;
using ProjectGasStation.Repositories;
using ProjectGasStation.Reports.Builders;

namespace ProjectGasStation.Reports
{
    public class WordReferenceReport
    {
        private readonly IFuelRepository _fuelRepository;

        private readonly ISellerRepository _sellerRepository;

        private readonly ISupplierRepository _supplierRepository;

        private readonly ILogger<WordReferenceReport> _logger;

        public WordReferenceReport(
            IFuelRepository fuelRepository,
            ISellerRepository sellerRepository,
            ISupplierRepository supplierRepository,
            ILogger<WordReferenceReport> logger)
        {
            _fuelRepository = fuelRepository ?? throw new ArgumentNullException(nameof(fuelRepository));
            _sellerRepository = sellerRepository ?? throw new ArgumentNullException(nameof(sellerRepository));
            _supplierRepository = supplierRepository ?? throw new ArgumentNullException(nameof(supplierRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Build(string filePath, bool includeFuels, bool includeSellers, bool includeSuppliers)
        {
            if (!includeFuels && !includeSellers && !includeSuppliers)
            {
                throw new InvalidOperationException("Выберите хотя бы один справочник");
            }

            _logger.LogInformation(
                "Формирование Word-отчёта: filePath={FilePath}, fuels={IncludeFuels}, sellers={IncludeSellers}, suppliers={IncludeSuppliers}",
                filePath,
                includeFuels,
                includeSellers,
                includeSuppliers);

            try
            {
                using var builder = new WordBuilder(filePath);
                builder.AddTitle("Отчёт по справочникам");
                builder.AddText($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");

                if (includeFuels)
                {
                    var fuels = _fuelRepository.ReadFuels().ToList();
                    var rows = fuels.Select(fuel => new[]
                    {
                        fuel.Id.ToString(CultureInfo.InvariantCulture),
                        fuel.Name,
                        fuel.FuelType.ToString(),
                        fuel.Price.ToString("F2", CultureInfo.InvariantCulture)
                    }).ToList();

                    builder.AddTitle("Справочник «ГСМ»");
                    builder.AddTable(
                        new[] { "Id", "Название", "Тип", "Цена" },
                        rows,
                        new[] { 900, 4000, 2200, 1900 });
                }

                if (includeSellers)
                {
                    var sellers = _sellerRepository.ReadSellers().ToList();
                    var rows = sellers.Select(seller => new[]
                    {
                        seller.Id.ToString(CultureInfo.InvariantCulture),
                        seller.LastName,
                        seller.FirstName,
                        seller.WorkShift.ToString(),
                        seller.AllowedFuelTypes.ToString()
                    }).ToList();

                    builder.AddTitle("Справочник «Продавцы»");
                    builder.AddTable(
                        new[] { "Id", "Фамилия", "Имя", "Смена", "Допустимые ГСМ" },
                        rows,
                        new[] { 900, 2400, 2200, 1700, 1800 });
                }

                if (includeSuppliers)
                {
                    var suppliers = _supplierRepository.ReadSuppliers().ToList();
                    var rows = suppliers.Select(supplier => new[]
                    {
                        supplier.Id.ToString(CultureInfo.InvariantCulture),
                        supplier.CompanyName,
                        supplier.ContactPhone
                    }).ToList();

                    builder.AddTitle("Справочник «Поставщики»");
                    builder.AddTable(
                        new[] { "Id", "Компания", "Телефон" },
                        rows,
                        new[] { 900, 5000, 3100 });
                }

                builder.Save();
                _logger.LogInformation("Word-отчёт сохранён: {FilePath}", filePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при формировании Word-отчёта: {FilePath}", filePath);
                throw;
            }
        }
    }
}
