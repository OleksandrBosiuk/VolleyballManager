# VolleyballManager

C# + WPF töölauarakendus võrkpalliklubi **administraatorile** (treenerile või turniiri korraldajale).
Mängijad ise rakendust ei kasuta — kõik andmed sisestab ja haldab administraator.

Andmed hoitakse kohalikus **SQLite** andmebaasis (Entity Framework Core), nii et kõik muudatused
säilivad ka pärast rakenduse sulgemist.

> **Projekt on arenduses** — vt „Arendusplaan“ allpool.

## Kellele ja millist probleemi lahendab

Harrastajate võrkpalliklubi treener peab praegu kõike vestlusgrupis ja Excelis:
kes tuleb treeningule, kas mängijaid on piisavalt, kes on vigastatud, millised meeskonnad
on turniirile registreeritud ja kes keda võitis. VolleyballManager koondab selle ühte kohta
ja kontrollib reegleid ise: treening ei lähe üle saali mahutavuse ja turniirile pääsevad ainult
nõuetele vastavad meeskonnad.

## Põhifunktsioonid

**Mängijad**
- mängija lisamine, muutmine ja kustutamine (nimi, sugu, staatus: aktiivne / vigastatud);
- otsing nime või meeskonna järgi.

**Meeskonnad**
- meeskonna loomine ja kustutamine;
- koosseisu koostamine: mängija lisamine meeskonda särginumbriga, eemaldamine;
- vihje, kas meeskond vastab turniiri nõuetele.

**Üritused**
- treeningu või turniiri loomine (pealkiri, aeg, kestus, koht, min/max);
- **treening:** administraator lisab mängijad treeningule; kui kohad on täis, satub mängija ootenimekirja;
  kui mängija treeningult eemaldatakse, tõstetakse esimene ootaja automaatselt osalejaks;
- **turniir:** administraator registreerib meeskonnad ja vajadusel eemaldab need.

**Kalender**
- nädala vaade (esmaspäevast pühapäevani): iga üritus on plokk oma kellaajal, treeningud sinised, turniirid lillad;
- samal ajal toimuvad üritused on kõrvuti, täis üritusel on märge FULL, tänane päev ja praegune kellaaeg on esile tõstetud;
- nädalate vahel liikumine nooltega, nupuga „Today“ või kuupäeva valimisega;
- plokile klõpsates avaneb üritus vahekaardil „Events“.

## Andmed (andmebaasi tabelid)

| Tabel | Väljad |
|---|---|
| Players | Id, Name, Gender, Status, TeamId?, JerseyNumber? |
| Teams | Id, Name |
| Events | Id, Type (Training/Tournament), Title, StartsAt, DurationMinutes, Location, MinParticipants, MaxParticipants |
| Attendances | Id, EventId, PlayerId, State (Going/Waitlist), AddedAt — mängijad treeningul |
| Registrations | Id, EventId, TeamId, RegisteredAt — turniiri registreeringud |

Treeningul tähendab Min/Max mängijate arvu (Max = kohti saalis), turniiril meeskondade arvu.

## Reeglid, mida rakendus kontrollib

1. Mängija nimi ja meeskonna nimi ei tohi olla tühjad; meeskonna nimi on unikaalne.
2. Särginumber on vahemikus 1–99 ja meeskonna sees unikaalne; mängija saab olla ainult ühes meeskonnas.
3. Üritus peab toimuma tulevikus; max ei tohi olla väiksem kui min.
4. Treeningule ei saa lisada vigastatud mängijat ega sama mängijat kaks korda.
5. Kui treening on täis (Max), lisatakse mängija ootenimekirja; vaba koha tekkimisel tõstetakse esimene ootaja osalejaks.
6. Kui mängija märgitakse vigastatuks, eemaldatakse ta tulevastelt treeningutelt.
7. Turniirile registreeritakse ainult meeskondi, kus on vähemalt 6 tervet mängijat, neist vähemalt 2 naist (mix-reegel).
8. Turniiril ei tohi olla rohkem meeskondi kui Max; registreerimine sulgub 24 tundi enne algust.
9. Meeskonda ei saa kustutada, kui see on registreeritud tulevasele turniirile.
10. Ürituse kestus on 15 minutist 12 tunnini ja üritus peab lõppema samal päeval, kui see algab.

## Keeled ja tekstid

Kõik kasutajale näidatavad tekstid (nupud, pealkirjad, veateated) on failides
`VolleyballManager.Core/Resources/Strings.resx` (inglise keel) ja `Strings.et.resx` (eesti keel).
Koodis on ainult võtmed, näiteks `Strings.Button_AddPlayer` või XAML-is `{x:Static res:Strings.Tab_Players}`.

Keele saab valida akna päises (English / Eesti); valik jäetakse meelde
(`%LocalAppData%\VolleyballManager\language.txt`).
Uue keele lisamiseks kopeeri `Strings.resx` nimega `Strings.<kood>.resx` (nt `Strings.ru.resx`),
tõlgi väärtused ja lisa keel loendisse `LanguageSettings.Available`.

## Projekti struktuur

```
VolleyballManager.Core   mudelid, reeglid (Rules/VolleyRules.cs) ja SQLite andmebaas (Data/AppDbContext.cs, Data/SqliteVolleyballService.cs) — ei sõltu WPF-ist
VolleyballManager.Wpf    kasutajaliides (MVVM): Views/*.xaml + ViewModels/*.cs
```

## Käivitamine

Vaja on **.NET 10 SDK** ja Windows (Visual Studio või Rider).

1. Ava `VolleyballManager.slnx`.
2. Määra käivitusprojektiks `VolleyballManager.Wpf`.
3. Käivita (F5). Esimesel korral laadib NuGet alla paketi `Microsoft.EntityFrameworkCore.Sqlite`.

Esimesel käivitamisel luuakse andmebaasifail `%LocalAppData%\VolleyballManager\volleyball.db`
ja täidetakse see demoandmetega (4 meeskonda, 29 mängijat, treening ja turniir).
Järgmistel käivitamistel jätkatakse olemasolevate andmetega.
Tühja andmebaasiga alustamiseks sulge rakendus ja kustuta see fail.

## Arendusplaan

- [x] Mängijad: lisamine, muutmine, kustutamine, otsing
- [x] Meeskonnad ja koosseis (särginumbrid)
- [x] Treeningud: mängijate lisamine ja ootenimekiri
- [x] Turniirid: meeskondade registreerimine reeglitega
- [x] Uus kujundus (MVVM, eraldi vaated, stiilid)
- [x] Kalender: ürituste nädalavaade
- [x] Tekstid ressursifailis, inglise ja eesti keel
- [ ] Turniiri mängukava, tulemused ja turniiritabel
- [x] Kohalik SQLite andmebaas (Entity Framework Core)
- [ ] Testid reeglitele
- [ ] Lõpuviimistlus
