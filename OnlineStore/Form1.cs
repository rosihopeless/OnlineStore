using OnlineStore.Data;
using OnlineStore.Models;

namespace OnlineStore;

public partial class Form1 : Form
{
	private readonly User currentUser;
    private readonly DataGridView productsGrid = new();
    private readonly Label statusLabel = new();
    private readonly TextBox searchTextBox = new();
    private readonly ComboBox categoryComboBox = new();
    private readonly ComboBox sortComboBox = new();

    private List<Product> allProducts = new();

    public Form1(User user)
{
    	currentUser = user;
        InitializeComponent();
		
        Text = "OnlineStore — интернет-магазин";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(850, 450);
        Size = new Size(1050, 600);

        BuildInterface();

        try
        {
            Database.Initialize();

            categoryComboBox.Items.Add("Все категории");

            foreach (string category in Database.GetCategories())
                categoryComboBox.Items.Add(category);

            categoryComboBox.SelectedIndex = 0;

            sortComboBox.Items.AddRange(new object[]
            {
                "По умолчанию",
                "По названию: А–Я",
                "По названию: Я–А",
                "Сначала дешевле",
                "Сначала дороже"
            });

            sortComboBox.SelectedIndex = 0;

            LoadProducts();
            statusLabel.Text = "База данных подключена.";
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Не удалось загрузить данные.";

            MessageBox.Show(
                $"Ошибка при работе с базой данных:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BuildInterface()
    {
        var titleLabel = new Label
        {
            Text = "Каталог товаров",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 15)
        };

        searchTextBox.Location = new Point(20, 60);
        searchTextBox.Size = new Size(220, 30);
        searchTextBox.PlaceholderText = "Поиск по названию...";
        searchTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left |
                               AnchorStyles.Right;
        searchTextBox.TextChanged += (_, _) => ApplyFilters();

        categoryComboBox.Location = new Point(250, 60);
        categoryComboBox.Size = new Size(180, 30);
        categoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        categoryComboBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        categoryComboBox.SelectedIndexChanged += (_, _) => ApplyFilters();

        sortComboBox.Location = new Point(440, 60);
        sortComboBox.Size = new Size(190, 30);
        sortComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        sortComboBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        sortComboBox.SelectedIndexChanged += (_, _) => ApplyFilters();

        var refreshButton = new Button
        {
            Text = "Обновить",
            Size = new Size(110, 30),
            Location = new Point(640, 59),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        refreshButton.Click += (_, _) => LoadProducts();

        productsGrid.Location = new Point(20, 105);
        productsGrid.Size = new Size(990, 390);
        productsGrid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                              AnchorStyles.Left | AnchorStyles.Right;

        productsGrid.ReadOnly = true;
        productsGrid.AllowUserToAddRows = false;
        productsGrid.AllowUserToDeleteRows = false;
        productsGrid.AutoGenerateColumns = false;
        productsGrid.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;
        productsGrid.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;
        productsGrid.MultiSelect = false;
        productsGrid.RowHeadersVisible = false;

        productsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.ProductId),
            HeaderText = "ID",
            FillWeight = 35
        });

        productsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.Name),
            HeaderText = "Название",
            FillWeight = 120
        });

        productsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.Description),
            HeaderText = "Описание",
            FillWeight = 160
        });

        productsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.Price),
            HeaderText = "Цена, руб.",
            FillWeight = 65,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "N2"
            }
        });

        productsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.StockQuantity),
            HeaderText = "Остаток",
            FillWeight = 55
        });

        productsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(Product.Category),
            HeaderText = "Категория",
            FillWeight = 80
        });

        statusLabel.Location = new Point(20, 510);
        statusLabel.AutoSize = true;
        statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        statusLabel.Text = "Подготовка приложения...";

        Controls.Add(titleLabel);
        Controls.Add(searchTextBox);
        Controls.Add(categoryComboBox);
        Controls.Add(sortComboBox);
        Controls.Add(refreshButton);
        Controls.Add(productsGrid);
        Controls.Add(statusLabel);
    }

    private void LoadProducts()
    {
        try
        {
            allProducts = Database.GetProducts();
            ApplyFilters();
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Ошибка загрузки каталога.";

            MessageBox.Show(
                $"Не удалось загрузить каталог:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ApplyFilters()
    {
        IEnumerable<Product> result = allProducts;

        string search = searchTextBox.Text.Trim();

        if (search.Length > 0)
        {
            result = result.Where(product =>
                product.Name.Contains(
                    search,
                    StringComparison.CurrentCultureIgnoreCase));
        }

        if (categoryComboBox.SelectedIndex > 0)
        {
            string category = categoryComboBox.SelectedItem!.ToString()!;

            result = result.Where(product =>
                product.Category == category);
        }

        switch (sortComboBox.SelectedIndex)
        {
            case 1:
                result = result.OrderBy(product => product.Name);
                break;

            case 2:
                result = result.OrderByDescending(product => product.Name);
                break;

            case 3:
                result = result.OrderBy(product => product.Price);
                break;

            case 4:
                result = result.OrderByDescending(product => product.Price);
                break;

            default:
                result = result.OrderBy(product => product.ProductId);
                break;
        }

        List<Product> filteredProducts = result.ToList();

        productsGrid.DataSource = null;
        productsGrid.DataSource = filteredProducts;

        statusLabel.Text =
            $"Найдено товаров: {filteredProducts.Count} из {allProducts.Count}";
    }
}
