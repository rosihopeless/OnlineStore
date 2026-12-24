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

                if (loginForm.ShowDialog() != DialogResult.OK ||
                    loginForm.AuthenticatedUser is null)
                {
                    return;
                }

                using var storeForm = new Form1(loginForm.AuthenticatedUser);
                DialogResult result = storeForm.ShowDialog();

                if (result != DialogResult.Retry)
                    return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось запустить приложение. Проверьте подключение к базе данных.\n\n{ex.Message}",
                "Ошибка запуска",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
