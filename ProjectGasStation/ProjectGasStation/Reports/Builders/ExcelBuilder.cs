using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using SpreadsheetColor = DocumentFormat.OpenXml.Spreadsheet.Color;
using SpreadsheetFont = DocumentFormat.OpenXml.Spreadsheet.Font;

namespace ProjectGasStation.Reports.Builders
{
    public class ExcelBuilder : IDisposable
    {
        private const uint TitleStyle = 1;

        private const uint HeaderStyle = 2;

        private const uint TextStyle = 3;

        private const uint TotalStyle = 4;

        private const uint NumberStyle = 5;

        private const uint TotalNumberStyle = 6;

        private readonly SpreadsheetDocument _document;

        private readonly WorkbookPart _workbookPart;

        private readonly WorksheetPart _worksheetPart;

        private readonly SheetData _sheetData;

        private uint _rowIndex = 1;

        private bool _columnsAdded;

        private bool _disposed;

        public ExcelBuilder(string filePath, string sheetName = "РћС‚С‡С‘С‚")
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("РќРµ СѓРєР°Р·Р°РЅ РїСѓС‚СЊ Рє С„Р°Р№Р»Сѓ", nameof(filePath));
            }

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            _document = SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook);
            _workbookPart = _document.AddWorkbookPart();
            _workbookPart.Workbook = new Workbook();

            _worksheetPart = _workbookPart.AddNewPart<WorksheetPart>();
            _sheetData = new SheetData();
            _worksheetPart.Worksheet = new Worksheet(_sheetData);

            var sheets = _workbookPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet
            {
                Id = _workbookPart.GetIdOfPart(_worksheetPart),
                SheetId = 1U,
                Name = sheetName
            });

            var stylesPart = _workbookPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = CreateStylesheet();
        }

        public void AddTitle(string text)
        {
            AppendRow(new[] { CreateCell(text, TitleStyle, false) });
        }

        public void AddText(string text)
        {
            AppendRow(new[] { CreateCell(text, TextStyle, false) });
        }

        public void AddTable(IReadOnlyList<string> headers, IReadOnlyList<string[]> rows, IReadOnlyList<double> columnWidths)
        {
            if (headers.Count == 0)
            {
                throw new ArgumentException("Р—Р°РіРѕР»РѕРІРєРё С‚Р°Р±Р»РёС†С‹ РЅРµ Р·Р°РґР°РЅС‹", nameof(headers));
            }

            if (columnWidths.Count != headers.Count)
            {
                throw new ArgumentException("РљРѕР»РёС‡РµСЃС‚РІРѕ С€РёСЂРёРЅ РЅРµ СЃРѕРІРїР°РґР°РµС‚ СЃ РєРѕР»РёС‡РµСЃС‚РІРѕРј РєРѕР»РѕРЅРѕРє", nameof(columnWidths));
            }

            var firstHeader = headers.First();
            if (string.IsNullOrWhiteSpace(firstHeader))
            {
                throw new ArgumentException("РџРµСЂРІС‹Р№ Р·Р°РіРѕР»РѕРІРѕРє РїСѓСЃС‚РѕР№", nameof(headers));
            }

            var firstRow = rows.FirstOrDefault();
            if (firstRow != null && firstRow.Length != headers.Count)
            {
                throw new ArgumentException("РљРѕР»РёС‡РµСЃС‚РІРѕ Р·РЅР°С‡РµРЅРёР№ РІ СЃС‚СЂРѕРєРµ РЅРµ СЃРѕРІРїР°РґР°РµС‚ СЃ РєРѕР»РёС‡РµСЃС‚РІРѕРј РєРѕР»РѕРЅРѕРє", nameof(rows));
            }

            if (rows.Any(row => row.Length != headers.Count))
            {
                throw new ArgumentException("Р’ РѕРґРЅРѕР№ РёР· СЃС‚СЂРѕРє РЅРµРІРµСЂРЅРѕРµ РєРѕР»РёС‡РµСЃС‚РІРѕ РєРѕР»РѕРЅРѕРє", nameof(rows));
            }

            AddColumns(columnWidths);
            AppendRow(headers.Select(header => CreateCell(header, HeaderStyle, false)).ToArray());

            if (firstRow == null)
            {
                AppendRow(Enumerable.Repeat(string.Empty, headers.Count)
                    .Select(value => CreateCell(value, TextStyle, false))
                    .ToArray());
                return;
            }

            AppendRow(firstRow.Select(value => CreateCell(value, TextStyle, true)).ToArray());
            foreach (var row in rows.Skip(1))
            {
                AppendRow(row.Select(value => CreateCell(value, TextStyle, true)).ToArray());
            }
        }

        public void AddTotalRow(IReadOnlyList<string> values)
        {
            AppendRow(values.Select(value => CreateCell(value, TotalStyle, true)).ToArray());
        }

        public void Save()
        {
            _worksheetPart.Worksheet.Save();
            _workbookPart.Workbook.Save();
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

        private void AddColumns(IReadOnlyList<double> columnWidths)
        {
            if (_columnsAdded)
            {
                return;
            }

            _columnsAdded = true;
            var columns = new Columns();
            for (var index = 0; index < columnWidths.Count; index++)
            {
                columns.Append(new Column
                {
                    Min = (uint)(index + 1),
                    Max = (uint)(index + 1),
                    Width = columnWidths[index],
                    CustomWidth = true
                });
            }

            _worksheetPart.Worksheet.InsertBefore(columns, _sheetData);
        }

        private void AppendRow(IReadOnlyList<Cell> cells)
        {
            var row = new Row { RowIndex = _rowIndex };
            for (var index = 0; index < cells.Count; index++)
            {
                var cell = cells[index];
                cell.CellReference = $"{GetColumnName(index)}{_rowIndex}";
                row.Append(cell);
            }

            _sheetData.Append(row);
            _rowIndex++;
        }

        private static Cell CreateCell(string value, uint styleIndex, bool detectNumber)
        {
            var text = value ?? string.Empty;
            var cell = new Cell { StyleIndex = styleIndex };

            if (detectNumber && double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
            {
                cell.DataType = CellValues.Number;
                cell.CellValue = new CellValue(number.ToString(CultureInfo.InvariantCulture));
                cell.StyleIndex = styleIndex == TotalStyle ? TotalNumberStyle : NumberStyle;
            }
            else
            {
                cell.DataType = CellValues.InlineString;
                cell.InlineString = new InlineString(new Text(text));
            }

            return cell;
        }

        private static string GetColumnName(int index)
        {
            var dividend = index + 1;
            var name = string.Empty;
            while (dividend > 0)
            {
                var modulo = (dividend - 1) % 26;
                name = Convert.ToChar('A' + modulo) + name;
                dividend = (dividend - modulo) / 26;
            }

            return name;
        }

        private static Stylesheet CreateStylesheet()
        {
            var fonts = new Fonts(
                new SpreadsheetFont(new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),
                new SpreadsheetFont(new Bold(), new FontSize { Val = 14 }, new FontName { Val = "Calibri" }),
                new SpreadsheetFont(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),
                new SpreadsheetFont(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" }))
            {
                Count = 4U
            };

            var fills = new Fills(
                new Fill(new PatternFill { PatternType = PatternValues.None }),
                new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
                new Fill(new PatternFill
                {
                    PatternType = PatternValues.Solid,
                    ForegroundColor = new ForegroundColor { Rgb = "FFD9E2F3" },
                    BackgroundColor = new BackgroundColor { Indexed = 64U }
                }))
            {
                Count = 3U
            };

            var borders = new Borders(
                new Border(),
                new Border(
                    new LeftBorder { Style = BorderStyleValues.Thin, Color = new SpreadsheetColor { Rgb = "FF000000" } },
                    new RightBorder { Style = BorderStyleValues.Thin, Color = new SpreadsheetColor { Rgb = "FF000000" } },
                    new TopBorder { Style = BorderStyleValues.Thin, Color = new SpreadsheetColor { Rgb = "FF000000" } },
                    new BottomBorder { Style = BorderStyleValues.Thin, Color = new SpreadsheetColor { Rgb = "FF000000" } }))
            {
                Count = 2U
            };

            var cellStyleFormats = new CellStyleFormats(new CellFormat())
            {
                Count = 1U
            };

            var cellFormats = new CellFormats(
                new CellFormat
                {
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 0U,
                    ApplyFont = true
                },
                new CellFormat
                {
                    FontId = 1U,
                    FillId = 0U,
                    BorderId = 0U,
                    ApplyFont = true,
                    Alignment = new Alignment { Vertical = VerticalAlignmentValues.Center }
                },
                new CellFormat
                {
                    FontId = 2U,
                    FillId = 2U,
                    BorderId = 1U,
                    ApplyFont = true,
                    ApplyFill = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment
                    {
                        Horizontal = HorizontalAlignmentValues.Center,
                        Vertical = VerticalAlignmentValues.Center,
                        WrapText = true
                    }
                },
                new CellFormat
                {
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 1U,
                    ApplyFont = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment
                    {
                        Vertical = VerticalAlignmentValues.Center,
                        WrapText = true
                    }
                },
                new CellFormat
                {
                    FontId = 3U,
                    FillId = 0U,
                    BorderId = 1U,
                    ApplyFont = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment
                    {
                        Horizontal = HorizontalAlignmentValues.Right,
                        Vertical = VerticalAlignmentValues.Center
                    }
                },
                new CellFormat
                {
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 1U,
                    ApplyFont = true,
                    ApplyBorder = true,
                    ApplyNumberFormat = true,
                    NumberFormatId = 2U,
                    ApplyAlignment = true,
                    Alignment = new Alignment
                    {
                        Horizontal = HorizontalAlignmentValues.Right,
                        Vertical = VerticalAlignmentValues.Center
                    }
                },
                new CellFormat
                {
                    FontId = 3U,
                    FillId = 0U,
                    BorderId = 1U,
                    ApplyFont = true,
                    ApplyBorder = true,
                    ApplyNumberFormat = true,
                    NumberFormatId = 2U,
                    ApplyAlignment = true,
                    Alignment = new Alignment
                    {
                        Horizontal = HorizontalAlignmentValues.Right,
                        Vertical = VerticalAlignmentValues.Center
                    }
                })
            {
                Count = 7U
            };

            var cellStyles = new CellStyles(new CellStyle
            {
                Name = "Normal",
                FormatId = 0U,
                BuiltinId = 0U
            })
            {
                Count = 1U
            };

            return new Stylesheet(fonts, fills, borders, cellStyleFormats, cellFormats, cellStyles);
        }
    }
}

