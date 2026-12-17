# Status Projektu: nOpenRA (Port Android)
Data aktualizacji: 2026-12-17

## 1. Wydanie v1.0.11 (Release 12) – Zatwierdzanie i anulowanie umieszczania budynku na ekranie dotykowym

Przygotowano wersję **v1.0.11** (versionCode: **12**):

- **Dwuetapowe wyznaczanie i zatwierdzanie miejsca budowy (`PlaceBuildingOrderGenerator`)**:
  - Na Androidzie wybrana pozycja podglądu budynku pamiętana jest we współrzędnych świata (domyślnie środek ekranu) i nie przesuwa się przy kliknięciu przycisków UI.
  - Dotknięcie lub przeciągnięcie po mapie ustawia podgląd bez natychmiastowego zamykania trybu na błędnym terenie, a `TryConfirmPlacement()` stawia budynek po zatwierdzeniu.
- **Stały panel sterowania kolejką budowy z przyciskiem `✓` (`ProductionPaletteWidget`)**:
  - Panel kolejki budowy nie znika po wejściu w tryb umieszczania budynku (`READY`) i wyświetla na górze przycisk zatwierdzenia miejsca budowy (`✓`, podświetlany na zielono na poprawnym terenie).
  - Przycisk `X` na dole panelu anuluje tryb umieszczania budynku, a `-1` i `⊘` pozwalają w każdej chwili anulować budowę gotowego budynku ze zwrotem kosztów.
  - Zablokowano pauzę (`||`) dla budynków już ukończonych.
- **Odblokowanie lewego przycisku `X` i dopracowanie analizatorów (`CommandBarLogic`, `WorldInteractionControllerWidget`, `ExceptionHandler`)**:
  - Przycisk `X` (`DESELECT`) na lewym pasku pozostaje aktywny poza `UnitOrderGenerator`, umożliwiając anulowanie trybów stawiania/celowania.
  - Ukryto pierścień zaznaczania obszarowego poza `UnitOrderGenerator` i poprawiono `CA1830` w `ExceptionHandler`.
- **Weryfikacja**:
  - `dotnet build OpenRA.slnx -c Debug -warnaserror` oraz `.\make.cmd check`: 0 błędów i 0 ostrzeżeń.
  - `.\make.cmd tests`: 512 zaliczonych, 0 niepowodzeń (2 pominięte).
  - Test na fizycznym telefonie (`99fmkrk7bukvmnqw` / Xiaomi 11T).

---

## 2. Publikacja GitHub & Google Play

- **Repozytorium / gałąź:** `https://github.com/nurbsn/OpenRA.Android.git` (`main`), tag `v1.0.11`.
- **Google Play Console:** `versionCode = 12` (`1.0.11`), ścieżki `internal` i `production`.
