using System.Data.Common;
using System.Drawing.Drawing2D;
using Auto67.Data;
using Auto67.Models;
using Auto67.UI;

namespace Auto67.Forms;

internal sealed class PortalForm : Form
{
    private readonly AutoRegistry registry;
    private readonly Bitmap workshopPhoto;
    private readonly AccountSession session;
    private readonly Label accountStatus;

    internal PortalForm(AutoRegistry registry, AccountSession session)
    {
        this.registry = registry;
        this.session = session;
        workshopPhoto = LoadPhoto();

        Text = "Auto67 · Autoteenindus";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(990, 700);
        Size = new Size(1230, 800);
        BackColor = WorkshopUi.Canvas;

        accountStatus = WorkshopUi.Label(session.IsAdministrator ? $"Kliendivaate eelvaade · {session.DisplayName}" : $"Kliendikonto · {session.DisplayName}");

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
        layout.Controls.Add(BuildNavigation(), 0, 0);
        layout.Controls.Add(BuildHero(), 0, 1);
        layout.Controls.Add(BuildLinks(), 0, 2);
        layout.Controls.Add(BuildFooter(), 0, 3);
        Controls.Add(layout);
    }

    private Control BuildNavigation()
    {
        var nav = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty,
            Padding = new Padding(34, 17, 34, 15)
        };
        var brand = WorkshopUi.Label("Auto67", 22, FontStyle.Bold);
        brand.ForeColor = WorkshopUi.Navy;
        brand.Location = new Point(34, 15);
        var links = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
        links.Controls.AddRange([
            WorkshopUi.Button("Minu broneeringud", () => BookingWindow.Show(this, registry, session, workshop: false)),
            WorkshopUi.Button("Hinnakiri", OpenPriceList),
            WorkshopUi.Button("Hooldusajalugu", OpenHistory),
            session.IsAdministrator ? WorkshopUi.Button("Tagasi haldusse", Close)
                : WorkshopUi.Button("Logi välja", () => DialogResult = DialogResult.Retry)
        ]);
        nav.Controls.AddRange([brand, links]);
        return nav;
    }

    private void Book(int? selectedService = null) => ShowDatabaseView(() =>
    {
        var services = registry.ReadPriceList();
        if (services.Count == 0)
        {
            MessageBox.Show(this, "Broneeritavaid teenuseid praegu pole.", "Auto67");
            return;
        }
        var options = services.Select(item => new BookingOption(item.Id, $"{item.Name} · {item.Price:C2}")).ToList();
        var choice = RecordEditor.Choices(options, selectedService ?? options[0].Id, nameof(BookingOption.Label), nameof(BookingOption.Id));
        var plate = RecordEditor.TextField(20, null);
        var date = new DateTimePicker { Format = DateTimePickerFormat.Short, MinDate = DateTime.Today, Value = DateTime.Today.AddDays(1) };
        using var editor = new RecordEditor("Broneeri teenus", ("Teenus ja hind", choice),
            ("Auto registreerimisnumber", plate), ("Soovitud kuupäev", date));
        editor.SetSubmitText("Saada taotlus");
        int bookingId = 0;
        editor.SaveRequested += () =>
        {
            try
            {
                bookingId = registry.RequestBooking(session.Id, RecordEditor.SelectedId(choice, "Vali teenus."), plate.Text, date.Value);
                editor.DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                editor.ShowError(ex.Message);
            }
            catch (Exception ex) when (ex is DbException or Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                editor.ShowError("Taotlust ei saanud salvestada. Kontrolli ühendust.");
            }
        };
        if (editor.ShowDialog(this) == DialogResult.OK)
            MessageBox.Show(this, $"Taotlus nr {bookingId} ootab töökoja kinnitust. Seisu näed jaotises „Minu broneeringud“.", "Auto67");
    });

    private sealed record BookingOption(int Id, string Label);

    private Control BuildHero()
    {
        var hero = new HeroPanel
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(48, 23, 48, 23)
        };
        var columns = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Margin = Padding.Empty, BackColor = Color.Transparent
        };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var copy = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Anchor = AnchorStyles.Left,
            FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 20, 0)
        };
        var accent = new Panel
        {
            Width = 48, Height = 4, BackColor = Color.FromArgb(106, 192, 254), Margin = new Padding(0, 0, 0, 14)
        };
        var headline = WorkshopUi.Label("Autohooldus,\nmis hoiab sind teel.", 33, FontStyle.Bold);
        headline.ForeColor = Color.White;
        headline.Margin = new Padding(0, 0, 0, 16);
        var description = WorkshopUi.Label("Vali teenus, saada töökojale broneeringutaotlus ja jälgi selle kinnitamist.", 12);
        description.MaximumSize = new Size(330, 0);
        description.ForeColor = Color.FromArgb(213, 230, 245);
        description.Margin = new Padding(0, 0, 0, 24);
        var action = WorkshopUi.Button("Broneeri teenus  ›", () => Book(), primary: true);
        action.MinimumSize = new Size(166, 42);
        action.Margin = Padding.Empty;
        copy.Controls.AddRange([accent, headline, description, action]);

        var photo = new PictureBox
        {
            Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4),
            Image = workshopPhoto, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent,
            AccessibleName = "Auto67 autotöökoda"
        };
        columns.Controls.Add(copy, 0, 0);
        columns.Controls.Add(photo, 1, 0);
        hero.Controls.Add(columns);
        return hero;
    }

    private Control BuildLinks()
    {
        var section = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty,
            Padding = new Padding(34, 17, 34, 8)
        };
        for (var index = 0; index < 3; index++)
            section.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));

        var services = registry.ReadPriceList().Take(3).ToList();
        if (services.Count == 0)
        {
            var empty = WorkshopUi.Label("Teenuste hinnakiri on koostamisel.", 14);
            empty.Anchor = AnchorStyles.Left;
            section.Controls.Add(empty);
            section.SetColumnSpan(empty, 3);
        }
        for (var index = 0; index < services.Count; index++)
        {
            var service = services[index];
            section.Controls.Add(LinkCard(service.Name, service.Price.ToString("C2"),
                WorkshopUi.Button("Broneeri", () => Book(service.Id))), index, 0);
        }
        return section;
    }

    private static Control LinkCard(string title, string description, Button action)
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            BackColor = Color.White, Margin = new Padding(7, 0, 7, 0), Padding = new Padding(17, 13, 17, 11)
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var heading = WorkshopUi.Label(title, 14, FontStyle.Bold);
        var note = WorkshopUi.Label(description);
        note.ForeColor = WorkshopUi.Muted;
        action.Margin = Padding.Empty;
        action.Anchor = AnchorStyles.Left;
        card.Controls.Add(heading, 0, 0);
        card.Controls.Add(note, 0, 1);
        card.Controls.Add(action, 0, 2);
        return card;
    }

    private Control BuildFooter()
    {
        accountStatus.AutoSize = false;
        accountStatus.Dock = DockStyle.Fill;
        accountStatus.TextAlign = ContentAlignment.MiddleLeft;
        accountStatus.Padding = new Padding(41, 0, 41, 0);
        accountStatus.ForeColor = WorkshopUi.Muted;
        return accountStatus;
    }

    private void OpenPriceList() => ShowDatabaseView(() =>
        ShowList("Teenused ja hinnad", "Hinnakirjas pole veel teenuseid.", registry.ReadPriceList(),
            WorkshopUi.Column(nameof(Service.Name), "Teenus", 150),
            WorkshopUi.Column(nameof(Service.Price), "Hind", 60, "C2")));

    private void OpenHistory()
    {
        ShowDatabaseView(() =>
        {
            var history = registry.ReadCustomerHistory(session.Id).Select(item => new HistoryRow(
                item.DateOfService, item.Car.RegistrationNumber, item.Service.Name, item.Mileage)).ToList();
            ShowList("Minu hooldusajalugu", "Sinu autode hooldusajalugu on praegu tühi.", history,
                WorkshopUi.Column(nameof(HistoryRow.Date), "Kuupäev", 80, "dd.MM.yyyy"),
                WorkshopUi.Column(nameof(HistoryRow.Car), "Auto", 95),
                WorkshopUi.Column(nameof(HistoryRow.Service), "Teenus", 180),
                WorkshopUi.Column(nameof(HistoryRow.Mileage), "Läbisõit (km)", 95, "N0"));
        });
    }

    private void ShowList<T>(string title, string empty, List<T> rows, params DataGridViewColumn[] columns)
    {
        using var form = new Form
        {
            Text = title, Font = Font, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
            Size = new Size(750, 470), MinimizeBox = false, BackColor = Color.White, Padding = new Padding(22)
        };
        var heading = WorkshopUi.Label(title, 20, FontStyle.Bold);
        heading.AutoSize = false;
        heading.Height = 54;
        heading.Dock = DockStyle.Top;

        var content = new Panel { Dock = DockStyle.Fill };
        var grid = WorkshopUi.Grid(columns);
        grid.DataSource = rows;
        content.Controls.Add(grid);
        if (rows.Count == 0)
        {
            var note = WorkshopUi.Label(empty);
            note.ForeColor = WorkshopUi.Muted;
            note.Location = new Point(8, 52);
            content.Controls.Add(note);
            note.BringToFront();
        }

        form.Controls.Add(content);
        form.Controls.Add(heading);
        form.ShowDialog(this);
    }

    private void ShowDatabaseView(Action open)
    {
        try
        {
            open();
        }
        catch (DbException)
        {
            MessageBox.Show(this, "Andmebaas pole saadaval. Kontrolli LocalDB ühendust.", "Auto67",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Bitmap LoadPhoto(string resource = "Auto67.WorkshopPhoto")
    {
        using var stream = typeof(PortalForm).Assembly.GetManifestResourceStream(resource)!;
        using var photo = Image.FromStream(stream);
        return new Bitmap(photo);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            workshopPhoto.Dispose();
    }

    private sealed record HistoryRow(DateTime Date, string Car, string Service, int Mileage);

    private sealed class HeroPanel : Panel
    {
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (ClientSize.Width == 0 || ClientSize.Height == 0)
                return;
            using var brush = new LinearGradientBrush(ClientRectangle, WorkshopUi.Navy,
                Color.FromArgb(29, 82, 124), LinearGradientMode.ForwardDiagonal);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }
}
