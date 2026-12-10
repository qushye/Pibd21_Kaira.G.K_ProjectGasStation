using ProjectGasStation.Repositories;
using ProjectGasStation.Reports;

namespace ProjectGasStation.Forms
{
    public class FormExcelReport : Form
    {
        private readonly ExcelOperationsReport _report;

        private readonly ComboBox _sellersComboBox = new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 300
        };

        private readonly DateTimePicker _dateFromPicker = new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy",
            Width = 160
        };

        private readonly DateTimePicker _dateToPicker = new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy",
            Width = 160
        };

        public FormExcelReport(ExcelOperationsReport report, ISellerRepository sellerRepository)
        {
            _report = report ?? throw new ArgumentNullException(nameof(report));
            ArgumentNullException.ThrowIfNull(sellerRepository);

            Text = "Отчёт: операции в Excel";
            ClientSize = new Size(480, 430);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var sellers = sellerRepository.ReadSellers()
                .Select(seller => new SellerItem(seller.Id, $"{seller.LastName} {seller.FirstName}"))
                .ToList();

            _sellersComboBox.DataSource = sellers;
            _sellersComboBox.DisplayMember = nameof(SellerItem.Name);
            _sellersComboBox.ValueMember = nameof(SellerItem.Id);

            _dateFromPicker.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _dateToPicker.Value = DateTime.Today;

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(20),
                AutoScroll = true
            };

            panel.Controls.Add(new Label { Text = "Продавец:", AutoSize = true });
            panel.Controls.Add(_sellersComboBox);
            panel.Controls.Add(new Label { Text = "Период с:", AutoSize = true, Margin = new Padding(0, 12, 0, 0) });
            panel.Controls.Add(_dateFromPicker);
            panel.Controls.Add(new Label { Text = "по:", AutoSize = true, Margin = new Padding(0, 12, 0, 0) });
            panel.Controls.Add(_dateToPicker);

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
            if (_sellersComboBox.SelectedItem is not SellerItem seller)
            {
                MessageBox.Show("Выберите продавца", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_dateFromPicker.Value.Date > _dateToPicker.Value.Date)
            {
                MessageBox.Show("Начальная дата не может быть больше конечной", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "Документ Excel (*.xlsx)|*.xlsx",
                FileName = $"Операции_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
                InitialDirectory = GetReportsDirectory(),
                RestoreDirectory = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                _report.Build(dialog.FileName, seller.Id, _dateFromPicker.Value, _dateToPicker.Value);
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

        private sealed class SellerItem
        {
            public SellerItem(int id, string name)
            {
                Id = id;
                Name = name;
            }

            public int Id { get; }

            public string Name { get; }
        }
    }
}
