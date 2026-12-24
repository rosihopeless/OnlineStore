using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using OnlineStore.Data;

namespace OnlineStore;

public class CartForm : Form
{
    private readonly int userId;

    private readonly QuantityStepperDataGridView cartGrid = new();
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

        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));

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
        cartGrid.ReadOnly = false;
        cartGrid.MultiSelect = false;
        cartGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        cartGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        cartGrid.RowHeadersVisible = false;
        cartGrid.AllowUserToResizeRows = false;
        cartGrid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        cartGrid.StandardTab = true;

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ProductId",
            HeaderText = "ID",
            Visible = false,
            ReadOnly = true
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "StockQuantity",
            HeaderText = "Остаток",
            Visible = false,
            ReadOnly = true
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ProductName",
            HeaderText = "Товар",
            FillWeight = 200,
            ReadOnly = true
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Price",
            HeaderText = "Цена",
            FillWeight = 90,
            ReadOnly = true
        });

        cartGrid.Columns.Add(new QuantityStepperColumn
        {
            Name = "Quantity",
            HeaderText = "Количество",
            FillWeight = 105,
            ReadOnly = false,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            ValueType = typeof(int),
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Format = "0",
                Padding = new Padding(0, 0, QuantityStepperCell.SpinnerWidth, 0)
            }
        });

        cartGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "LineTotal",
            HeaderText = "Сумма",
            FillWeight = 100,
            ReadOnly = true
        });

        cartGrid.EditingControlShowing += CartGrid_EditingControlShowing;
        cartGrid.CellValidating += CartGrid_CellValidating;
        cartGrid.CellEndEdit += CartGrid_CellEndEdit;
        cartGrid.SpinnerStepRequested += CartGrid_SpinnerStepRequested;

        var bottomLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12, 8, 12, 8),
            Margin = Padding.Empty,
            BackColor = Color.White
        };

        bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottomLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        bottomLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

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

        var removeButton = CreateButton(
            "Удалить", 80, Color.FromArgb(175, 55, 55));
        removeButton.Margin = new Padding(0, 1, 6, 0);
        removeButton.Click += (_, _) => RemoveSelectedItem();

        var refreshButton = CreateButton(
            "Обновить", 90, Color.FromArgb(90, 100, 115));
        refreshButton.Margin = new Padding(0, 1, 6, 0);
        refreshButton.Click += (_, _) => RefreshCart();

        var closeButton = CreateButton(
            "Закрыть", 80, Color.FromArgb(100, 105, 115));
        closeButton.Margin = new Padding(0, 1, 0, 0);
        closeButton.Click += (_, _) => Close();

        checkoutPanel.Controls.Add(addressLabel);
        checkoutPanel.Controls.Add(addressInput);
        checkoutPanel.Controls.Add(checkoutButton);
        checkoutPanel.Controls.Add(removeButton);
        checkoutPanel.Controls.Add(refreshButton);
        checkoutPanel.Controls.Add(closeButton);

        bottomLayout.Controls.Add(totalLabel, 0, 0);
        bottomLayout.Controls.Add(checkoutPanel, 0, 1);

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
            Convert.ToString(cartGrid.CurrentRow.Cells["ProductId"].Value),
            out int productId))
        {
            return productId;
        }

        return null;
    }

    private void CartGrid_EditingControlShowing(
        object? sender,
        DataGridViewEditingControlShowingEventArgs e)
    {
        if (cartGrid.CurrentCell?.OwningColumn?.Name != "Quantity" ||
            e.Control is not TextBox textBox)
        {
            return;
        }

        // The editing control is reused by DataGridView, so remove the handler
        // first to avoid attaching it more than once.
        textBox.KeyPress -= QuantityTextBox_KeyPress;
        textBox.KeyPress += QuantityTextBox_KeyPress;
    }

    private static void QuantityTextBox_KeyPress(object? sender, KeyPressEventArgs e)
    {
        // Allow digits and control keys (Backspace, Ctrl+A, and so on).
        if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            e.Handled = true;
    }

    private void CartGrid_CellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || cartGrid.Columns[e.ColumnIndex].Name != "Quantity")
            return;

        string text = Convert.ToString(e.FormattedValue, CultureInfo.CurrentCulture) ?? string.Empty;

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int quantity) ||
            quantity < 1)
        {
            e.Cancel = true;
            MessageBox.Show(
                "Количество должно быть целым числом не меньше 1.",
                "Неверное количество",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        DataGridViewRow row = cartGrid.Rows[e.RowIndex];
        if (!int.TryParse(Convert.ToString(row.Cells["StockQuantity"].Value), out int stockQuantity))
            return;

        if (quantity > stockQuantity)
        {
            e.Cancel = true;
            MessageBox.Show(
                $"На складе доступно {stockQuantity} шт. этого товара.",
                "Недостаточно товара",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    private void CartGrid_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || cartGrid.Columns[e.ColumnIndex].Name != "Quantity")
            return;

        DataGridViewRow row = cartGrid.Rows[e.RowIndex];

        if (!int.TryParse(Convert.ToString(row.Cells["Quantity"].Value), out int quantity) ||
            !int.TryParse(Convert.ToString(row.Cells["ProductId"].Value), out int productId))
        {
            ScheduleCartRefresh();
            return;
        }

        try
        {
            Database.UpdateCartItemQuantity(userId, productId, quantity);
            ScheduleCartRefresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось изменить количество:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            ScheduleCartRefresh();
        }
    }

    private void CartGrid_SpinnerStepRequested(int rowIndex, bool increase)
    {
        if (rowIndex < 0 || rowIndex >= cartGrid.Rows.Count)
            return;

        DataGridViewRow row = cartGrid.Rows[rowIndex];

        if (!int.TryParse(Convert.ToString(row.Cells["Quantity"].Value), out int currentQuantity) ||
            !int.TryParse(Convert.ToString(row.Cells["ProductId"].Value), out int productId) ||
            !int.TryParse(Convert.ToString(row.Cells["StockQuantity"].Value), out int stockQuantity))
        {
            ScheduleCartRefresh();
            return;
        }

        int newQuantity = increase ? currentQuantity + 1 : currentQuantity - 1;

        if (newQuantity < 1)
            return;

        if (increase && newQuantity > stockQuantity)
        {
            MessageBox.Show(
                $"На складе доступно {stockQuantity} шт. этого товара.",
                "Недостаточно товара",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        try
        {
            Database.UpdateCartItemQuantity(userId, productId, newQuantity);
            ScheduleCartRefresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось изменить количество:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            ScheduleCartRefresh();
        }
    }

    private void ScheduleCartRefresh()
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        BeginInvoke((MethodInvoker)RefreshCart);
    }

    private void RefreshCart()
    {
        try
        {
            int? previouslySelectedProductId = GetSelectedProductId();
            string? previouslySelectedColumn = cartGrid.CurrentCell?.OwningColumn?.Name;

            cartGrid.Rows.Clear();

            var items = Database.GetCartItems(userId);
            decimal total = 0;
            DataGridViewRow? rowToSelect = null;

            foreach (var item in items)
            {
                int rowIndex = cartGrid.Rows.Add(
                    item.ProductId,
                    item.StockQuantity,
                    item.Name,
                    $"{item.Price:N2} ₽",
                    item.Quantity,
                    $"{item.LineTotal:N2} ₽");

                if (previouslySelectedProductId == item.ProductId)
                    rowToSelect = cartGrid.Rows[rowIndex];

                total += item.LineTotal;
            }

            totalLabel.Text = $"Итого: {total:N2} ₽";

            if (cartGrid.Rows.Count > 0)
            {
                rowToSelect ??= cartGrid.Rows[0];
                cartGrid.ClearSelection();
                rowToSelect.Selected = true;

                // Keep keyboard editing available, but after a spinner click
                // move focus away from Quantity. If Quantity remained the
                // current editable cell, the next arrow click could be handled
                // by the grid's editing control instead of CellMouseClick.
                string columnName = previouslySelectedColumn is not null &&
                    previouslySelectedColumn != "Quantity" &&
                    cartGrid.Columns.Contains(previouslySelectedColumn) &&
                    cartGrid.Columns[previouslySelectedColumn]?.Visible == true
                        ? previouslySelectedColumn
                        : "ProductName";

                cartGrid.CurrentCell = rowToSelect.Cells[columnName];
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

        if (cartGrid.IsCurrentCellInEditMode && !cartGrid.EndEdit())
            return;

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

    private sealed class QuantityStepperDataGridView : DataGridView
    {
        public event Action<int, bool>? SpinnerStepRequested;

        private bool spinnerMouseDown;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                DataGridView.HitTestInfo hit = HitTest(e.X, e.Y);

                if (hit.RowIndex >= 0 && hit.ColumnIndex >= 0 &&
                    Columns[hit.ColumnIndex].Name == "Quantity")
                {
                    Rectangle cellBounds = GetCellDisplayRectangle(
                        hit.ColumnIndex, hit.RowIndex, false);

                    Rectangle spinnerBounds = new Rectangle(
                        cellBounds.Right - QuantityStepperCell.SpinnerWidth - 1,
                        cellBounds.Top + 1,
                        QuantityStepperCell.SpinnerWidth,
                        Math.Max(0, cellBounds.Height - 2));

                    if (spinnerBounds.Contains(e.Location))
                    {
                        // Consume spinner clicks before DataGridView starts editing
                        // the cell. This makes one click enough, even after a value
                        // change, while normal cell clicks still allow keyboard input.
                        spinnerMouseDown = true;
                        Focus();
                        CurrentCell = Rows[hit.RowIndex].Cells[hit.ColumnIndex];
                        SpinnerStepRequested?.Invoke(
                            hit.RowIndex,
                            e.Y < spinnerBounds.Top + spinnerBounds.Height / 2);
                        return;
                    }
                }
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (spinnerMouseDown)
            {
                spinnerMouseDown = false;
                return;
            }

            base.OnMouseUp(e);
        }
    }

    private sealed class QuantityStepperColumn : DataGridViewColumn
    {
        public QuantityStepperColumn() : base(new QuantityStepperCell())
        {
        }

    }

    private sealed class QuantityStepperCell : DataGridViewTextBoxCell
    {
        public const int SpinnerWidth = 20;

        public override object DefaultNewRowValue => 1;

        protected override void Paint(
            Graphics graphics,
            Rectangle clipBounds,
            Rectangle cellBounds,
            int rowIndex,
            DataGridViewElementStates cellState,
            object? value,
            object? formattedValue,
            string? errorText,
            DataGridViewCellStyle cellStyle,
            DataGridViewAdvancedBorderStyle advancedBorderStyle,
            DataGridViewPaintParts paintParts)
        {
            base.Paint(
                graphics,
                clipBounds,
                cellBounds,
                rowIndex,
                cellState,
                value,
                formattedValue,
                errorText,
                cellStyle,
                advancedBorderStyle,
                paintParts);

            if (rowIndex < 0 || cellBounds.Width <= SpinnerWidth + 2 || cellBounds.Height <= 4)
                return;

            Rectangle spinnerBounds = new Rectangle(
                cellBounds.Right - SpinnerWidth - 1,
                cellBounds.Top + 1,
                SpinnerWidth,
                cellBounds.Height - 2);

            using (var backgroundBrush = new SolidBrush(SystemColors.Control))
                graphics.FillRectangle(backgroundBrush, spinnerBounds);

            ControlPaint.DrawBorder(
                graphics,
                spinnerBounds,
                SystemColors.ControlDark,
                ButtonBorderStyle.Solid);

            int middleY = spinnerBounds.Top + spinnerBounds.Height / 2;
            using (var separatorPen = new Pen(SystemColors.ControlDark))
                graphics.DrawLine(separatorPen, spinnerBounds.Left + 1, middleY,
                    spinnerBounds.Right - 1, middleY);

            DrawTriangle(
                graphics,
                new Point(spinnerBounds.Left + spinnerBounds.Width / 2, spinnerBounds.Top + 3),
                new Point(spinnerBounds.Left + 5, middleY - 2),
                new Point(spinnerBounds.Right - 5, middleY - 2));

            DrawTriangle(
                graphics,
                new Point(spinnerBounds.Left + 5, middleY + 2),
                new Point(spinnerBounds.Right - 5, middleY + 2),
                new Point(spinnerBounds.Left + spinnerBounds.Width / 2, spinnerBounds.Bottom - 3));
        }

        private static void DrawTriangle(Graphics graphics, Point first, Point second, Point third)
        {
            using var brush = new SolidBrush(SystemColors.ControlText);
            graphics.FillPolygon(brush, new[] { first, second, third });
        }
    }
}
