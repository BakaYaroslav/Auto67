using System.Net.Mail;
using Auto67.Mail;

namespace Auto67.Forms;

internal static class MailSettingsDialog
{
    internal static void Show(Form parent)
    {
        var previous = SmtpSettings.Read();
        var host = RecordEditor.TextField(253, previous?.Host);
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = previous?.Port ?? 587 };
        var user = RecordEditor.TextField(254, previous?.User);
        var sender = RecordEditor.TextField(254, previous?.Sender);
        var password = RecordEditor.TextField(512, null);
        password.UseSystemPasswordChar = true;
        using var editor = new RecordEditor("Broneeringute e-post", ("SMTP server (STARTTLS)", host),
            ("Port", port), ("Kasutajanimi", user), ("Saatja e-post", sender),
            (previous is null ? "Rakenduseparool" : "Uus parool (tühi säilitab senise)", password));
        editor.SaveRequested += () =>
        {
            var server = host.Text.Trim();
            var username = user.Text.Trim();
            if (Uri.CheckHostName(server) == UriHostNameType.Unknown || username.Length == 0 ||
                !MailAddress.TryCreate(sender.Text.Trim(), out var address) || address.Address != sender.Text.Trim())
            {
                editor.ShowError("Kontrolli serveri nime, kasutajanime ja saatja aadressi.");
                return;
            }
            var secret = password.Text;
            if (secret.Length == 0 && previous?.Host == server && previous.User == username && previous.Port == (int)port.Value)
                secret = previous.Password;
            if (secret.Length == 0)
            {
                editor.ShowError("Sisesta selle serveri rakenduseparool.");
                return;
            }
            try { new SmtpSettings(server, (int)port.Value, username, address.Address, secret).Save(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
            {
                editor.ShowError("Seadete turvaline salvestamine ebaõnnestus.");
                return;
            }
            editor.DialogResult = DialogResult.OK;
        };
        editor.ShowDialog(parent);
    }
}
