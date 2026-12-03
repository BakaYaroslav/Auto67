using System.Data.Common;
using System.Globalization;
using Auto67.Data;
using Auto67.Forms;
using Microsoft.EntityFrameworkCore;

namespace Auto67;

internal static class Program
{
    private static AutoDbContext OpenDatabase() => new();

    [STAThread]
    private static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("et-EE");
        ApplicationConfiguration.Initialize();

        try
        {
            using (var db = new AutoDbContext())
                db.Database.Migrate();

            var accounts = new AccountService(OpenDatabase);
            var registry = new AutoRegistry(OpenDatabase);
            while (AccountDialog.Show(accounts) is { } session)
            {
                using Form workspace = session.IsAdministrator
                    ? new MainForm(registry, session.DisplayName)
                    : new PortalForm(registry, session);
                if (workspace.ShowDialog() != DialogResult.Retry)
                    break;
            }
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            MessageBox.Show(
                $"Andmebaasi avamine ebaõnnestus. Kontrolli, et SQL Server Express LocalDB oleks paigaldatud ja ühendus toimiks.\n\n{ex.Message}",
                "Autod ja Omanikud", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

    }
}
