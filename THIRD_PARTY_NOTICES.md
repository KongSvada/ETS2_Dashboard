# Tredjepartskode

ETS2_Dashboard bruker følgende åpen kildekode. Lisensene ligger ved siden av koden.

| Komponent | Mappe | Lisens |
|---|---|---|
| scs-sdk-plugin (RenCloud) – telemetri-plugin og C#-klient | `plugin/`, `src/SCSSdkClient/` | MIT |
| SCS SDK (SCS Software) | `plugin/scs_sdk/` | MIT-lignende (se `sdk_license.txt`) |
| ts-map (Dario Wouters) – leser kartdata fra spillfilene | `src/TsMap/` | MIT (endret: tegning fjernet, JSON byttet til System.Text.Json, firmapunkter eksponert) |
| libdeflate (Eric Biggers) | `src/TsMap/native/libdeflate.dll` | MIT |
| qrcode-generator (Kazuhiko Arase) | `web/vendor/qrcode.js` | MIT |
| FarmingSimulatorTelemetry (Marciel Grützmann) – oppbygningen av FS25-moden (data ut via named pipe) er laget etter denne | `fs25mod/` | MIT (ingen kode er kopiert) |

Euro Truck Simulator 2 og American Truck Simulator er varemerker for SCS Software. Farming Simulator er et varemerke for GIANTS Software. Prosjektet er ikke tilknyttet SCS Software eller GIANTS Software.

## Skrifter
Barlow, Barlow Condensed, Inter, Arimo og VT323 (via Fontsource) ligger i `web/fonts/` under SIL Open Font License 1.1. Lisensene ligger ved siden av filene.
