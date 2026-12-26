# Przewodnik kompatybilności modów dla nOpenRA (Android)

Lista zmian wymaganych, aby zewnętrzny mod OpenRA działał poprawnie w **nOpenRA** (`eu.gfmm.nopenra`, silnik `bleed-20261017` / `.NET 10`, Android) oraz mógł zostać dodany do [mod-repository.json](mod-repository.json).

## 1. Wersja silnika i API C#
- **Docelowa wersja silnika:** `bleed-20261017` (kompatybilna także z `playtest-20261026`).
- **Mody z własnym kodem C# (`OpenRA.Mods.*.dll`):**
  - Projekt `.csproj` należy skompilować bezpośrednio przeciwko `nOpenRA` (`-p:EngineRootPath=".../nOpenRA"`).
  - Starsze mody (np. `release-20250330` lub `release-20231010`) wymagają wcześniejszej migracji API:
    - `float2` / `float3` → `System.Numerics.Vector2` / `Vector3` (lub nowe typy OpenRA `bleed`),
    - `[Sync]` → aktualny atrybut / interfejs `ISync` w OpenRA `bleed`,
    - zaktualizowane interfejsy (np. `INotifyHarvesterAction`).
  - **Zależności DLL:** jeśli mod używa zewnętrznych bibliotek NuGet/DLL (np. `SmartIrc4net.dll` w `OpenHV`), należy dołączyć je do katalogu moda razem z `OpenRA.Mods.*.dll`.
  - Silnik ładuje biblioteki z katalogu pobranego moda automatycznie (`ObjectCreator.cs`, fallback na `Assembly.LoadFrom` na Androidzie).

## 2. Struktura paczki `.oramod` / `.zip`
- Archiwum **musi używać separatorów ścieżek POSIX (`/`)** (nie Windowsowych `\`, które psują rozpakowywanie na Androidzie — do pakowania używaj np. Pythona `zipfile`).
- Zalecany układ wewnątrz archiwum:
  ```text
  <mod_id>/
    mod.yaml
    OpenRA.Mods.<Mod>.dll          (jeśli mod ma własny kod C#)
    <zależności>.dll               (opcjonalnie, np. SmartIrc4net.dll)
    rules/, sequences/, chrome/, maps/, bits/, ...
  ```
- Wartość `{DEV_VERSION}` w `mod.yaml` (pola `Version:` oraz `MapFolders:`) należy zastąpić konkretnym numerem wersji (np. `20261026`).
- **Unikalne ID:** jeśli mod nadpisuje ID wbudowanego/innego moda (np. `OpenRA/TiberianDawnHD` ma domyślnie `MOD_ID="cnc"`), należy nadać mu unikalny katalog i identyfikator (np. `tdhd`).

## 3. Przycisk **Mody** (powrót do Menedżera Modów)
- Własne `mainmenu.yaml` / `main-menu.yaml` moda musi zawierać:
  ```yaml
  Button@MODS_BUTTON:
      X: PARENT_WIDTH / 2 - WIDTH / 2
      Y: ...
      Width: 140
      Height: 30
      Text: button-mods-title
      Font: Bold
  ```
- W `mod.yaml` → `ChromeLayout:` należy dołączyć:
  ```yaml
  common|chrome/mod-manager.yaml
  ```
- Jeśli mod używa własnej klasy menu głównego (`CustomMainMenuLogic` dziedziczącej z `ChromeLogic`, a nie z `MainMenuLogic`), należy w niej podpiąć `MODS_BUTTON`:
  ```csharp
  var modsButton = mainMenu.GetOrNull<ButtonWidget>("MODS_BUTTON");
  if (modsButton != null)
  {
      modsButton.OnClick = () =>
      {
          SwitchMenu(MenuType.None);
          Game.OpenWindow("MOD_MANAGER_PANEL", new WidgetArgs
          {
              { "onExit", () => SwitchMenu(MenuType.Main) }
          });
      };
  }
  ```

## 4. Ustawienia i zakładka języków
- W `mod.yaml` → `ChromeLayout:` należy używać wspólnych paneli z `common` oraz dodać zakładkę wyboru języka:
  ```yaml
  common|chrome/settings.yaml
  common|chrome/settings-display.yaml
  common|chrome/settings-audio.yaml
  common|chrome/settings-input.yaml
  common|chrome/settings-hotkeys.yaml
  common|chrome/settings-gameplay.yaml
  common|chrome/settings-advanced.yaml
  common|chrome/settings-language.yaml
  ```
- Jeśli mod posiada własny `chrome/settings.yaml` (np. `OpenSA` z panelem `ACCESSIBILITY_PANEL`), należy w nim dopisać:
  ```yaml
  LANGUAGE_PANEL: button-panel-language
  ```

## 5. Pionowe menu szybkich akcji (dotykowe `COMMAND_BAR` i `STANCE_BAR`)
- Na ekranach dotykowych domyślny poziomy pasek na dole jest niewygodny i koliduje z kciukami. W `chrome/ingame-player.yaml` należy:
  1. Ukryć `Image@COMMAND_BAR_BACKGROUND:` (`Visible: False`).
  2. Ustawić `Container@COMMAND_BAR:` pionowo przy lewej krawędzi: `X: 6`, `Y: 28`, `Width: 42`.
  3. Ustawić przyciski akcji (`ATTACK_MOVE`, `FORCE_MOVE`, `FORCE_ATTACK`, `GUARD`, `DEPLOY`, `SCATTER`, `STOP`, `QUEUE_ORDERS`) o rozmiarze `42x30` w odstępach co `31px` (`Y: 0, 31, 62, ...`, ikona `X: 9, Y: 3`).
  4. Dodać przyciski dotykowe `SELECT_ALL`, `DESELECT` (`TextColor: FFFF00`) oraz grupy `GROUP_1` .. `GROUP_5` (również `42x30` co `31px`).
  5. Ustawić `Container@STANCE_BAR:` pionowo bezpośrednio pod `COMMAND_BAR` (`X: 6`, `Y: 28 + CB_HEIGHT + 8`, `Width: 42`, `Height: 124`, ikony `X: 13, Y: 7`).

## 6. Zasoby i tryb offline (Google Play)
- Mody do pobrania nie powinny wymagać `MANAGE_EXTERNAL_STORAGE`.
- Preferowane są mody z `DefaultFileSystem` i otwartymi zasobami (jak `OpenSA`, `OpenHV`), które uruchamiają się od razu po pobraniu bez ekranu `ContentInstallerFileSystem`.
- Przed dodaniem do `mod-repository.json` należy:
  1. Sprawdzić YAML: `OpenRA.Utility.exe <mod_id> --check-yaml`.
  2. Przetestować uruchomienie, menu główne (`Mody`), zakładkę języka i `COMMAND_BAR` na fizycznym urządzeniu Android.
