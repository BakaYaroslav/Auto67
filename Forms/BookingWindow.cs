using System.Data.Common;
using Auto67.Data;
using Auto67.Models;
using Auto67.UI;

namespace Auto67.Forms;

internal static class BookingWindow
{
    internal static void Show(Form parent, AutoRegistry registry, AccountSession session, bool workshop)
    {
        using var window = new Form
        {
            Text = workshop ? "Töökoja broneeringud" : "Minu broneeringud",
            Size = new Size(960, 500), MinimumSize = new Size(720, 340), Font = parent.Font,
            StartPosition = FormStartPosition.CenterParent, Padding = new Padding(16), BackColor = Color.White
        };
        var grid = WorkshopUi.Grid(
            WorkshopUi.Column(nameof(Row.Date), "Soovitud kuupäev", 100, "dd.MM.yyyy"),
            WorkshopUi.Column(nameof(Row.Plate), "Auto"),
            WorkshopUi.Column(nameof(Row.Service), "Teenus"),
            WorkshopUi.Column(nameof(Row.Price), "Hind", 70, "C2"),
            WorkshopUi.Column(nameof(Row.Contact), "Kliendi e-post", 160),
            WorkshopUi.Column(nameof(Row.State), "Olek"));
        grid.Columns[4].Visible = workshop;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false };
        var count = WorkshopUi.Label("");
        var accept = WorkshopUi.Button("Kinnita", () => Decide(true), primary: true);
        var decline = WorkshopUi.Button("Lükka tagasi", () => Decide(false));
        if (workshop)
            toolbar.Controls.AddRange([accept, decline]);
        toolbar.Controls.Add(WorkshopUi.Button("Värskenda", Reload));
        count.Margin = new Padding(12, 8, 0, 0);
        toolbar.Controls.Add(count);
        window.Controls.Add(grid);
        window.Controls.Add(toolbar);
        grid.SelectionChanged += (_, _) => accept.Enabled = decline.Enabled = grid.CurrentRow?.DataBoundItem is Row { Pending: true };
        Reload();
        window.ShowDialog(parent);

        void Reload()
        {
            try
            {
                var rows = registry.ReadBookings(session.Id, workshop).Select(item => new Row(item.Id, item.RequestedDate,
                    item.RegistrationNumber, item.ServiceName, item.Price, item.Email,
                    item.Status == BookingStatus.TagasiLukatud ? "Tagasi lükatud" : item.Status.ToString(),
                    item.Status == BookingStatus.Ootel)).ToList();
                grid.DataSource = rows;
                count.Text = rows.Count == 0 ? "Broneeringuid veel pole." : $"Broneeringuid: {rows.Count}";
            }
            catch (Exception ex) when (ex is InvalidOperationException or DbException)
            {
                grid.DataSource = null;
                count.Text = "Broneeringute laadimine ebaõnnestus.";
            }
        }

        void Decide(bool approved)
        {
            if (grid.CurrentRow?.DataBoundItem is not Row { Pending: true } row)
                return;
            try
            {
                registry.DecideBooking(session.Id, row.Id, approved);
            }
            catch (Exception ex) when (ex is InvalidOperationException or DbException)
            {
                MessageBox.Show(window, "Taotluse muutmine ebaõnnestus. Kontrolli taotluse olekut.", "Auto67");
            }
            Reload();
        }
    }

    private sealed record Row(int Id, DateTime Date, string Plate, string Service, decimal Price,
        string Contact, string State, bool Pending);
}
