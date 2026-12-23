
using System.Drawing;
using System.Windows.Forms;
using OnlineStore.Data;

namespace OnlineStore;

public class RegisterForm : Form
{
    private readonly TextBox nameBox = new();
    private readonly TextBox emailBox = new();
    private readonly TextBox passwordBox = new();
    private readonly TextBox confirmBox = new();

    public RegisterForm()
    {
        Text = "Регистрация — OnlineStore";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var title = new Label
        {
            Text = "Создание аккаунта",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(75, 18)
        };

        AddField("Имя", nameBox, 65);
        AddField("Email", emailBox, 120);
        AddField("Пароль", passwordBox, 175);
        AddField("Повторите пароль", confirmBox, 230);

        passwordBox.UseSystemPasswordChar = true;
        confirmBox.UseSystemPasswordChar = true;

        var registerButton = new Button
        {
            Text = "Зарегистрироваться",
            Location = new Point(25, 290),
            Size = new Size(210, 38)
        };

        var cancelButton = new Button
        {
            Text = "Отмена",
            Location = new Point(245, 290),
            Size = new Size(130, 38),
            DialogResult = DialogResult.Cancel
        };

        registerButton.Click += (_, _) => Register();
        Controls.AddRange([title, registerButton, cancelButton]);

        AcceptButton = registerButton;
        CancelButton = cancelButton;
    }

    private void AddField(string label, TextBox box, int y)
    {
        Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Location = new Point(25, y)
        });

        box.Location = new Point(25, y + 22);
        box.Size = new Size(350, 27);
        Controls.Add(box);
    }

    private void Register()
    {
        if (passwordBox.Text != confirmBox.Text)
        {
            MessageBox.Show(
                "Пароли не совпадают.",
                "Проверка данных",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Database.RegisterCustomer(
                nameBox.Text,
                emailBox.Text,
                passwordBox.Text);

            MessageBox.Show(
                "Аккаунт создан. Теперь можно войти.",
                "Регистрация завершена",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Не удалось зарегистрироваться",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}
