# ETS2_Dashboard – bruksanvisning

*[English version](UserGuide.md)*

Gjør et nettbrett eller en mobil om til knappepanel, instrumentpanel, kart og PC-kontroll for **Euro Truck Simulator 2**, **American Truck Simulator** og **Farming Simulator 25**.

## 1. Installer på PC-en
1. Last ned **ETS2_Dashboard_x.y.z_Setup.exe** fra <https://github.com/kongsvada/ETS2_Dashboard/releases>.
2. Dobbeltklikk på filen. Windows viser nok en blå boks: «Windows beskyttet PC-en». Det er normalt for små programmer som dette (se [Hvorfor kommer det advarsler?](#hvorfor-kommer-det-advarsler) nederst). Trykk **Mer info → Kjør likevel**, og følg veiviseren.
3. Programmet legger seg som et lite lastebil-ikon nede ved klokka, og kontrollpanelet åpner seg i nettleseren.

Programmet oppdaterer seg selv fra GitHub når det kommer en ny versjon.

## 2. Koble til nettbrett eller mobil (én gang)
Enheten må være på **samme Wi-Fi** som PC-en. Skann QR-koden i kontrollpanelet med kameraet på enheten.

**Android (nettbrett eller mobil)**
1. Trykk **Last ned appen**, og åpne filen når den er lastet ned.
2. Første gang sier Android at den ikke kan installere apper fra denne kilden. Trykk **Innstillinger**, slå på **Tillat fra denne kilden**, og gå tilbake.
3. Trykk **Installer**. Advarer Play Protect, trykk **Installer likevel** (den kan ligge under **Flere detaljer**).
4. Trykk **Åpne appen** og gi enheten et navn, for eksempel «Førerhus».

**iPad og iPhone**
1. Trykk **Åpne app-siden**. Appen åpner seg i Safari.
2. Trykk **Del** (firkanten med pil opp) → **Legg til på Hjem-skjerm**.
3. Åpne ETS2_Dashboard fra Hjem-skjermen, skriv inn den sekssifrede koden fra kontrollpanelet og gi enheten et navn.
4. Låser skjermen seg mens du spiller: **Innstillinger → Skjerm og lysstyrke → Autolås → Aldri**.

Etterpå kobler enheten seg til av seg selv. Ny enhet senere: høyreklikk ikonet ved klokka → **Par nytt nettbrett eller mobil**.

Appen ser selv om den kjører på et nettbrett eller en mobil. På mobil får du større knapper og fanene nederst (stående) eller til venstre (liggende).

## 3. Sidene
| Side | Hva den gjør |
|---|---|
| **Knapper** | Lys, blinklys, horn, motorbrems, cruise, kamera og mer. Knappen lyser når funksjonen er på. |
| **Instrumenter** | Speedometer, turtall, gir og målere. Stilen velges etter kjøretøyet – trykk **Stil** for å bytte. |
| **PC** | Mikrofon, volum, lydkilde, Spotify, Discord, skjermbilde og status for disk, GPU og ping. |
| **Media** | Kart med neste sving, ankomsttid og Spotify. Knip med to fingre for å zoome, dobbelttrykk for å nullstille. |
| **Oppsett** | Profiler, navn, språk, startside, karriere og hjelp. |

Varsler dukker opp av seg selv: bot, fartskamera, lite drivstoff, hvile, skade på lasten og bomstasjoner.

**Språk:** Appen følger språket på enheten. Bytt under **Oppsett → Nettbrett → Språk** (Automatisk, Norsk eller English). Kontrollpanelet på PC-en har sitt eget valg under **Innstillinger**.

## 4. Når knappene trykker feil tast
Har du endret taster i spillet, må knappene få de samme tastene.

- **Hent fra spillet:** **Oppsett → Rediger knapper → Hent tastene fra spillet** (på mobil: **Mer → Rediger** ved profilen). Programmet leser tastene du har satt i spillet og oppdaterer knappene. Det samme finnes i kontrollpanelet på PC-en under **Tastene**.
- **Sett én tast selv:** I **Rediger knapper**, trykk **Trykk på PC** ved knappen, og trykk tasten (eller tastekombinasjonen) på PC-tastaturet. Da slipper du å lete etter tasten på skjermtastaturet.

Tips: Har du endret taster mens spillet kjører, er det tryggest å gå til hovedmenyen eller avslutte spillet før du henter dem, så er de lagret.

## 5. Farming Simulator 25
1. Moden **FS25_ETS2Dashboard** installeres av seg selv når programmet finner spillet. Ellers: høyreklikk ikonet ved klokka → **Installer FS25-moden**.
2. Når du starter eller laster et lagret spill i FS25: hak av **ETS2_Dashboard** i modlisten.
3. Flerspiller: den som er vert (eller serveren) må ha moden aktivert i spillet. De som blir med, får den lastet ned automatisk.
4. Velg profilen **Gården** på nettbrettet. Den har knapper for lys, arbeidslys, redskap, hjelper (AI), cruise og mer, og instrumentstilen **Traktor** viser fart, turtall, drivstoff og redskapene dine.

## 6. Hvis det ikke virker
- Står lastebil-ikonet nede ved klokka? Hvis ikke: start **ETS2_Dashboard** fra Start-menyen.
- Er enheten på samme Wi-Fi? Står Windows-nettverket som **Privat**?
- Trykk **Oppsett → Hjelp → Koble til på nytt**.
- Ingen data fra ETS2/ATS? Lukk spillet, høyreklikk ikonet → **Installer telemetri-plugin på nytt**, og start spillet igjen. Trykk OK på meldingen om «SDK» som spillet viser ved oppstart.
- Ingen data fra FS25? Sjekk at **ETS2_Dashboard** er avhaket i modlisten for det lagrede spillet.
- **Bytt lydkilde** havner på feil utgang, eller du hører ingenting? Åpne kontrollpanelet på PC-en → **Lydutganger** og hak av bare de utgangene du vil bytte mellom, for eksempel hodetelefoner og høyttalere. Virtuelle enheter fra programmer som Voicemod er tatt bort som standard. Noen spill bruker den gamle utgangen til de startes på nytt.
- Første gang du kjører med et oppdrag leser programmet kartet fra spillet. Det tar noen minutter før svingvarslene kommer.
- Fortsatt trøbbel? Programmet skriver en logg i `%APPDATA%\ETS2_Dashboard\logs`. Legg den ved når du melder fra på <https://github.com/kongsvada/ETS2_Dashboard/issues>.

## Minstekrav
- **PC:** Windows 10 eller 11 (64-bit) og minst ett av spillene: Euro Truck Simulator 2, American Truck Simulator eller Farming Simulator 25. 4 GB ledig minne første gang kartet leses.
- **Enhet:** Android 8 eller nyere (nettbrett eller mobil), eller iPad/iPhone med Safari. Andre enheter virker i nettleseren.
- **Nettverk:** PC og enhet på samme hjemmenett.
- **Valgfritt:** Nvidia-skjermkort (GPU-status), Spotify for PC, Discord (sett de samme hurtigtastene i Discord som i kontrollpanelet).

## Hvorfor kommer det advarsler?
Store firma kjøper et sertifikat som viser hvem som har laget programmet. ETS2_Dashboard er et gratis hobbyprosjekt og har ikke det. Derfor kan ikke Windows og Android sjekke hvem som har laget filene, og de advarer for sikkerhets skyld:
- **Windows** sier «Windows beskyttet PC-en» og «Ukjent utgiver». Trykk **Mer info → Kjør likevel**.
- **Android** advarer fordi appen ikke kommer fra Google Play. Slå på **Tillat fra denne kilden**, og trykk **Installer likevel** hvis Play Protect spør.

Advarselen betyr ikke at noe er galt med programmet. Men siden ingen signatur viser hvem som har laget filen, er det viktig hvor du henter den:
- Hent installasjonsfilen **bare** fra <https://github.com/kongsvada/ETS2_Dashboard/releases>.
- Hent Android-appen fra **din egen PC** via QR-koden i kontrollpanelet.
- Ikke installer filer som andre sender deg eller legger ut andre steder. Noen kan ha endret dem.

## Ansvarsfraskrivelse
- ETS2_Dashboard er et gratis hobbyprosjekt med åpen kildekode (MIT-lisens). Det leveres «som det er», uten noen garanti, og du bruker det på eget ansvar.
- Prosjektet er ikke tilknyttet eller godkjent av SCS Software eller GIANTS Software. Spillnavn og varemerker tilhører sine eiere.
- Programmet installerer en telemetri-plugin i ETS2/ATS og en mod i Farming Simulator 25. De leser bare verdier fra spillet. Som for alle moder noterer FS25 i det lagrede spillet at moden er i bruk. Plugin og mod fjernes når du avinstallerer programmet.
- Knappene sender vanlige tastetrykk til PC-en, på samme måte som et tastatur. Følg reglene på servere og i fellesskap du spiller i.
- Alt foregår på hjemmenettet ditt. Programmet sender ingen opplysninger om deg eller spillingen din ut av huset. Det kontakter bare GitHub for å se etter oppdateringer (kan slås av i kontrollpanelet), og pinger adressen du har valgt for ping-målingen.
- Påminnelsene om spilletid er en hjelp, ikke en sperre.
