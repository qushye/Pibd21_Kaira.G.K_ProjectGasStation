using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ProjectGasStation.Reports.Builders
{
    public class WordBuilder : IDisposable
    {
        private const string FontName = "Times New Roman";

        private readonly WordprocessingDocument _document;

        private readonly MainDocumentPart _mainPart;

        private readonly Body _body;

        private bool _disposed;

        public WordBuilder(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("Не указан путь к файлу", nameof(filePath));
            }

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            _document = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
            _mainPart = _document.AddMainDocumentPart();
            _mainPart.Document = new Document();
            _body = _mainPart.Document.AppendChild(new Body());
        }

        public void AddTitle(string text)
        {
            var paragraph = new Paragraph(CreateParagraphProperties(true, 200));
            paragraph.Append(CreateRun(text, 32, true));
            _body.Append(paragraph);
        }

        public void AddText(string text)
        {
            var paragraph = new Paragraph(CreateParagraphProperties(false, 120));
            paragraph.Append(CreateRun(text, 24, false));
            _body.Append(paragraph);
        }

        public void AddTable(IReadOnlyList<string> headers, IReadOnlyList<string[]> rows, IReadOnlyList<int> columnWidths)
        {
            if (headers.Count == 0)
            {
                throw new ArgumentException("Заголовки таблицы не заданы", nameof(headers));
            }

            if (columnWidths.Count != headers.Count)
            {
                throw new ArgumentException("Количество ширин не совпадает с количеством колонок", nameof(columnWidths));
            }

            var firstHeader = headers.First();
            if (string.IsNullOrWhiteSpace(firstHeader))
            {
                throw new ArgumentException("Первый заголовок пустой", nameof(headers));
            }

            var firstRow = rows.FirstOrDefault();
            if (firstRow != null && firstRow.Length != headers.Count)
            {
                throw new ArgumentException("Количество значений в строке не совпадает с количеством колонок", nameof(rows));
            }

            if (rows.Any(row => row.Length != headers.Count))
            {
                throw new ArgumentException("В одной из строк неверное количество колонок", nameof(rows));
            }

            var table = new Table();
            var tableWidth = columnWidths.Sum();

            table.Append(new TableProperties(
                new TableWidth { Width = tableWidth.ToString(), Type = TableWidthUnitValues.Dxa },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4U, Color = "000000" },
                    new LeftBorder { Val = BorderValues.Single, Size = 4U, Color = "000000" },
                    new BottomBorder { Val = BorderValues.Single, Size = 4U, Color = "000000" },
                    new RightBorder { Val = BorderValues.Single, Size = 4U, Color = "000000" },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4U, Color = "000000" },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4U, Color = "000000" }),
                new TableLayout { Type = TableLayoutValues.Fixed }));

            var grid = new TableGrid();
            foreach (var gridColumn in columnWidths.Select(width => new GridColumn { Width = width.ToString() }))
            {
                grid.Append(gridColumn);
            }

            table.Append(grid);

            var headerRow = new TableRow(new TableRowProperties(new TableHeader()));
            foreach (var cell in headers.Select((header, index) => CreateCell(header, true, columnWidths[index])))
            {
                headerRow.Append(cell);
            }

            table.Append(headerRow);

            if (firstRow == null)
            {
                table.Append(CreateEmptyRow(headers.Count, columnWidths));
            }
            else
            {
                table.Append(CreateRow(firstRow, columnWidths));
                foreach (var row in rows.Skip(1))
                {
                    table.Append(CreateRow(row, columnWidths));
                }
            }

            _body.Append(table);
            _body.Append(new Paragraph());
        }

        public void Save()
        {
            _mainPart.Document.Save();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _document.Dispose();
        }

        private static ParagraphProperties CreateParagraphProperties(bool center, int spacingAfter)
        {
            var properties = new ParagraphProperties();
            properties.Append(new SpacingBetweenLines { After = spacingAfter.ToString() });
            if (center)
            {
                properties.Append(new Justification { Val = JustificationValues.Center });
            }

            return properties;
        }

        private static Run CreateRun(string text, int fontSize, bool bold)
        {
            var runProperties = new RunProperties();
            runProperties.Append(new RunFonts
            {
                Ascii = FontName,
                HighAnsi = FontName,
                ComplexScript = FontName
            });

            if (bold)
            {
                runProperties.Append(new Bold());
            }

            runProperties.Append(new FontSize { Val = fontSize.ToString() });
            runProperties.Append(new FontSizeComplexScript { Val = fontSize.ToString() });

            var run = new Run(runProperties, new Text(text ?? string.Empty)
            {
                Space = SpaceProcessingModeValues.Preserve
            });

            return run;
        }

        private static TableRow CreateRow(IReadOnlyList<string> values, IReadOnlyList<int> columnWidths)
        {
            var row = new TableRow();
            for (var index = 0; index < values.Count; index++)
            {
                row.Append(CreateCell(values[index], false, columnWidths[index]));
            }

            return row;
        }

        private static TableRow CreateEmptyRow(int columnCount, IReadOnlyList<int> columnWidths)
        {
            var row = new TableRow();
            for (var index = 0; index < columnCount; index++)
            {
                row.Append(CreateCell("Нет данных", false, columnWidths[index]));
            }

            return row;
        }

        private static TableCell CreateCell(string text, bool header, int width)
        {
            var cellProperties = new TableCellProperties(
                new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = width.ToString() },
                new Shading { Val = ShadingPatternValues.Clear, Fill = header ? "D9E2F3" : "FFFFFF" });

            var paragraph = new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "0" }));
            paragraph.Append(CreateRun(text, 22, header));

            return new TableCell(cellProperties, paragraph);
        }
    }
}
