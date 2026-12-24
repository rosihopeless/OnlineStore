using OnlineStore.Data;

namespace OnlineStore;

public class CategoryManagementForm : Form
{
    private readonly ListBox categoriesList = new();
    private readonly TextBox categoryNameBox = new();

    public CategoryManagementForm()
    {
        Text = "Управление категориями";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 440);
        MinimumSize = new Size(420, 440);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var titleLabel = new Label
        {
            Text = "Категории товаров",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            Location = new Point(20, 15),
            AutoSize = true
        };

        categoriesList.Location = new Point(20, 55);
        categoriesList.Size = new Size(370, 190);
        categoriesList.Font = new Font("Segoe UI", 11);
        categoriesList.DisplayMember = "Name";

        var nameLabel = new Label
        {
            Text = "Название новой категории",
            Location = new Point(20, 255),
            AutoSize = true
        };

        categoryNameBox.Location = new Point(20, 278);
        categoryNameBox.Size = new Size(370, 28);

        var addButton = new Button
        {
            Text = "Добавить",
            Location = new Point(20, 320),
            Size = new Size(175, 35)
        };

        var deleteButton = new Button
        {
            Text = "Удалить выбранную",
            Location = new Point(215, 320),
            Size = new Size(175, 35)
        };

        addButton.Click += AddButton_Click;
        deleteButton.Click += DeleteButton_Click;

        var closeButton = new Button
        {
            Text = "Закрыть",
            Location = new Point(300, 365),
            Size = new Size(90, 30)
        };
        closeButton.Click += (_, _) => Close();

        Controls.AddRange(
        [
            titleLabel,
            categoriesList,
            nameLabel,
            categoryNameBox,
            addButton,
            deleteButton,
            closeButton
        ]);

        LoadCategories();
    }

    private void LoadCategories()
    {
        categoriesList.DataSource = null;
        categoriesList.DataSource = Database.GetCategoryList();
    }

    private void AddButton_Click(object? sender, EventArgs e)
    {
        string name = categoryNameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Введите название категории.");
            return;
        }

        try
        {
            Database.AddCategory(name);
            categoryNameBox.Clear();
            LoadCategories();

            MessageBox.Show(
                "Категория добавлена.",
                "OnlineStore",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
            when (ex.SqliteErrorCode == 19)
        {
            MessageBox.Show(
                "Категория с таким названием уже существует.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось добавить категорию:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        if (categoriesList.SelectedItem is not
            ValueTuple<int, string> selected)
        {
            MessageBox.Show("Выберите категорию для удаления.");
            return;
        }

        var confirmation = MessageBox.Show(
            $"Удалить категорию «{selected.Item2}»?",
            "Подтверждение",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
            return;

        try
        {
            Database.DeleteCategory(selected.Item1);
            LoadCategories();

            MessageBox.Show("Категория удалена.");
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(
                ex.Message,
                "Удаление невозможно",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось удалить категорию:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
