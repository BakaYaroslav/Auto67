using System.Data.Common;
using Auto67.Mail;
using System.Security.Cryptography;
using System.Net.Mail;
using Auto67.Data;
using Auto67.Models;
using Auto67.UI;
using Microsoft.EntityFrameworkCore;
using OwnerRecord = Auto67.Models.Owner;

namespace Auto67.Forms;

internal sealed class MainForm : Form
{
    private readonly AutoRegistry registry;
    private readonly System.Windows.Forms.Timer mailTimer = new() { Interval = 30000 };
    private readonly CancellationTokenSource mailShutdown = new();
    private bool sendingMail;
    private readonly RegistrySection<OwnerRecord> owners;
    private readonly RegistrySection<CarRow> cars;
    private readonly RegistrySection<Service> services;
    private readonly RegistrySection<MaintenanceRow> maintenance;
    private readonly Label ownerCount = StatValue();
    private readonly Label carCount = StatValue();
    private readonly Label maintenanceCount = StatValue();
    private readonly Label status = WorkshopUi.Label("");
    private RegistrySnapshot snapshot;

    internal MainForm(AutoRegistry registry, AccountSession administrator)
    {
        this.registry = registry;
        snapshot = registry.Read();
        Text = "Auto67 · Halduspaneel";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 10);
        MinimumSize = new Size(990, 700);
        Size = new Size(1190, 790);
        BackColor = WorkshopUi.Canvas;

        owners = new RegistrySection<OwnerRecord>("Omanike register", "+ Lisa omanik", "Registris pole veel ühtegi omanikku.",
            EditOwner, DeleteOwner,
            WorkshopUi.Column(nameof(OwnerRecord.FullName), "Täisnimi", 160),
            WorkshopUi.Column(nameof(OwnerRecord.Phone), "Telefon"));
        cars = new RegistrySection<CarRow>("Autode register", "+ Lisa auto", "Auto lisamiseks loo esmalt omanik.",
            row => EditCar(row?.Car), row => DeleteCar(row.Car),
            WorkshopUi.Column(nameof(CarRow.RegistrationNumber), "Registreerimisnumber", 110),
            WorkshopUi.Column(nameof(CarRow.Brand), "Mark"),
            WorkshopUi.Column(nameof(CarRow.Model), "Mudel"),
            WorkshopUi.Column(nameof(CarRow.Owner), "Omanik", 145));
        services = new RegistrySection<Service>("Teenuste register", "+ Lisa teenus", "Registris pole veel ühtegi teenust.",
            EditService, DeleteService,
            WorkshopUi.Column(nameof(Service.Name), "Teenuse nimi", 180),
            WorkshopUi.Column(nameof(Service.Price), "Hind", 60, "C2"));
        maintenance = new RegistrySection<MaintenanceRow>("Hooldusajalugu", "+ Lisa hooldus", "Hoolduskirje lisamiseks on vaja autot ja teenust.",
            row => EditMaintenance(row?.Entry), row => DeleteMaintenance(row.Entry),
            WorkshopUi.Column(nameof(MaintenanceRow.Date), "Kuupäev", 70, "dd.MM.yyyy"),
            WorkshopUi.Column(nameof(MaintenanceRow.RegistrationNumber), "Registreerimisnumber", 85),
            WorkshopUi.Column(nameof(MaintenanceRow.Car), "Auto", 135),
            WorkshopUi.Column(nameof(MaintenanceRow.Service), "Teenus", 145),
            WorkshopUi.Column(nameof(MaintenanceRow.Mileage), "Läbisõit (km)", 85, "N0"));

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.Controls.Add(BuildHeader(administrator.DisplayName), 0, 0);
        layout.Controls.Add(BuildTabs(), 0, 1);
        layout.Controls.Add(BuildStatus(administrator), 0, 2);
        Controls.Add(layout);

        mailTimer.Tick += async (_, _) => await DeliverMail(administrator.Id);
        Shown += async (_, _) => { mailTimer.Start(); await DeliverMail(administrator.Id); };
        FormClosed += (_, _) => { mailTimer.Dispose(); mailShutdown.Cancel(); mailShutdown.Dispose(); };
        BindSnapshot();
        SetStatus("Andmed on laaditud.");
    }

    private async Task DeliverMail(int administratorId)
    {
        if (sendingMail || IsDisposed)
            return;
        sendingMail = true;
        try
        {
            var settings = SmtpSettings.Read();
            if (settings is null)
            {
                SetStatus("Broneeringukirjade saatmiseks ava E-posti seaded ja salvesta SMTP konto.");
                return;
            }
            var cancellation = mailShutdown.Token;
            for (var sent = 0; sent < 10 && !cancellation.IsCancellationRequested; sent++)
            {
                var job = registry.ClaimEmail(administratorId);
                if (job is null)
                    break;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                timeout.CancelAfter(TimeSpan.FromSeconds(30));
                await settings.Send(job, timeout.Token);
                registry.CompleteEmail(administratorId, job.Id, job.Claim!.Value);
                if (!IsDisposed && !Disposing)
                    SetStatus($"SMTP server võttis broneeringu nr {job.BookingId} kirja vastu.");
            }
        }
        catch (Exception ex) when (ex is SmtpException or IOException or CryptographicException or DbException
            or OperationCanceledException or FormatException or InvalidOperationException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            if (!IsDisposed && !Disposing)
                SetStatus(SmtpSettings.DeliveryError(ex), isError: true);
        }
        finally { sendingMail = false; }
    }

    private Control BuildHeader(string administratorName)
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill, BackColor = WorkshopUi.Navy, Margin = Padding.Empty, Padding = new Padding(26, 17, 26, 17)
        };
        var title = WorkshopUi.Label("Halduspaneel", 28, FontStyle.Bold);
        title.ForeColor = Color.White;
        title.Location = new Point(26, 21);
        var subtitle = WorkshopUi.Label($"Administraator · {administratorName}", 12);
        subtitle.ForeColor = Color.FromArgb(180, 193, 210);
        subtitle.Location = new Point(29, 75);

        var stats = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, WrapContents = false, Margin = Padding.Empty,
            Padding = new Padding(0, 5, 0, 5)
        };
        stats.Controls.Add(StatCard("Omanikke", ownerCount));
        stats.Controls.Add(StatCard("Autosid", carCount));
        stats.Controls.Add(StatCard("Hooldusi", maintenanceCount));
        header.Controls.AddRange([title, subtitle, stats]);
        return header;
    }

    private static Label StatValue()
    {
        var value = WorkshopUi.Label("", 20, FontStyle.Bold);
        value.ForeColor = Color.FromArgb(143, 207, 255);
        value.Location = new Point(13, 30);
        return value;
    }

    private static Panel StatCard(string text, Label value)
    {
        var card = new Panel
        {
            Size = new Size(130, 77), Margin = new Padding(8, 0, 0, 0),
            BackColor = Color.FromArgb(27, 62, 96)
        };
        var label = WorkshopUi.Label(text, 9);
        label.ForeColor = Color.White;
        label.Location = new Point(14, 11);
        card.Controls.AddRange([label, value]);
        return card;
    }

    private Control BuildTabs()
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed, SizeMode = TabSizeMode.Fixed,
            ItemSize = new Size(200, 39), Margin = new Padding(19, 16, 19, 0),
            Name = "Registrid"
        };
        tabs.DrawItem += (_, e) =>
        {
            var selected = e.Index == tabs.SelectedIndex;
            using var background = new SolidBrush(selected ? Color.White : WorkshopUi.Canvas);
            e.Graphics.FillRectangle(background, e.Bounds);
            if (selected)
            {
                using var accent = new SolidBrush(WorkshopUi.Blue);
                e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top, e.Bounds.Width, 3);
            }
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds,
                WorkshopUi.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.DrawFocusRectangle();
        };

        tabs.TabPages.Add(Page("Omanikud", owners));
        tabs.TabPages.Add(Page("Autod", cars));
        var sectionLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = WorkshopUi.Canvas, RowCount = 3, ColumnCount = 1
        };
        sectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sectionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        sectionLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        sectionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 63));
        sectionLayout.Controls.Add(services, 0, 0);
        sectionLayout.Controls.Add(maintenance, 0, 2);
        tabs.TabPages.Add(Page("Hooldus ja Teenused", sectionLayout));
        return tabs;
    }

    private static TabPage Page(string name, Control content)
    {
        var page = new TabPage(name) { BackColor = Color.White };
        page.Controls.Add(content);
        return page;
    }

    private Control BuildStatus(AccountSession administrator)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(24, 6, 24, 7) };
        status.AutoSize = false;
        status.Dock = DockStyle.Fill;
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.AutoEllipsis = true;
        var refresh = WorkshopUi.Button("Värskenda", () => Reload("Andmeid värskendati."));
        var back = WorkshopUi.Button("Logi välja", () => DialogResult = DialogResult.Retry);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
        var preview = WorkshopUi.Button("Vaata kliendivaadet", () =>
        {
            using var portal = new PortalForm(registry, administrator);
            portal.ShowDialog(this);
        }, primary: true);
        var bookings = WorkshopUi.Button("Broneeringud", () => BookingWindow.Show(this, registry, administrator, workshop: true));
        var mail = WorkshopUi.Button("E-posti seaded", () =>
        {
            try { MailSettingsDialog.Show(this); }
            catch (Exception ex) when (ex is IOException or CryptographicException or UnauthorizedAccessException or System.Text.Json.JsonException)
            { SetStatus("Postiseadete avamine või salvestamine ebaõnnestus.", isError: true); }
        });
        actions.Controls.AddRange([bookings, mail, preview, refresh, back]);
        panel.Controls.Add(status);
        panel.Controls.Add(actions);
        return panel;
    }

    private void BindSnapshot()
    {
        owners.Bind(snapshot.Owners);
        cars.Bind(snapshot.Cars.Select(car => new CarRow(car)).ToList());
        services.Bind(snapshot.Services);
        maintenance.Bind(snapshot.Maintenance.Select(entry => new MaintenanceRow(entry)).ToList());

        cars.SetCanAdd(snapshot.Owners.Count > 0);
        maintenance.SetCanAdd(snapshot.Cars.Count > 0 && snapshot.Services.Count > 0);
        ownerCount.Text = snapshot.Owners.Count.ToString("N0");
        carCount.Text = snapshot.Cars.Count.ToString("N0");
        maintenanceCount.Text = snapshot.Maintenance.Count.ToString("N0");
    }

    private void EditOwner(OwnerRecord? item)
    {
        var name = RecordEditor.TextField(120, item?.FullName);
        var phone = RecordEditor.TextField(40, item?.Phone);
        using var editor = new RecordEditor(item is null ? "Lisa omanik" : "Muuda omanikku",
            ("Täisnimi", name), ("Telefon", phone));
        Edit(editor, () => registry.SaveOwner(item?.Id, name.Text, phone.Text));
    }

    private void EditCar(Car? item)
    {
        var brand = RecordEditor.TextField(60, item?.Brand);
        var model = RecordEditor.TextField(60, item?.Model);
        var plate = RecordEditor.TextField(20, item?.RegistrationNumber);
        var owners = snapshot.Owners.Select(person => new RegistryChoice(person.Id, $"{person.FullName} · {person.Phone}")).ToList();
        var owner = RecordEditor.Choices(owners, item?.OwnerId, nameof(RegistryChoice.Label), nameof(RegistryChoice.Id));
        using var editor = new RecordEditor(item is null ? "Lisa auto" : "Muuda autot",
            ("Mark", brand), ("Mudel", model), ("Registreerimisnumber", plate), ("Omanik", owner));
        Edit(editor, () => registry.SaveCar(item?.Id, brand.Text, model.Text, plate.Text,
            RecordEditor.SelectedId(owner, "Vali omanik.")));
    }

    private void EditService(Service? item)
    {
        var name = RecordEditor.TextField(120, item?.Name);
        var price = new NumericUpDown
        {
            DecimalPlaces = 2, Minimum = 0, Maximum = AutoRegistry.MaximumPrice,
            ThousandsSeparator = true, Value = item?.Price ?? 0
        };
        using var editor = new RecordEditor(item is null ? "Lisa teenus" : "Muuda teenust",
            ("Teenuse nimi", name), ("Hind (€)", price));
        Edit(editor, () => registry.SaveService(item?.Id, name.Text, price.Value));
    }

    private void EditMaintenance(CarService? item)
    {
        var options = snapshot.Cars.Select(car => new RegistryChoice(car.Id,
            $"{car.RegistrationNumber} · {car.Brand} {car.Model}")).ToList();
        var car = RecordEditor.Choices(options, item?.CarId, nameof(RegistryChoice.Label), nameof(RegistryChoice.Id));
        var service = RecordEditor.Choices(snapshot.Services, item?.ServiceId, nameof(Service.Name), nameof(Service.Id));
        var date = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy", Value = item?.DateOfService ?? DateTime.Today };
        var mileage = new NumericUpDown { Minimum = 0, Maximum = int.MaxValue, ThousandsSeparator = true, Value = item?.Mileage ?? 0 };
        using var editor = new RecordEditor(item is null ? "Lisa hoolduskirje" : "Muuda hoolduskirjet",
            ("Auto", car), ("Teenus", service), ("Hoolduse kuupäev", date), ("Läbisõit (km)", mileage));
        Edit(editor, () => registry.SaveMaintenance(item is null ? null : MaintenanceKey.From(item),
            RecordEditor.SelectedId(car, "Vali auto."), RecordEditor.SelectedId(service, "Vali teenus."),
            date.Value, (int)mileage.Value));
    }

    private void Edit(RecordEditor editor, Action save)
    {
        editor.SaveRequested += () =>
        {
            if (TryDatabaseAction(save, editor.ShowError))
                editor.DialogResult = DialogResult.OK;
        };
        if (editor.ShowDialog(this) == DialogResult.OK)
            Reload("Kirje salvestati.", afterWrite: true);
    }

    private void DeleteOwner(OwnerRecord item) => Delete(
        $"Kas kustutada omanik {item.FullName}? Koos omanikuga kustutatakse tema autod ja nende hooldusajalugu.",
        () => registry.DeleteOwner(item.Id));

    private void DeleteCar(Car item) => Delete(
        $"Kas kustutada auto {item.RegistrationNumber} koos hooldusajalooga?",
        () => registry.DeleteCar(item.Id));

    private void DeleteService(Service item) => Delete(
        $"Kas kustutada teenus {item.Name}?",
        () => registry.DeleteService(item.Id));

    private void DeleteMaintenance(CarService item) => Delete(
        $"Kas kustutada hoolduskirje {item.Car.RegistrationNumber} · {item.Service.Name} · {item.DateOfService:dd.MM.yyyy}?",
        () => registry.DeleteMaintenance(MaintenanceKey.From(item)));

    private void Delete(string prompt, Action delete)
    {
        if (MessageBox.Show(this, prompt, "Kinnita kustutamine", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        if (TryDatabaseAction(delete, message => SetStatus(message, isError: true)))
            Reload("Kirje kustutati.", afterWrite: true);
    }

    private void Reload(string success, bool afterWrite = false)
    {
        if (TryDatabaseAction(() => snapshot = registry.Read(), message =>
                SetStatus(afterWrite ? $"{success} {message}" : message, isError: true)))
        {
            BindSnapshot();
            SetStatus(success);
        }
    }

    private static bool TryDatabaseAction(Action action, Action<string> showError)
    {
        try
        {
            action();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            showError("Kirjet muudeti teises aknas. Värskenda andmeid ja proovi uuesti.");
        }
        catch (DbUpdateException)
        {
            showError("Muudatust ei saanud salvestada. Kontrolli seotud andmeid ja proovi uuesti.");
        }
        catch (DbException)
        {
            showError("Andmebaas pole saadaval. Kontrolli LocalDB ühendust.");
        }
        catch (ArgumentException ex)
        {
            showError(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            showError(ex.Message);
        }
        return false;
    }

    private void SetStatus(string text, bool isError = false)
    {
        status.Text = text;
        status.ForeColor = isError ? WorkshopUi.Danger : WorkshopUi.Muted;
    }

    private sealed record RegistryChoice(int Id, string Label);

    private sealed record CarRow(Car Car)
    {
        public string RegistrationNumber => Car.RegistrationNumber;
        public string Brand => Car.Brand;
        public string Model => Car.Model;
        public string Owner => Car.Owner.FullName;
    }

    private sealed record MaintenanceRow(CarService Entry)
    {
        public DateTime Date => Entry.DateOfService;
        public string RegistrationNumber => Entry.Car.RegistrationNumber;
        public string Car => $"{Entry.Car.Brand} {Entry.Car.Model}";
        public string Service => Entry.Service.Name;
        public int Mileage => Entry.Mileage;
    }
}
