using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;
using Auto67.Models;

namespace Auto67.Mail;

internal sealed record SmtpSettings(string Host, int Port, string User, string Sender, string Password)
{
    private static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Auto67", "smtp.dpapi");

    internal static SmtpSettings? Read()
    {
        if (!File.Exists(FilePath))
            return null;
        var bytes = ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser);
        try { return JsonSerializer.Deserialize<SmtpSettings>(bytes) ?? throw new InvalidDataException(); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    internal void Save()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(this);
        byte[] encrypted;
        try { encrypted = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var temporary = FilePath + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(temporary, encrypted);
            File.Move(temporary, FilePath, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public override string ToString() => Host;

    internal async Task Send(BookingMail job, CancellationToken cancellation)
    {
        var booking = job.Booking;
        var status = job.Status switch
        {
            BookingStatus.Ootel => "Taotlus ootab töökoja kinnitust.",
            BookingStatus.Kinnitatud => "Töökoda kinnitas broneeringu.",
            _ => "Töökoda lükkas taotluse tagasi."
        };
        await SendMessage(booking.Account.Email, $"Auto67 · Broneering nr {booking.Id} · {job.Status}",
            $"{status}\n\nTeenus: {booking.ServiceName}\nAuto: {booking.RegistrationNumber}\nKuupäev: {booking.RequestedDate:dd.MM.yyyy}\nHind: {booking.Price:F2} €", cancellation);
    }

    internal Task SendTest(CancellationToken cancellation) =>
        SendMessage(Sender, "Auto67 · Proovikiri", "See on Auto67 SMTP seadete proovikiri.", cancellation);

    internal static string DeliveryError(Exception error)
    {
        if (error is OperationCanceledException)
            return "SMTP server ei vastanud 30 sekundi jooksul.";
        if (error is SmtpException smtp)
        {
            for (Exception? cause = smtp; cause != null; cause = cause.InnerException)
            {
                if (cause is System.Net.Sockets.SocketException)
                    return "Ühendus SMTP serveriga ebaõnnestus. Kontrolli serverit ja porti.";
                if (cause is System.Security.Authentication.AuthenticationException)
                    return "TLS-ühenduse loomine ebaõnnestus. Kontrolli sertifikaati ja STARTTLS porti.";
            }
            return smtp.StatusCode == SmtpStatusCode.GeneralFailure
                ? "SMTP-saatmine ebaõnnestus. Kontrolli STARTTLS tuge, kontot ja rakenduseparooli."
                : $"SMTP vastus {(int)smtp.StatusCode}. Kontrolli saatja õigusi, aadresse ja autentimist.";
        }
        return "Kirja saatmine ebaõnnestus. Kontrolli ühendust ja e-posti seadeid.";
    }

    private async Task SendMessage(string recipient, string subject, string body, CancellationToken cancellation)
    {
        using var message = new MailMessage(Sender, recipient)
        {
            Subject = subject,
            Body = body,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8
        };
        using var smtp = new SmtpClient(Host, Port)
        {
            EnableSsl = true, UseDefaultCredentials = false, Credentials = new NetworkCredential(User, Password),
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        await smtp.SendMailAsync(message, cancellation);
    }
}
