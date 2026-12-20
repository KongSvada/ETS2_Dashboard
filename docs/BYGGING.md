# Bygging og nye versjoner

Alt bygges automatisk av GitHub Actions (`.github/workflows/release.yml`). Du trenger ikke installere utviklingsverktøy.

## Første gang: signeringsnøkkel for Android-appen
Appen må signeres med **samme nøkkel hver gang**, ellers kan ikke nettbrettene oppdatere den.

1. Bruk filen `HEMMELIG_Android-signering.txt` du fikk sammen med koden (eller lag en ny med `tools/lag-android-nokkel.sh`).
2. Gå til GitHub → repoet → **Settings → Secrets and variables → Actions → New repository secret**.
3. Legg inn de fire verdiene: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`.

## Lage en ny versjon
1. Skriv hva som er nytt øverst i `CHANGELOG.md` (overskrift `## [1.0.1] – dato`). Det vises som «Hva er nytt» på nettbrettene.
2. Lag en tag og send den til GitHub:
   ```
   git tag v1.0.1
   git push origin v1.0.1
   ```
3. Etter ca. 10 minutter ligger `ETS2_Dashboard_1.0.1_Setup.exe` under **Releases**. PC-ene oppdaterer seg selv, og nettbrettene får ny versjon automatisk.

Hver push til `main` lager også en testbygging (last ned under **Actions**), uten å lage en release.

## Mappestruktur
| Mappe | Innhold |
|---|---|
| `src/ETS2Dashboard` | PC-programmet (.NET 8): webserver, telemetri, tastetrykk, PC-kontroll, navigasjon, oppdatering |
| `src/SCSSdkClient` | Leser telemetrien fra spillet (RenCloud, MIT) |
| `src/TsMap` | Leser kartet fra spillfilene for svingvarsler (ts-map, MIT) |
| `plugin` | Telemetri-pluginen som legges i spillet (C++, bygges med CMake) |
| `web` | Nettbrett-appen (HTML/JS) og kontrollpanelet på PC-en |
| `android` | Android-appen (Java) som viser nettbrett-appen i fullskjerm |
| `installer` | Inno Setup-skriptet som lager installasjonsfilen |
| `design` | Designskissene sidene er laget fra |
| `tools` | `build_templates.py` (design → sider), `build_phone.py` (mobilsider) og nøkkelskript |
| `fs25mod` | Moden til Farming Simulator 25 (Lua). Programmet pakker den som zip i spillets modmappe |

## Endre en side
Sidene i `web/pages` lages fra designfilene i `design/` med `python3 tools/build_templates.py` (unntak: `style-traktor.html` er skrevet direkte). Mobilsidene i `web/pages-phone` lages med `python3 tools/build_phone.py`. Verdiene fylles inn av `web/js/pages.js`. Engelsk tekst ligger i `web/js/lang-en.js`: sidene skrives på norsk, og appen bytter teksten når enheten bruker engelsk.

## Teste lokalt (valgfritt)
Med .NET 8 SDK: `dotnet run --project src/ETS2Dashboard` og åpne `http://localhost:8787/admin/`. Uten spillet vises demodata.
