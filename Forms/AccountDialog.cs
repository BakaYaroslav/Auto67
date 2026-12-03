using System.Data.Common;
using Auto67.Data;
using Microsoft.EntityFrameworkCore;

namespace Auto67.Forms;

internal enum AccountAction { SignIn, Register, SetUpAdministrator }

internal static class AccountDialog
{
    internal static AccountSession? Show(Form parent, AccountService accounts, AccountAction action, bool adminOnly = false)
    {
        using var email = RecordEditor.TextField(254, null);
        using var password = RecordEditor.TextField(128, null);
        password.UseSystemPasswordChar = true;
        using var name = RecordEditor.TextField(120, null);
        using var phone = RecordEditor.TextField(40, null);
        using var confirmation = RecordEditor.TextField(128, null);
        confirmation.UseSystemPasswordChar = true;

        var title = action switch
        {
            AccountAction.Register => "Loo kliendikonto",
            AccountAction.SetUpAdministrator => "Loo administraatori konto",
            _ => adminOnly ? "Administraatori sisselogimine" : "Logi sisse"
        };

        var fields = new List<(string, Control)>();
        if (action != AccountAction.SignIn)
            fields.Add(("Täisnimi", name));
        fields.Add(("E-post", email));
        if (action == AccountAction.Register)
            fields.Add(("Telefon", phone));
        fields.Add((action == AccountAction.SignIn ? "Parool" : "Parool (vähemalt 10 märki)", password));
        if (action != AccountAction.SignIn)
            fields.Add(("Korda parooli", confirmation));

        using var editor = new RecordEditor(title, fields.ToArray());
        var actionText = action == AccountAction.SignIn ? "Logi sisse" : "Loo konto";
        editor.SetSubmitText(actionText);
        if (action == AccountAction.SignIn && !adminOnly)
            editor.AddAction("Loo kliendikonto", () => editor.DialogResult = DialogResult.Retry);
        AccountSession? session = null;
        editor.SaveRequested += () =>
        {
            if (action != AccountAction.SignIn && password.Text != confirmation.Text)
            {
                editor.ShowError("Paroolid ei ühti.");
                return;
            }

            try
            {
                session = action switch
                {
                    AccountAction.Register => accounts.RegisterCustomer(name.Text, email.Text, phone.Text, password.Text),
                    AccountAction.SetUpAdministrator => accounts.CreateAdministrator(name.Text, email.Text, password.Text),
                    _ => accounts.SignIn(email.Text, password.Text)
                };
                if (session is null)
                {
                    editor.ShowError("E-posti aadress või parool on vale.");
                }
                else if (adminOnly && !session.IsAdministrator)
                {
                    editor.ShowError("Selle konto kaudu halduspaneeli ei pääse.");
                }
                else
                {
                    editor.DialogResult = DialogResult.OK;
                }
            }
            catch (DbUpdateException)
            {
                editor.ShowError("Kontot ei saanud salvestada. Kontrolli, kas konto on juba loodud.");
            }
            catch (DbException)
            {
                editor.ShowError("Andmebaas pole saadaval. Proovi mõne hetke pärast uuesti.");
            }
            catch (ArgumentException ex)
            {
                editor.ShowError(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                editor.ShowError(ex.Message);
            }
        };
        return editor.ShowDialog(parent) switch
        {
            DialogResult.OK => session,
            DialogResult.Retry => Show(parent, accounts, AccountAction.Register),
            _ => null
        };
    }
}
