
using OnlineStore.Data;

namespace OnlineStore;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            Database.Initialize();

            using var loginForm = new LoginForm();

            if (loginForm.ShowDialog() != DialogResult.OK ||
                loginForm.AuthenticatedUser is null)
            {
                return;
            }

            Application.Run(
                new Form1(loginForm.AuthenticatedUser));
        }
        catch (Exception)
        {
            MessageBox.Show(
                "Не удалось запустить приложение. Проверьте подключение к базе данных.",
                "Ошибка запуска",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
