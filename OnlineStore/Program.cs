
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
            while (true)
            {
                using var loginForm = new LoginForm();
                if (loginForm.ShowDialog() != DialogResult.OK) return;
                var user = loginForm.AuthenticatedUser;
                if (user is null) return;
                using var storeForm = new Form1(user);
                DialogResult result = storeForm.ShowDialog();
                if (result != DialogResult.Retry) return;
            }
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
