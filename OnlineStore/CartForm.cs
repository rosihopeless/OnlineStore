
using System;
using System.Drawing;
using System.Windows.Forms;
using OnlineStore.Data;

namespace OnlineStore;

public class CartForm : Form
{
    private readonly int userId;

    private readonly DataGridView cartGrid = new();
    private readonly NumericUpDown quantityInput = new();
    private readonly TextBox addressInput = new();
    private readonly Label totalLabel = new();

    private readonly Color accentColor = Color.FromArgb(40, 85, 140);
    private readonly Color backgroundColor = Color.FromArgb(245, 246, 248);

    public CartForm(int userId)
    {
        this.userId = userId;

        Text = "OnlineStore — корзина";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 500);
        Size = new Size(900, 600);
        BackColor = backgroundColor;
        Font = new Font("Segoe UI", 10);

        BuildInterface();
        RefreshCart();
    }

    private void BuildInterface()
    {
        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = backgroundColor
        };

        mainLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 55));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 180));

        var titleLabel = new Label
        {
            Text = "Корзина покупателя",
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 12, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = accentColor,
            BackColor = Color.White
        };

        cartGrid.Dock = DockStyle.Fill;
        cartGrid.BackgroundColor = Color.White;
        cartGrid.BorderStyle = BorderStyle.None;
        cartGrid.AllowUserToAddRows = false;
        cartGrid.AllowUserToDeleteRows = false;
        cartGrid.ReadOnly = true;
        cartGrid.MultiSelect = false;
        cartGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        cartGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        cartGrid.RowHeadersVisible = false;
        cartGrid.AllowUserToResizeRows = false;

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ProductId",
            HeaderText = "ID",
            Visible = false
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ProductName",
            HeaderText = "Товар",
            FillWeight = 200
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Price",
            HeaderText = "Цена",
            FillWeight = 90
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Quantity",
            HeaderText = "Количество",
            FillWeight = 85
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "LineTotal",
            HeaderText = "Сумма",
            FillWeight = 100
        });

        cartGrid.SelectionChanged += (_, _) =>
        {
            if (cartGrid.CurrentRow == null)
                return;

            if (int.TryParse(
                cartGrid.CurrentRow.Cells["Quantity"].Value?.ToString(),
                out int quantity))
            {
                quantityInput.Value = Math.Clamp(
                    quantity,
                    (int)quantityInput.Minimum,
                    (int)quantityInput.Maximum);
            }
        };

        var bottomLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12, 8, 12, 8),
            Margin = Padding.Empty,
            BackColor = Color.White
        };

        bottomLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        bottomLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 42));

        bottomLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 32));

        bottomLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        var quantityPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.White
        };

        var quantityLabel = new Label
        {
            Text = "Количество:",
            AutoSize = true,
            Margin = new Padding(3, 8, 8, 0)
        };

        quantityInput.Minimum = 1;
        quantityInput.Maximum = 10000;
        quantityInput.Value = 1;
        quantityInput.Width = 75;
        quantityInput.Margin = new Padding(0, 4, 8, 0);

        var updateButton = CreateButton(
            "Изменить количество", 175, accentColor);

        updateButton.Margin = new Padding(0, 2, 8, 0);
        updateButton.Click += (_, _) => UpdateSelectedQuantity();

        var removeButton = CreateButton(
            "Удалить товар", 130, Color.FromArgb(175, 55, 55));

        removeButton.Margin = new Padding(0, 2, 0, 0);
        removeButton.Click += (_, _) => RemoveSelectedItem();

        quantityPanel.Controls.Add(quantityLabel);
        quantityPanel.Controls.Add(quantityInput);
        quantityPanel.Controls.Add(updateButton);
        quantityPanel.Controls.Add(removeButton);

        totalLabel.Text = "Итого: 0,00 ₽";
        totalLabel.Dock = DockStyle.Fill;
        totalLabel.TextAlign = ContentAlignment.MiddleLeft;
        totalLabel.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        totalLabel.ForeColor = accentColor;
        totalLabel.Margin = Padding.Empty;

        var checkoutPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.White
        };

        var addressLabel = new Label
        {
            Text = "Адрес доставки:",
            AutoSize = true,
            Margin = new Padding(3, 8, 8, 0)
        };

        addressInput.Width = 220;
        addressInput.Margin = new Padding(0, 3, 8, 0);
        addressInput.PlaceholderText = "Введите адрес доставки";

        var checkoutButton = CreateButton(
            "Оформить заказ", 155, Color.FromArgb(50, 125, 75));

        checkoutButton.Margin = new Padding(0, 1, 8, 0);
        checkoutButton.Click += (_, _) => Checkout();

        var refreshButton = CreateButton(
            "Обновить", 100, Color.FromArgb(90, 100, 115));

        refreshButton.Margin = new Padding(0, 1, 0, 0);
        refreshButton.Click += (_, _) => RefreshCart();

        checkoutPanel.Controls.Add(addressLabel);
        checkoutPanel.Controls.Add(addressInput);
        checkoutPanel.Controls.Add(checkoutButton);
        checkoutPanel.Controls.Add(refreshButton);

        bottomLayout.Controls.Add(quantityPanel, 0, 0);
        bottomLayout.Controls.Add(totalLabel, 0, 1);
        bottomLayout.Controls.Add(checkoutPanel, 0, 2);

        mainLayout.Controls.Add(titleLabel, 0, 0);
        mainLayout.Controls.Add(cartGrid, 0, 1);
        mainLayout.Controls.Add(bottomLayout, 0, 2);

        Controls.Add(mainLayout);
    }

    private Button CreateButton(string text, int width, Color color)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private int? GetSelectedProductId()
    {
        if (cartGrid.CurrentRow == null)
            return null;

        if (int.TryParse(
            cartGrid.CurrentRow.Cells["ProductId"].Value?.ToString(),
            out int productId))
        {
            return productId;
        }

        return null;
    }

    private void RefreshCart()
    {
        try
        {
            cartGrid.Rows.Clear();

            var items = Database.GetCartItems(userId);
            decimal total = 0;

            foreach (var item in items)
            {
                cartGrid.Rows.Add(
                    item.ProductId,
                    item.Name,
                    $"{item.Price:N2} ₽",
                    item.Quantity,
                    $"{item.LineTotal:N2} ₽");

                total += item.LineTotal;
            }

            totalLabel.Text = $"Итого: {total:N2} ₽";

            if (cartGrid.Rows.Count > 0)
            {
                cartGrid.Rows[0].Selected = true;
                cartGrid.CurrentCell = cartGrid.Rows[0].Cells["ProductName"];
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить корзину:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void UpdateSelectedQuantity()
    {
        int? productId = GetSelectedProductId();

        if (productId == null)
        {
            MessageBox.Show(
                "Сначала выберите товар в корзине.",
                "Корзина",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        try
        {
            Database.UpdateCartItemQuantity(
                userId,
                productId.Value,
                (int)quantityInput.Value);

            RefreshCart();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось изменить количество:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            RefreshCart();
        }
    }

    private void RemoveSelectedItem()
    {
        int? productId = GetSelectedProductId();

        if (productId == null)
        {
            MessageBox.Show(
                "Сначала выберите товар в корзине.",
                "Корзина",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var answer = MessageBox.Show(
            "Удалить выбранный товар из корзины?",
            "Подтверждение",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        try
        {
            Database.RemoveCartItem(userId, productId.Value);
            RefreshCart();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось удалить товар:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void Checkout()
    {
        if (cartGrid.Rows.Count == 0)
        {
            MessageBox.Show(
                "Корзина пуста. Добавьте товары перед оформлением заказа.",
                "Корзина",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        string address = addressInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(address))
        {
            MessageBox.Show(
                "Введите адрес доставки.",
                "Оформление заказа",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            addressInput.Focus();
            return;
        }

        var answer = MessageBox.Show(
            $"Оформить заказ с доставкой по адресу:\n{address}?",
            "Подтверждение заказа",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        try
        {
            int orderId = Database.Checkout(userId, address);

            MessageBox.Show(
                $"Заказ №{orderId} успешно оформлен!",
                "Заказ создан",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            addressInput.Clear();
            RefreshCart();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось оформить заказ:\n{ex.Message}",
                "Ошибка оформления",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            RefreshCart();
        }
    }
}
