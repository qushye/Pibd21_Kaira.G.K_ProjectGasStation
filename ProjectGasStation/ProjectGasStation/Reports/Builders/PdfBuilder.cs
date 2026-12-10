using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;

namespace ProjectGasStation.Reports.Builders
{
    public class PdfBuilder : IDisposable
    {
        private readonly Document _document;

        private readonly Section _section;

        public PdfBuilder()
        {
            _document = new Document();
            _document.Styles["Normal"]!.Font.Name = "Arial";
            _document.Styles["Normal"]!.Font.Size = 11;

            _section = _document.AddSection();
            _section.PageSetup.PageFormat = PageFormat.A4;
            _section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
            _section.PageSetup.RightMargin = Unit.FromCentimeter(2);
            _section.PageSetup.TopMargin = Unit.FromCentimeter(2);
            _section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
        }

        public void AddTitle(string text)
        {
            var paragraph = _section.AddParagraph(text);
            paragraph.Format.Font.Bold = true;
            paragraph.Format.Font.Size = 16;
            paragraph.Format.SpaceAfter = Unit.FromPoint(10);
        }

        public void AddText(string text)
        {
            var paragraph = _section.AddParagraph(text);
            paragraph.Format.SpaceAfter = Unit.FromPoint(6);
        }

        public void AddPieChart(string title, IReadOnlyList<(string Label, double Value)> data)
        {
            if (data.Count == 0)
            {
                throw new ArgumentException("Нет данных для диаграммы", nameof(data));
            }

            AddText(title);

            var chart = _section.AddChart(ChartType.Pie2D);
            chart.Width = Unit.FromCentimeter(16);
            chart.Height = Unit.FromCentimeter(10);
            chart.Format.Alignment = ParagraphAlignment.Center;
            chart.PlotArea.TopPadding = Unit.FromCentimeter(1);
            chart.PlotArea.RightPadding = Unit.FromCentimeter(1);
            chart.PlotArea.BottomPadding = Unit.FromCentimeter(1);
            chart.PlotArea.LeftPadding = Unit.FromCentimeter(1);

            var series = chart.SeriesCollection.AddSeries();
            series.HasDataLabel = true;
            series.DataLabel.Position = DataLabelPosition.Center;
            series.DataLabel.Font.Size = Unit.FromPoint(9);
            series.DataLabel.Font.Bold = true;

            foreach (var item in data)
            {
                series.Add(item.Value);
            }

            var xSeries = chart.XValues.AddXSeries();
            xSeries.Add(data.Select(item => item.Label).ToArray());

            var legend = chart.RightArea.AddLegend();
            legend.LineFormat.Color = Colors.DarkGray;
            legend.LineFormat.Width = Unit.FromPoint(1);
        }

        public void Save(string filePath)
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

            var renderer = new PdfDocumentRenderer { Document = _document };
            renderer.RenderDocument();
            renderer.PdfDocument.Save(filePath);
        }

        public void Dispose()
        {
        }
    }
}
