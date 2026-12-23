
using System.Drawing;
using System.Windows.Forms;
using OnlineStore.Data;
using OnlineStore.Models;

namespace OnlineStore;

public class LoginForm : Form
{
    private readonly TextBox emailTextBox = new();
    private readonly TextBox passwordTextBox = new();
    private readonly Label messageLabel = new();

    public User? AuthenticatedUser { get; private set; }

    public LoginForm()
    {
        Text = "Авторизация — OnlineStore";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var titleLabel = new Label
        {
            Text = "Вход в OnlineStore",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(85, 20)
        };

        var emailLabel = new Label
        {
            Text = "Email",
            AutoSize = true,
            Location = new Point(30, 75)
        };

        emailTextBox.Location = new Point(30, 98);
        emailTextBox.Size = new Size(320, 27);

        var passwordLabel = new Label
        {
            Text = "Пароль",
            AutoSize = true,
            Location = new Point(30, 135)
        };

        passwordTextBox.Location = new Point(30, 158);
        passwordTextBox.Size = new Size(320, 27);
        passwordTextBox.UseSystemPasswordChar = true;

        var loginButton = new Button
        {
            Text = "Войти",
            Location = new Point(30, 200),
            Size = new Size(150, 35)
        };

        var cancelButton = new Button
        {
            Text = "Выход",
            Location = new Point(200, 200),
            Size = new Size(150, 35),
            DialogResult = DialogResult.Cancel
        };

        var registerButton = new Button
        {
            Text = "Регистрация",
            Location = new Point(30, 242),
            Size = new Size(320, 32)
        };

        messageLabel.Location = new Point(30, 280);
        messageLabel.Size = new Size(320, 35);
        messageLabel.ForeColor = Color.DarkRed;

        loginButton.Click += LoginButton_Click;
        passwordTextBox.KeyDown += PasswordTextBox_KeyDown;

        registerButton.Click += (_, _) =>
        {
            using var registerForm = new RegisterForm();
            registerForm.ShowDialog(this);
        };

        Controls.AddRange(
        [
            titleLabel,
            emailLabel,
            emailTextBox,
            passwordLabel,
            passwordTextBox,
            loginButton,
            cancelButton,
            registerButton,
            messageLabel
        ]);

        AcceptButton = loginButton;
        CancelButton = cancelButton;
    }

    private void LoginButton_Click(object? sender, EventArgs e)
    {
        string email = emailTextBox.Text.Trim();
        string password = passwordTextBox.Text;

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            messageLabel.Text = "Введите email и пароль.";
            return;
        }

        try
        {
            User? user = Database.AuthenticateUser(email, password);

            if (user is null)
            {
                messageLabel.Text = "Неверный email или пароль.";
                return;
            }

            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception)
        {
            messageLabel.Text =
                "Не удалось выполнить вход. Попробуйте позже.";
        }
    }

    private void PasswordTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            LoginButton_Click(sender, EventArgs.Empty);
        }
    }
}
