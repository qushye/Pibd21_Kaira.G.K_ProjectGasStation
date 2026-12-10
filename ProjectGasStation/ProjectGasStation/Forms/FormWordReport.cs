using ProjectGasStation.Reports;

namespace ProjectGasStation.Forms
{
    public class FormWordReport : Form
    {
        private readonly WordReferenceReport _report;

        private readonly CheckBox _fuelsCheckBox = new()
        {
            Text = "ГСМ",
            Checked = true,
            AutoSize = true
        };

        private readonly CheckBox _sellersCheckBox = new()
        {
            Text = "Продавцы",
            Checked = true,
            AutoSize = true
        };

        private readonly CheckBox _suppliersCheckBox = new()
        {
            Text = "Поставщики",
            Checked = true,
            AutoSize = true
        };

        public FormWordReport(WordReferenceReport report)
        {
            _report = report ?? throw new ArgumentNullException(nameof(report));

            Text = "Отчёт: справочники в Word";
            ClientSize = new Size(380, 280);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(20),
                AutoScroll = true
            };

            panel.Controls.Add(new Label
            {
                Text = "Выберите справочники для выгрузки:",
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 10)
            });
            panel.Controls.Add(_fuelsCheckBox);
            panel.Controls.Add(_sellersCheckBox);
            panel.Controls.Add(_suppliersCheckBox);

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
            if (!_fuelsCheckBox.Checked && !_sellersCheckBox.Checked && !_suppliersCheckBox.Checked)
            {
                MessageBox.Show("Выберите хотя бы один справочник", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "Документ Word (*.docx)|*.docx",
                FileName = $"Справочники_{DateTime.Now:yyyyMMdd_HHmm}.docx",
                InitialDirectory = GetReportsDirectory(),
                RestoreDirectory = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                _report.Build(dialog.FileName, _fuelsCheckBox.Checked, _sellersCheckBox.Checked, _suppliersCheckBox.Checked);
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
