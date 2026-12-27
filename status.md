# Status Projektu: nOpenRA (Port Android)
Data aktualizacji: 2026-12-27

## 1. Wydanie v1.0.13 (Release 14) – Kampanie Polanie, mapa prowincji i odświeżone `polanie.oramod`

Przygotowano wersję **v1.0.13** (versionCode: **14**) po zakończeniu wydania **v1.0.12** (zdalne repozytorium modów z 13 modami, przycisk usuwania modów, odchudzona paczka startowa tylko z `ra`, 4 nowe języki z obsługą CJK, większy zoom, pionowe menu akcji, `news.yaml` na GitHubie oraz poprawki z upstreamu `OpenRA/OpenRA`):

- **Interaktywna przeglądarka kampanii i mapa prowincji dla moda Polanie**:
  - Dodano `PolanieCampaignMapWidget` oraz `PolanieMissionBrowserLogic` obsługujące 3 kampanie (*Powrót Mirka*, *K. Fornalski*, *Zjednoczenie Słowian*) z mapą 25 prowincji i podpowiedziami plemion.
  - Rozszerzono `ResourceBarWidget` o obsługę `FillWithUsed` i `CustomFillColor` dla pionowego paska mleka w modzie Polanie.
  - Wyczyszczono wszystkie 5 ostrzeżeń analizatorów Roslynator/IDE w kodzie Polanie i zweryfikowano build `make.cmd check` z zerową liczbą błędów i ostrzeżeń.
- **Odświeżona paczka `polanie.oramod`**:
  - Zaktualizowano paczkę z 9 nowymi plikami (m.in. `chrome/missionbrowser.yaml`, nowe rekwizyty mapowe) i 169 zaktualizowanymi plikami kampanii, map, grafik UI i lokalizacji oraz zaktualizowano wpis w `mod-repository.json` i `ModManagerLogic`.
- **Weryfikacja**:
  - `.\make.cmd check` (Release/Debug `-warnaserror`) oraz `.\make.cmd tests`.
  - `.\make.cmd test` + `--check-yaml` dla `ra`, `cnc`, `d2k`, `ts` i `polanie`.
  - Podpisany build produkcyjny `.aab` + `.apk` (`versionCode: 14`, `1.0.13`).

---

## 2. Publikacja GitHub & Google Play

- **Repozytorium / gałąź:** `https://github.com/nurbsn/OpenRA.Android.git` (`main`), tag `v1.0.13` (bez commitowania lokalnych katalogów roboczych `tools/` i `polanie.cmd` oraz ignorowanego `mods/polanie/`).
- **Google Play Console:** `versionCode = 14` (`1.0.13`), ścieżki `internal` i `production`.
