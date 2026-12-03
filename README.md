# Autod ja Omanikud

Autoteeninduse WinFormsi halduspaneel omanike, autode, teenuste ja hooldusajaloo jaoks.

## Käivitamine Visual Studios

1. Kasuta Windowsis Visual Studiot, mis toetab .NET 10 SDK-d. Paigalda **.NET desktop development** ja **SQL Server Express LocalDB**.
2. Ava `Auto67.slnx` hoidla juurkaustas ja määra käivitusprojektiks `Auto67`.
3. Käivita F5-ga. EF Core rakendab migratsioonid käivitamisel ja loob LocalDB andmebaasi `AutodJaOmanikud` kasutaja vaikimisi instantsis `(localdb)\MSSQLLocalDB`.

Package Manager Console'is saab sama migratsiooni käsitsi rakendada:

```powershell
Update-Database -Project Auto67.Data -StartupProject Auto67.Data
```

`InitialExtendedSchema` on juba projektis. Mudeli muutmisel loo uus migratsioon:

```powershell
Add-Migration MigratsiooniNimi -Project Auto67.Data -StartupProject Auto67.Data -OutputDir Data/Migrations
Update-Database -Project Auto67.Data -StartupProject Auto67.Data
```

Andmebaasi skeemi uuendab `Update-Database`. Kirjete lisamisel, muutmisel ja kustutamisel kutsub rakendus EF Core'i `SaveChanges()` ning laadib tabelid uuesti.

## Kontod ja halduspaneel

- Esimesel käivitusel vali avalehel **Loo administraator**. Loo oma parool ja rakendus avab halduspaneeli. Järgmisel korral vali **Ava halduspaneel** ning logi administraatori e-posti ja parooliga sisse.
- **Registreeru** loob kliendikonto ja vastava omaniku kirje. Lisa halduspaneelis auto selle omaniku alla, et klient näeks auto hooldusajalugu. Olemasoleva auto saab siduda uue omanikuga auto muutmise vormil.
- Hinnakiri on nähtav ka sisselogimata. Klient näeb ainult oma autode hooldusajalugu. Rakendus salvestab parooli asemel räsi ja juhusliku soola.

## Registrid

- **Omanikud** ja **Autod** võimaldavad kirjeid lisada, muuta ja kustutada. Auto lisamisel tuleb valida omanik. Registreerimisnumber on unikaalne.
- **Hooldus ja Teenused** kuvab teenuste hinnakirja ja hooldusajaloo. Hoolduskirje liitvõti koosneb autost, teenusest ja kuupäevast. Sama teenust saab samale autole registreerida eri kuupäevadel.
- Omaniku või auto kustutamisel kinnita seotud hooldusajaloo kustutamine. Kasutusel oleva teenuse saab kustutada pärast selle hoolduskirjete eemaldamist või muutmist.

## Kontroll

WinFormsi projekt ehitatakse ka Linuxis, kuid LocalDB ja kasutajaliides töötavad Windowsis.

```sh
dotnet build Auto67.slnx
dotnet run --project Tests/Autod.StorageChecks
```

Andmekihi kontroll kasutab mälus töötavat SQLite'i ja kontrollib CRUD-i, seoseid, liitvõtme muutmist, kustutamise reegleid, kontode loomist ning klientide hooldusajaloo eraldatust.
