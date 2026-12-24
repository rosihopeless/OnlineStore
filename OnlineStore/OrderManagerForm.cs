using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using OnlineStore.Data;

namespace OnlineStore;

public class OrderManagementForm : Form
{
    private readonly DataGridView ordersGrid = new();
    private readonly DataGridView itemsGrid = new();
    private readonly ComboBox statusComboBox = new();
    private readonly Label orderInfoLabel = new();
    private readonly Label totalLabel = new();

    private readonly Color accentColor = Color.FromArgb(40, 85, 140);
    private readonly Color backgroundColor = Color.FromArgb(245, 246, 248);

    public OrderManagementForm()
    {
        Text = "OnlineStore — управление заказами";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        Size = new Size(1150, 750);
        BackColor = backgroundColor;
        Font = new Font("Segoe UI", 10);

        BuildInterface();
        LoadOrders();
    }

    private void BuildInterface()
    {
        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(12),
            BackColor = backgroundColor
        };

        mainLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 48));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 55));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 42));

        mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 45));

        var titleLabel = new Label
        {
            Text = "Управление заказами",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = accentColor,
            TextAlign = ContentAlignment.MiddleLeft
        };

        ConfigureGrid(ordersGrid);

        ordersGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "OrderId",
            HeaderText = "№ заказа",
            FillWeight = 55
        });

        ordersGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Customer",
            HeaderText = "Покупатель",
            FillWeight = 130
        });

        ordersGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Email",
            HeaderText = "Электронная почта",
            FillWeight = 140
        });

        ordersGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "CreatedAt",
            HeaderText = "Дата",
            FillWeight = 105
        });

        ordersGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Status",
            HeaderText = "Статус",
            FillWeight = 95
        });

        ordersGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Total",
            HeaderText = "Сумма",
            FillWeight = 85
        });

        ordersGrid.SelectionChanged += (_, _) => LoadSelectedOrder();

        var statusPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(6, 4, 6, 4)
        };

        var statusLabel = new Label
        {
            Text = "Изменить статус:",
            AutoSize = true,
            Margin = new Padding(3, 7, 8, 0)
        };

        statusComboBox.Width = 180;
        statusComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        statusComboBox.DisplayMember = "Name";
        statusComboBox.ValueMember = "StatusId";
        statusComboBox.Margin = new Padding(0, 1, 10, 0);

        var updateStatusButton = CreateButton(
            "Сохранить статус", 155, accentColor);

        updateStatusButton.Click += (_, _) => UpdateSelectedStatus();

        var refreshButton = CreateButton(
            "Обновить", 100, Color.FromArgb(90, 100, 115));

        refreshButton.Click += (_, _) => LoadOrders();

        var closeButton = CreateButton(
            "Закрыть", 80, Color.FromArgb(100, 105, 115));
        closeButton.Click += (_, _) => Close();

        statusPanel.Controls.Add(statusLabel);
        statusPanel.Controls.Add(statusComboBox);
        statusPanel.Controls.Add(updateStatusButton);
        statusPanel.Controls.Add(refreshButton);
        statusPanel.Controls.Add(closeButton);

        var detailsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(10)
        };

        orderInfoLabel.Dock = DockStyle.Top;
        orderInfoLabel.Height = 52;
        orderInfoLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        orderInfoLabel.Text = "Выберите заказ для просмотра состава.";
        orderInfoLabel.AutoEllipsis = true;

        ConfigureGrid(itemsGrid);

        itemsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ProductName",
            HeaderText = "Товар",
            FillWeight = 180
        });

        itemsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Quantity",
            HeaderText = "Количество",
            FillWeight = 70
        });

        itemsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "UnitPrice",
            HeaderText = "Цена за шт.",
            FillWeight = 90
        });

        itemsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "LineTotal",
            HeaderText = "Стоимость",
            FillWeight = 100
        });

        totalLabel.Dock = DockStyle.Bottom;
        totalLabel.Height = 32;
        totalLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        totalLabel.ForeColor = accentColor;
        totalLabel.TextAlign = ContentAlignment.MiddleRight;
        totalLabel.Text = "Итого: 0,00 ₽";

        detailsPanel.Controls.Add(itemsGrid);
        detailsPanel.Controls.Add(totalLabel);
        detailsPanel.Controls.Add(orderInfoLabel);

        mainLayout.Controls.Add(titleLabel, 0, 0);
        mainLayout.Controls.Add(ordersGrid, 0, 1);
        mainLayout.Controls.Add(statusPanel, 0, 2);
        mainLayout.Controls.Add(detailsPanel, 0, 3);

        Controls.Add(mainLayout);

        try
        {
            statusComboBox.DataSource = Database.GetOrderStatuses()
                .Select(s => new StatusOption(s.StatusId, s.Name))
                .ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить статусы заказов:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowHeadersVisible = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoGenerateColumns = false;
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

    private int? GetSelectedOrderId()
    {
        if (ordersGrid.CurrentRow == null)
            return null;

        object? value = ordersGrid.CurrentRow.Cells["OrderId"].Value;

        if (int.TryParse(value?.ToString(), out int orderId))
            return orderId;

        return null;
    }

    private void LoadOrders()
    {
        try
        {
            int? previouslySelectedId = GetSelectedOrderId();

            var orders = Database.GetOrders();

            ordersGrid.Rows.Clear();

            foreach (var order in orders)
            {
                int rowIndex = ordersGrid.Rows.Add(
                    order.OrderId,
                    order.CustomerName,
                    order.Email,
                    order.CreatedAt,
                    order.Status,
                    $"{order.Total:N2} ₽");

                if (previouslySelectedId == order.OrderId)
                    ordersGrid.Rows[rowIndex].Selected = true;
            }

            if (ordersGrid.Rows.Count > 0)
            {
                if (previouslySelectedId.HasValue)
                {
                    for (int i = 0; i < ordersGrid.Rows.Count; i++)
                    {
                        if (Convert.ToInt32(
                                ordersGrid.Rows[i].Cells["OrderId"].Value)
                            == previouslySelectedId.Value)
                        {
                            ordersGrid.CurrentCell =
                                ordersGrid.Rows[i].Cells["Customer"];
                            break;
                        }
                    }
                }

                if (ordersGrid.CurrentRow == null)
                {
                    ordersGrid.CurrentCell =
                        ordersGrid.Rows[0].Cells["Customer"];
                }
            }
            else
            {
                itemsGrid.Rows.Clear();
                orderInfoLabel.Text = "Заказов пока нет.";
                totalLabel.Text = "Итого: 0,00 ₽";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить заказы:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void LoadSelectedOrder()
    {
        int? orderId = GetSelectedOrderId();

        if (orderId == null)
        {
            itemsGrid.Rows.Clear();
            orderInfoLabel.Text = "Выберите заказ для просмотра состава.";
            totalLabel.Text = "Итого: 0,00 ₽";
            return;
        }

        try
        {
            var order = Database.GetOrders()
                .FirstOrDefault(o => o.OrderId == orderId.Value);

            if (order.OrderId == 0)
                return;

            orderInfoLabel.Text =
                $"Заказ №{order.OrderId} | Адрес: {order.Address}";

            itemsGrid.Rows.Clear();

            decimal total = 0;

            foreach (var item in Database.GetOrderItems(orderId.Value))
            {
                itemsGrid.Rows.Add(
                    item.ProductName,
                    item.Quantity,
                    $"{item.UnitPrice:N2} ₽",
                    $"{item.LineTotal:N2} ₽");

                total += item.LineTotal;
            }

            totalLabel.Text = $"Итого: {total:N2} ₽";

            for (int i = 0; i < statusComboBox.Items.Count; i++)
            {
                if (statusComboBox.Items[i] is StatusOption option &&
                    option.Name == order.Status)
                {
                    statusComboBox.SelectedIndex = i;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить состав заказа:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void UpdateSelectedStatus()
    {
        int? orderId = GetSelectedOrderId();

        if (orderId == null)
        {
            MessageBox.Show(
                "Сначала выберите заказ.",
                "Заказы",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        if (statusComboBox.SelectedValue == null ||
            !int.TryParse(
                statusComboBox.SelectedValue.ToString(),
                out int statusId))
        {
            MessageBox.Show(
                "Выберите статус заказа.",
                "Заказы",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Database.UpdateOrderStatus(orderId.Value, statusId);

            MessageBox.Show(
                $"Статус заказа №{orderId.Value} обновлён.",
                "Заказы",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadOrders();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось изменить статус:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private sealed class StatusOption
    {
        public int StatusId { get; }
        public string Name { get; }

        public StatusOption(int statusId, string name)
        {
            StatusId = statusId;
            Name = name;
        }

        public override string ToString() => Name;
    }
}
