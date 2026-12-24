using System.Drawing;
using System.Windows.Forms;
using OnlineStore.Data;
using OnlineStore.Models;

namespace OnlineStore;

public partial class Form1 : Form
{
    private readonly User currentUser;

    private readonly TextBox searchTextBox = new();
    private readonly ComboBox categoryComboBox = new();
    private readonly ComboBox sortComboBox = new();
    private readonly FlowLayoutPanel productsPanel = new();
    private readonly Label statusLabel = new();
    private readonly Label userLabel = new();

    private List<Product> allProducts = new();

    private readonly Color backgroundColor = Color.FromArgb(245, 246, 248);
    private readonly Color accentColor = Color.FromArgb(40, 85, 140);
    private readonly Color textColor = Color.FromArgb(35, 40, 48);

    public Form1(User user)
    {
        currentUser = user;

        InitializeComponent();

        Text = "OnlineStore — магазин обуви";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 550);
        Size = new Size(1100, 720);
        BackColor = backgroundColor;
        Font = new Font("Segoe UI", 10);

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
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Не удалось загрузить каталог.";

            MessageBox.Show(
                $"Ошибка при загрузке каталога:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BuildInterface()
    {
        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 100,
            BackColor = Color.White,
            Padding = new Padding(22, 12, 22, 8)
        };

        var titleLabel = new Label
        {
            Text = "OnlineStore",
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = accentColor,
            AutoSize = true,
            Location = new Point(20, 12)
        };

        userLabel.Text =
            $"{currentUser.FullName} · {GetRoleName(currentUser.Role)}";
        userLabel.AutoSize = true;
        userLabel.ForeColor = Color.FromArgb(90, 95, 105);
        userLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        userLabel.Location = new Point(650, 25);

        headerPanel.Controls.Add(titleLabel);
        headerPanel.Controls.Add(userLabel);

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 145,
            Padding = new Padding(20, 12, 20, 8),
            BackColor = backgroundColor,
            WrapContents = true,
            AutoScroll = true
        };

        searchTextBox.Width = 250;
        searchTextBox.Height = 32;
        searchTextBox.Margin = new Padding(0, 5, 10, 5);
        searchTextBox.PlaceholderText = "Поиск обуви...";
        searchTextBox.TextChanged += (_, _) => ApplyFilters();

        categoryComboBox.Width = 180;
        categoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        categoryComboBox.Margin = new Padding(0, 5, 10, 5);
        categoryComboBox.SelectedIndexChanged += (_, _) => ApplyFilters();

        sortComboBox.Width = 190;
        sortComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        sortComboBox.Margin = new Padding(0, 5, 10, 5);
        sortComboBox.SelectedIndexChanged += (_, _) => ApplyFilters();

        var refreshButton = CreateButton(
            "Обновить", 105, accentColor);
        refreshButton.Click += (_, _) => RefreshCatalog();

        var categoriesButton = CreateButton(
            "Категории", 105, Color.FromArgb(90, 100, 115));
        categoriesButton.Visible = currentUser.Role == "admin";
        categoriesButton.Click += (_, _) => OpenCategories();

        var usersButton = CreateButton(
            "Пользователи", 125, Color.FromArgb(105, 75, 145));
        usersButton.Visible = currentUser.Role == "admin";
        usersButton.Click += (_, _) => OpenUsers();

        var addProductButton = CreateButton(
            "Добавить товар", 135, Color.FromArgb(50, 125, 75));
        addProductButton.Visible =
            currentUser.Role is "admin" or "manager";
        addProductButton.Click += (_, _) => OpenAddProduct();

        var cartButton = CreateButton(
            "Корзина", 100, Color.FromArgb(205, 125, 35));
        cartButton.Visible = currentUser.Role == "customer";
        cartButton.Click += (_, _) => OpenCart();

        var ordersButton = CreateButton(
            "Заказы", 100, Color.FromArgb(65, 105, 145));
        ordersButton.Visible =
            currentUser.Role is "admin" or "manager";
        ordersButton.Click += (_, _) => OpenOrders();

        var logoutButton = CreateButton(
            "Выйти", 90, Color.FromArgb(175, 55, 55));
        logoutButton.Click += (_, _) => Logout();

        filterPanel.Controls.Add(searchTextBox);
        filterPanel.Controls.Add(categoryComboBox);
        filterPanel.Controls.Add(sortComboBox);
        filterPanel.Controls.Add(refreshButton);
        filterPanel.Controls.Add(categoriesButton);
        filterPanel.Controls.Add(usersButton);
        filterPanel.Controls.Add(addProductButton);
        filterPanel.Controls.Add(cartButton);
        filterPanel.Controls.Add(ordersButton);
        filterPanel.Controls.Add(logoutButton);

        var catalogTitle = new Label
        {
            Text = "Каталог обуви",
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(22, 8, 0, 0),
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            ForeColor = textColor,
            BackColor = backgroundColor
        };

        productsPanel.Dock = DockStyle.Fill;
        productsPanel.AutoScroll = true;
        productsPanel.WrapContents = true;
        productsPanel.FlowDirection = FlowDirection.LeftToRight;
        productsPanel.Padding = new Padding(18, 8, 8, 12);
        productsPanel.BackColor = backgroundColor;
        productsPanel.Resize += (_, _) => ApplyFilters();

        statusLabel.Dock = DockStyle.Bottom;
        statusLabel.Height = 30;
        statusLabel.Padding = new Padding(20, 5, 0, 0);
        statusLabel.BackColor = Color.White;
        statusLabel.ForeColor = Color.FromArgb(90, 95, 105);
        statusLabel.Text = "Подготовка каталога...";

        Controls.Add(productsPanel);
        Controls.Add(statusLabel);
        Controls.Add(catalogTitle);
        Controls.Add(filterPanel);
        Controls.Add(headerPanel);
    }

    private Button CreateButton(string text, int width, Color color)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = 32,
            Margin = new Padding(0, 4, 10, 5),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };

        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private string GetRoleName(string role)
    {
        return role switch
        {
            "customer" => "Покупатель",
            "manager" => "Менеджер",
            "admin" => "Администратор",
            _ => role
        };
    }

    private void Logout()
    {
        DialogResult answer = MessageBox.Show(
            "Вы действительно хотите выйти из аккаунта?",
            "Выход",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        // Program.cs должен открывать Form1 через ShowDialog
        // и повторно показывать окно входа при DialogResult.Retry.
        DialogResult = DialogResult.Retry;
        Close();
    }

    private void OpenCart()
    {
        if (currentUser.Role != "customer")
            return;

        try
        {
            using var form = new CartForm(currentUser.UserId);
            form.ShowDialog(this);
            RefreshCatalog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть корзину:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void RefreshCatalog()
    {
        bool categoryUpdateStarted = false;

        try
        {
            string? selectedCategory =
                categoryComboBox.SelectedItem?.ToString();

            List<string> categories = Database.GetCategories();

            categoryComboBox.BeginUpdate();
            categoryUpdateStarted = true;
            categoryComboBox.Items.Clear();
            categoryComboBox.Items.Add("Все категории");

            foreach (string category in categories)
                categoryComboBox.Items.Add(category);

            if (selectedCategory != null &&
                categoryComboBox.Items.Contains(selectedCategory))
            {
                categoryComboBox.SelectedItem = selectedCategory;
            }
            else
            {
                categoryComboBox.SelectedIndex = 0;
            }

            categoryComboBox.EndUpdate();
            categoryUpdateStarted = false;

            allProducts = Database.GetProducts();
            ApplyFilters();
        }
        catch (Exception ex)
        {
            if (categoryUpdateStarted)
                categoryComboBox.EndUpdate();

            MessageBox.Show(
                $"Не удалось обновить каталог:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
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
                $"Не удалось загрузить товары:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void OpenCategories()
    {
        if (currentUser.Role != "admin")
            return;

        try
        {
            using var form = new CategoryManagementForm();
            form.ShowDialog(this);
            RefreshCatalog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть управление категориями:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void OpenUsers()
    {
        if (currentUser.Role != "admin")
            return;

        try
        {
            using var form = new UserManagementForm(currentUser.UserId);
            form.ShowDialog(this);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть управление пользователями:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void OpenAddProduct()
    {
        if (currentUser.Role is not ("admin" or "manager"))
            return;

        try
        {
            using var form = new AddProductForm();

            if (form.ShowDialog(this) == DialogResult.OK)
                RefreshCatalog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть форму добавления товара:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ApplyFilters()
    {
        if (categoryComboBox.Items.Count == 0 ||
            sortComboBox.Items.Count == 0)
        {
            return;
        }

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
            string category =
                categoryComboBox.SelectedItem!.ToString()!;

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

        productsPanel.SuspendLayout();
        productsPanel.Controls.Clear();

        int availableWidth =
            Math.Max(300, productsPanel.ClientSize.Width - 45);

        int columns = Math.Max(1, availableWidth / 315);

        int cardWidth = Math.Max(
            250,
            (availableWidth - (columns - 1) * 12) / columns);

        foreach (Product product in filteredProducts)
        {
            productsPanel.Controls.Add(
                CreateProductCard(product, cardWidth));
        }

        productsPanel.ResumeLayout();

        statusLabel.Text =
            $"Найдено товаров: {filteredProducts.Count} из {allProducts.Count}";
    }

    private Panel CreateProductCard(Product product, int cardWidth)
    {
        bool canManageProducts =
            currentUser.Role is "admin" or "manager";

        bool isCustomer = currentUser.Role == "customer";

        var card = new Panel
        {
            Width = cardWidth,
            Height = canManageProducts ? 220 : isCustomer ? 250 : 172,
            Margin = new Padding(6),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var categoryLabel = new Label
        {
            Text = product.Category,
            Location = new Point(15, 12),
            Size = new Size(cardWidth - 30, 22),
            ForeColor = accentColor,
            Font = new Font("Segoe UI", 9),
            AutoEllipsis = true
        };

        var nameLabel = new Label
        {
            Text = product.Name,
            Location = new Point(15, 38),
            Size = new Size(cardWidth - 30, 30),
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = textColor,
            AutoEllipsis = true
        };

        var descriptionLabel = new Label
        {
            Text = product.Description,
            Location = new Point(15, 72),
            Size = new Size(cardWidth - 30, 30),
            ForeColor = Color.FromArgb(100, 105, 115),
            AutoEllipsis = true
        };

        var priceLabel = new Label
        {
            Text = $"{product.Price:N2} ₽",
            Location = new Point(15, 108),
            Size = new Size(cardWidth - 30, 30),
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = accentColor
        };

        var stockLabel = new Label
        {
            Text = product.StockQuantity > 0
                ? $"В наличии: {product.StockQuantity} шт."
                : "Нет в наличии",
            Location = new Point(15, 142),
            Size = new Size(cardWidth - 30, 20),
            Font = new Font("Segoe UI", 9),
            ForeColor = product.StockQuantity > 0
                ? Color.FromArgb(50, 125, 75)
                : Color.Firebrick
        };

        card.Controls.Add(categoryLabel);
        card.Controls.Add(nameLabel);
        card.Controls.Add(descriptionLabel);
        card.Controls.Add(priceLabel);
        card.Controls.Add(stockLabel);

        if (isCustomer)
        {
            var quantitySelector = new NumericUpDown
            {
                Minimum = 1,
                Maximum = Math.Max(1, product.StockQuantity),
                Value = 1,
                DecimalPlaces = 0,
                Increment = 1,
                ThousandsSeparator = true,
                Location = new Point(15, 176),
                Size = new Size(78, 30),
                Enabled = product.StockQuantity > 0
            };

            var addToCartButton = new Button
            {
                Text = product.StockQuantity > 0
                    ? "В корзину"
                    : "Нет в наличии",
                Location = new Point(105, 176),
                Size = new Size(cardWidth - 118, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = product.StockQuantity > 0
                    ? Color.FromArgb(50, 125, 75)
                    : Color.Gray,
                ForeColor = Color.White,
                Cursor = product.StockQuantity > 0
                    ? Cursors.Hand
                    : Cursors.Default,
                Enabled = product.StockQuantity > 0
            };

            addToCartButton.FlatAppearance.BorderSize = 0;

            addToCartButton.Click += (_, _) =>
            {
                try
                {
                    int quantity = (int)quantitySelector.Value;

                    Database.AddToCart(
                        currentUser.UserId,
                        product.ProductId,
                        quantity);

                    statusLabel.Text =
                        $"Добавлено в корзину: {product.Name}, {quantity} шт.";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Не удалось добавить товар в корзину:\n{ex.Message}",
                        "Ошибка",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    RefreshCatalog();
                }
            };

            card.Controls.Add(quantitySelector);
            card.Controls.Add(addToCartButton);
        }

        if (canManageProducts)
        {
            var actionsPanel = new Panel
            {
                Location = new Point(12, 176),
                Size = new Size(cardWidth - 26, 34),
                Anchor = AnchorStyles.Left |
                         AnchorStyles.Right |
                         AnchorStyles.Bottom
            };

            var editButton = new Button
            {
                Text = "Редактировать",
                Location = new Point(0, 0),
                Size = new Size(130, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = accentColor,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9)
            };

            editButton.FlatAppearance.BorderSize = 0;

            var deleteButton = new Button
            {
                Text = "Удалить",
                Location = new Point(138, 0),
                Size = new Size(85, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(175, 55, 55),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9)
            };

            deleteButton.FlatAppearance.BorderSize = 0;

            editButton.Click += (_, _) =>
            {
                try
                {
                    using var form = new ProductEditForm(product);

                    if (form.ShowDialog(this) == DialogResult.OK)
                        RefreshCatalog();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Не удалось открыть редактирование товара:\n{ex.Message}",
                        "Ошибка",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            };

            deleteButton.Click += (_, _) =>
            {
                DialogResult answer = MessageBox.Show(
                    $"Убрать товар «{product.Name}» из каталога?",
                    "Подтверждение удаления",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;

                try
                {
                    Database.DeleteProduct(product.ProductId);
                    RefreshCatalog();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Не удалось удалить товар:\n{ex.Message}",
                        "Ошибка",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            };

            actionsPanel.Controls.Add(editButton);
            actionsPanel.Controls.Add(deleteButton);
            card.Controls.Add(actionsPanel);
        }

        return card;
    }

    private void OpenOrders()
    {
        if (currentUser.Role is not ("admin" or "manager"))
            return;

        try
        {
            using var form = new OrderManagementForm();
            form.ShowDialog(this);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть управление заказами:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
