using OnlineStore.Data;
using OnlineStore.Models;

namespace OnlineStore;

public class ProductEditForm : Form
{
    private readonly Product product;

    private readonly TextBox nameTextBox = new();
    private readonly TextBox descriptionTextBox = new();
    private readonly NumericUpDown priceNumeric = new();
    private readonly NumericUpDown stockNumeric = new();
    private readonly ComboBox categoryComboBox = new();

    public ProductEditForm(Product product)
    {
        this.product = product;

        Text = "Редактирование товара";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 430);
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(245, 246, 248);

        BuildInterface();
        LoadProductData();
    }

    private void BuildInterface()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 7,
            AutoSize = false
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < 6; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        nameTextBox.Dock = DockStyle.Fill;

        descriptionTextBox.Dock = DockStyle.Fill;
        descriptionTextBox.Multiline = true;
        descriptionTextBox.ScrollBars = ScrollBars.Vertical;

        priceNumeric.Dock = DockStyle.Fill;
        priceNumeric.DecimalPlaces = 2;
        priceNumeric.Minimum = 0.01m;
        priceNumeric.Maximum = 100000000;
        priceNumeric.ThousandsSeparator = true;

        stockNumeric.Dock = DockStyle.Fill;
        stockNumeric.Minimum = 0;
        stockNumeric.Maximum = 1000000;
        stockNumeric.ThousandsSeparator = true;

        categoryComboBox.Dock = DockStyle.Fill;
        categoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;

        AddRow(layout, "Название:", nameTextBox, 0);
        AddRow(layout, "Описание:", descriptionTextBox, 1);
        AddRow(layout, "Цена:", priceNumeric, 2);
        AddRow(layout, "Остаток:", stockNumeric, 3);
        AddRow(layout, "Категория:", categoryComboBox, 4);

        var buttonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0)
        };

        var saveButton = new Button
        {
            Text = "Сохранить",
            Width = 115,
            Height = 36,
            BackColor = Color.FromArgb(40, 85, 140),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };

        saveButton.FlatAppearance.BorderSize = 0;

        var cancelButton = new Button
        {
            Text = "Отмена",
            Width = 100,
            Height = 36,
            DialogResult = DialogResult.Cancel
        };

        saveButton.Click += SaveButton_Click;

        buttonsPanel.Controls.Add(saveButton);
        buttonsPanel.Controls.Add(cancelButton);

        layout.Controls.Add(buttonsPanel, 0, 5);
        layout.SetColumnSpan(buttonsPanel, 2);

        Controls.Add(layout);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private static void AddRow(
        TableLayoutPanel layout,
        string labelText,
        Control input,
        int row)
    {
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        input.Margin = new Padding(3, 7, 3, 7);

        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(input, 1, row);
    }

    private void LoadProductData()
    {
        nameTextBox.Text = product.Name;
        descriptionTextBox.Text = product.Description;

        priceNumeric.Value = Math.Clamp(
            product.Price, priceNumeric.Minimum, priceNumeric.Maximum);

        stockNumeric.Value = Math.Clamp(
            product.StockQuantity, stockNumeric.Minimum, stockNumeric.Maximum);

        foreach (string category in Database.GetCategories())
            categoryComboBox.Items.Add(category);

        categoryComboBox.SelectedItem = product.Category;

        if (categoryComboBox.SelectedIndex < 0 &&
            categoryComboBox.Items.Count > 0)
        {
            categoryComboBox.SelectedIndex = 0;
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(nameTextBox.Text))
        {
            MessageBox.Show(
                "Введите название товара.",
                "Проверка данных",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            nameTextBox.Focus();
            return;
        }

        if (categoryComboBox.SelectedItem is not string category)
        {
            MessageBox.Show(
                "Выберите категорию товара.",
                "Проверка данных",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        try
        {
            Database.UpdateProduct(
                product.ProductId,
                nameTextBox.Text,
                descriptionTextBox.Text,
                priceNumeric.Value,
                (int)stockNumeric.Value,
                category);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось сохранить изменения:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
