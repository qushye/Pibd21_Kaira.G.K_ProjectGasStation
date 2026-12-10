using ProjectGasStation.Reports;

namespace ProjectGasStation.Forms
{
    public class FormPdfReport : Form
    {
        private readonly PdfSalesChartReport _report;

        private readonly DateTimePicker _datePicker = new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy",
            Width = 160
        };

        public FormPdfReport(PdfSalesChartReport report)
        {
            _report = report ?? throw new ArgumentNullException(nameof(report));

            Text = "Отчёт: диаграмма в PDF";
            ClientSize = new Size(420, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            _datePicker.Value = DateTime.Today;

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(20),
                AutoScroll = true
            };

            panel.Controls.Add(new Label { Text = "Дата продаж:", AutoSize = true });
            panel.Controls.Add(_datePicker);

            var saveButton = new Button
            {
                Text = "Сформировать",
                Width = 150,
                Height = 34,
                Margin = new Padding(0, 20, 0, 0)
            };
            saveButton.Click += SaveButton_Click;
            panel.Controls.Add(saveButton);

            Controls.Add(panel);
        }

        private void SaveButton_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Документ PDF (*.pdf)|*.pdf",
                FileName = $"Диаграмма_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
                InitialDirectory = GetReportsDirectory(),
                RestoreDirectory = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                _report.Build(dialog.FileName, _datePicker.Value);
                MessageBox.Show($"Отчёт сохранён:\n{dialog.FileName}", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка при формировании отчёта", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string GetReportsDirectory()
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "Reports");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
