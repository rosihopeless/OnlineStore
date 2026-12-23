using OnlineStore.Data;

namespace OnlineStore;

public partial class Form1 : Form
{
	private readonly DataGridView productsGrid = new();
	private readonly Label statusLabel = new();

	public Form1()
	{
		InitializeComponent();

		Text = "OnlineStore — интернет-магазин";
		StartPosition = FormStartPosition.CenterScreen;
		MinimumSize = new Size(850, 450);
		Size = new Size(1050, 600);

		BuildInterface();

		try
		{
			Database.Initialize();
			LoadProducts();
			statusLabel.Text = "База данных подключена. Товары загружены.";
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
			Location = new Point(20, 20)
		};

		var refreshButton = new Button
		{
			Text = "Обновить каталог",
			Size = new Size(150, 35),
			Location = new Point(20, 65)
		};

		refreshButton.Click += (_, _) => LoadProducts();

		productsGrid.Location = new Point(20, 115);
		productsGrid.Size = new Size(990, 380);
		productsGrid.Anchor =
			AnchorStyles.Top |
			AnchorStyles.Bottom |
			AnchorStyles.Left |
			AnchorStyles.Right;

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
			DataPropertyName = nameof(Models.Product.ProductId),
			HeaderText = "ID",
			FillWeight = 35
		});

		productsGrid.Columns.Add(new DataGridViewTextBoxColumn
		{
			DataPropertyName = nameof(Models.Product.Name),
			HeaderText = "Название",
			FillWeight = 120
		});

		productsGrid.Columns.Add(new DataGridViewTextBoxColumn
		{
			DataPropertyName = nameof(Models.Product.Description),
			HeaderText = "Описание",
			FillWeight = 160
		});

		productsGrid.Columns.Add(new DataGridViewTextBoxColumn
		{
			DataPropertyName = nameof(Models.Product.Price),
			HeaderText = "Цена, руб.",
			FillWeight = 65,
			DefaultCellStyle = new DataGridViewCellStyle
			{
				Format = "N2"
			}
		});

		productsGrid.Columns.Add(new DataGridViewTextBoxColumn
		{
			DataPropertyName = nameof(Models.Product.StockQuantity),
			HeaderText = "Остаток",
			FillWeight = 55
		});

		productsGrid.Columns.Add(new DataGridViewTextBoxColumn
		{
			DataPropertyName = nameof(Models.Product.Category),
			HeaderText = "Категория",
			FillWeight = 80
		});

		statusLabel.Location = new Point(20, 510);
		statusLabel.AutoSize = true;
		statusLabel.Anchor =
			AnchorStyles.Bottom | AnchorStyles.Left;
		statusLabel.Text = "Подготовка приложения...";

		Controls.Add(titleLabel);
		Controls.Add(refreshButton);
		Controls.Add(productsGrid);
		Controls.Add(statusLabel);
	}

	private void LoadProducts()
	{
		try
		{
			productsGrid.DataSource = Database.GetProducts();
			statusLabel.Text =
				$"Загружено товаров: {productsGrid.Rows.Count}";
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
}
