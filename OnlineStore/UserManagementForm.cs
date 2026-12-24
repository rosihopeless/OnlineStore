
using System.Drawing;
using System.Windows.Forms;
using OnlineStore.Data;
using OnlineStore.Models;

namespace OnlineStore;

public class UserManagementForm : Form
{
    private readonly int adminId;
    private readonly ListBox usersListBox = new();
    private readonly ComboBox roleComboBox = new();
    private readonly Label messageLabel = new();
    private List<User> users = new();

    public UserManagementForm(int administratorId)
    {
        adminId = administratorId;

        Text = "Управление пользователями";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 470);
        MinimumSize = new Size(600, 400);
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(245, 246, 248);

        var titleLabel = new Label
        {
            Text = "Пользователи магазина",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            Location = new Point(20, 15),
            AutoSize = true
        };

        usersListBox.Location = new Point(20, 60);
        usersListBox.Size = new Size(680, 250);
        usersListBox.Anchor = AnchorStyles.Top |
                              AnchorStyles.Bottom |
                              AnchorStyles.Left |
                              AnchorStyles.Right;
        usersListBox.Font = new Font("Consolas", 9);

        var roleLabel = new Label
        {
            Text = "Роль выбранного пользователя:",
            Location = new Point(20, 325),
            AutoSize = true,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        roleComboBox.Location = new Point(230, 321);
        roleComboBox.Size = new Size(170, 30);
        roleComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        roleComboBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        roleComboBox.Items.AddRange(new object[]
        {
            "Покупатель",
            "Менеджер",
            "Администратор"
        });

        var saveRoleButton = new Button
        {
            Text = "Изменить роль",
            Location = new Point(415, 320),
            Size = new Size(140, 32),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        var deleteButton = new Button
        {
            Text = "Удалить пользователя",
            Location = new Point(20, 365),
            Size = new Size(190, 35),
            BackColor = Color.FromArgb(175, 55, 55),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        var refreshButton = new Button
        {
            Text = "Обновить список",
            Location = new Point(220, 365),
            Size = new Size(160, 35),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        messageLabel.Location = new Point(20, 410);
        messageLabel.Size = new Size(680, 35);
        messageLabel.ForeColor = Color.FromArgb(40, 85, 140);
        messageLabel.Anchor = AnchorStyles.Bottom |
                             AnchorStyles.Left |
                             AnchorStyles.Right;

        usersListBox.SelectedIndexChanged += (_, _) =>
        {
            if (usersListBox.SelectedIndex < 0)
                return;

            User selectedUser = users[usersListBox.SelectedIndex];

            roleComboBox.SelectedItem = selectedUser.Role switch
            {
                "customer" => "Покупатель",
                "manager" => "Менеджер",
                "admin" => "Администратор",
                _ => "Покупатель"
            };
        };

        saveRoleButton.Click += (_, _) => SaveRole();
        deleteButton.Click += (_, _) => DeleteSelectedUser();
        refreshButton.Click += (_, _) => LoadUsers();

        var closeButton = new Button
        {
            Text = "Закрыть",
            Location = new Point(395, 365),
            Size = new Size(90, 35),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        closeButton.Click += (_, _) => Close();

        Controls.AddRange(
        [
            titleLabel,
            usersListBox,
            roleLabel,
            roleComboBox,
            saveRoleButton,
            deleteButton,
            refreshButton,
            closeButton,
            messageLabel
        ]);

        LoadUsers();
    }

    private void LoadUsers()
    {
        try
        {
            users = Database.GetUsers();
            usersListBox.Items.Clear();

            foreach (User user in users)
            {
                string roleName = user.Role switch
                {
                    "customer" => "Покупатель",
                    "manager" => "Менеджер",
                    "admin" => "Администратор",
                    _ => user.Role
                };

                usersListBox.Items.Add(
                    $"{user.UserId} | {user.FullName} | {user.Email} | {roleName}");
            }

            messageLabel.Text = $"Пользователей: {users.Count}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить пользователей:\n{ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void SaveRole()
    {
        if (usersListBox.SelectedIndex < 0)
        {
            messageLabel.Text = "Сначала выберите пользователя.";
            return;
        }

        if (roleComboBox.SelectedItem is null)
        {
            messageLabel.Text = "Выберите новую роль.";
            return;
        }

        User selectedUser = users[usersListBox.SelectedIndex];

        string newRole = roleComboBox.SelectedItem.ToString() switch
        {
            "Покупатель" => "customer",
            "Менеджер" => "manager",
            "Администратор" => "admin",
            _ => "customer"
        };

        try
        {
            Database.UpdateUserRole(
                selectedUser.UserId,
                newRole,
                adminId);

            messageLabel.Text = "Роль пользователя изменена.";
            LoadUsers();
        }
        catch (Exception ex)
        {
            messageLabel.Text = ex.Message;
        }
    }

    private void DeleteSelectedUser()
    {
        if (usersListBox.SelectedIndex < 0)
        {
            messageLabel.Text = "Сначала выберите пользователя.";
            return;
        }

        User selectedUser = users[usersListBox.SelectedIndex];

        DialogResult answer = MessageBox.Show(
            $"Удалить пользователя «{selectedUser.FullName}»?\n" +
            "Его корзина, заказы и связанные платежи также будут удалены.",
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes)
            return;

        try
        {
            Database.DeleteUser(selectedUser.UserId, adminId);
            messageLabel.Text = "Пользователь удалён.";
            LoadUsers();
        }
        catch (Exception ex)
        {
            messageLabel.Text = ex.Message;
        }
    }
}
