
using OnlineStore.Data;

namespace OnlineStore;

public class AddProductForm : Form
{
    private readonly TextBox nameBox = new();
    private readonly TextBox descriptionBox = new();
    private readonly NumericUpDown priceBox = new();
    private readonly NumericUpDown stockBox = new();
    private readonly ComboBox categoryBox = new();

    public AddProductForm()
    {
        Text = "Добавление товара";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(420, 365);
        MaximizeBox = false;
        MinimizeBox = false;

        AddLabel("Название товара", 20, 20);
        ConfigureTextBox(nameBox, 20, 43, 380);

        AddLabel("Описание", 20, 78);
        ConfigureTextBox(descriptionBox, 20, 101, 380);
        descriptionBox.Multiline = true;
        descriptionBox.Height = 55;

        AddLabel("Цена, руб.", 20, 165);
        priceBox.Location = new Point(20, 188);
        priceBox.Width = 180;
        priceBox.DecimalPlaces = 2;
        priceBox.Maximum = 10000000;
        priceBox.Minimum = 0;
        priceBox.ThousandsSeparator = true;

        AddLabel("Количество на складе", 220, 165);
        stockBox.Location = new Point(220, 188);
        stockBox.Width = 180;
        stockBox.Maximum = 1000000;

        AddLabel("Категория", 20, 225);
        categoryBox.Location = new Point(20, 248);
        categoryBox.Width = 380;
        categoryBox.DropDownStyle = ComboBoxStyle.DropDownList;

        foreach (string category in Database.GetCategories())
            categoryBox.Items.Add(category);

        if (categoryBox.Items.Count > 0)
            categoryBox.SelectedIndex = 0;

        var saveButton = new Button
        {
            Text = "Сохранить товар",
            Location = new Point(20, 300),
            Size = new Size(180, 38)
        };

        var cancelButton = new Button
        {
            Text = "Отмена",
            Location = new Point(220, 300),
            Size = new Size(180, 38),
            DialogResult = DialogResult.Cancel
        };

        saveButton.Click += SaveButton_Click;

        Controls.AddRange(
        [
            priceBox,
            stockBox,
            categoryBox,
            saveButton,
            cancelButton
        ]);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private void AddLabel(string text, int x, int y)
    {
        Controls.Add(new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true
        });
    }

    private void ConfigureTextBox(
        TextBox textBox,
        int x,
        int y,
        int width)
    {
        textBox.Location = new Point(x, y);
        textBox.Width = width;
        Controls.Add(textBox);
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(nameBox.Text))
        {
            MessageBox.Show("Введите название товара.");
            return;
        }

        if (categoryBox.SelectedItem is null)
        {
            MessageBox.Show("Выберите категорию.");
            return;
        }

        try
        {
            Database.AddProduct(
                nameBox.Text,
                descriptionBox.Text,
                priceBox.Value,
                (int)stockBox.Value,
                categoryBox.SelectedItem.ToString()!);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось добавить товар:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
