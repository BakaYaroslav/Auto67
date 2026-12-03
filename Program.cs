using System.Data.Common;
using System.Globalization;
using Auto67.Data;
using Auto67.Forms;
using Microsoft.EntityFrameworkCore;

namespace Auto67;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("et-EE");
        ApplicationConfiguration.Initialize();

        MainForm form;
        try
        {
            using (var db = new AutoDbContext())
                db.Database.Migrate();

            form = new MainForm(new AutoRegistry(() => new AutoDbContext()));
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            MessageBox.Show(
                $"Andmebaasi avamine ebaõnnestus. Kontrolli, et SQL Server Express LocalDB oleks paigaldatud ja ühendus toimiks.\n\n{ex.Message}",
                "Autod ja Omanikud", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(form);
    }
}
