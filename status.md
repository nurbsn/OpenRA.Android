# Status Projektu: nOpenRA (Port Android)
Data aktualizacji: 2026-12-27

## 1. Wydanie v1.0.14 (Release 15) – Naprawa „Wieści z pola bitwy” oraz modów `tdhd`, `ss`, `polanie` i `ts`

Po testach na fizycznym urządzeniu Android (`21081111RG`) naprawiono wszystkie wykryte błędy uruchamiania modów oraz wyświetlania wiadomości:

- **Naprawa „Wieści z pola bitwy” (`news.yaml`)**:
  - Zmieniono format znaczników czasu w `news.yaml` z `HH:mm:ss` na wymagany przez `MiniYaml` i `FieldLoader.ParseDateTime` format `yyyy-MM-dd HH-mm-ss`.
- **Naprawa uruchamiania `Tiberian Dawn HD` (`tdhd`), `Sole Survivor` (`ss`) i `Polanie`**:
  - `tdhd` (`remaster-content/mod.yaml`): usunięto brakującą ścieżkę `^EngineDir|mods/cnc` na rzecz `$tdhd: cnchd` + `cnchd|cnc-base: cnc`, ustawiono `Mod: tdhd` oraz dodano przycisk powrotu (`Back`) do `ra` w `ContentSelectorLogic`.
  - `ss` (`ss-content/mod.yaml`): usunięto zależność od `^EngineDir|mods/cnc-content` i przeniesiono brakujące klucze `modcontent-*` bezpośrednio do `ss-content/fluent/chrome.ftl`.
  - `polanie` (`mods/polanie/mod.yaml`): usunięto zbędny wpis `^EngineDir|mods/cnc: cnc`.
  - Dodano `ts.oramod` (*Tiberian Sun*) do `mod-repository.json` i `ModManagerLogic` oraz usunięto 3 nieaktywne linki 404 (`ca`, `rv`, `sp`).
- **Odporność silnika na przełączanie i błędy modów**:
  - `Game.cs`: przeniesiono zapis `LastActiveMod` po udanej inicjalizacji nieukrytego moda i dodano bezpieczny powrót do `ra` przy błędzie w `SwitchMod`.
  - `ObjectCreator.cs`: dodano wyszukiwanie brakujących `.dll` także w katalogach sąsiednich modów.
  - `Log.cs` & `AndroidGameBridge.cs`: zabezpieczono zapis logów przed wyjątkiem brakującego kanału oraz dodano kanał `exception.log` i reset `LastActiveMod` do `ra` przy awarii startowej.
  - `ModContentPromptLogic.cs`: na Androidzie przycisk anulowania na ekranach pobierania zasobów innych modów wraca do Red Alert zamiast zamykać aplikację.

---

## 2. Publikacja GitHub & Google Play

- **Repozytorium / gałąź:** `https://github.com/nurbsn/OpenRA.Android.git` (`main`), tag `v1.0.14` (paczki `eu.gfmm.nopenra-Signed.apk`, `polanie.oramod`, `tdhd.oramod`, `ss.oramod`, `ts.oramod`).
- **Google Play Console:** `versionCode = 15` (`1.0.14`), ścieżki `internal` i `production`.
