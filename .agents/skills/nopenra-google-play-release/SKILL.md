---
name: nopenra-google-play-release
description: >-
  Checklist, script workflow, and regression catalog for building, verifying, and publishing nOpenRA Mobile (eu.gfmm.nopenra) to Google Play Console and GitHub Releases. Use whenever preparing an Android release, bumping versionCode, fixing Play rejections, or modifying OpenRA.Android packaging/upload scripts.
---

# nOpenRA Mobile (`eu.gfmm.nopenra`) – Procedura publikacji i rejestr naprawionych błędów

Kompletny runbook wydania Google Play dla `Red Tide RTS: Classic Warfare` (`eu.gfmm.nopenra`, `targetSdk 36`, `minSdk 24`, `.NET 10 Android`).

## Krok po kroku: Wydanie nowej wersji

1. **Podbicie wersji w 4 plikach (musi być spójne i ściśle rosnące):**
   - [OpenRA.Android/OpenRA.Android.csproj](../../../OpenRA.Android/OpenRA.Android.csproj): `<ApplicationVersion>` (`versionCode`) i `<ApplicationDisplayVersion>` (`versionName`).
   - [OpenRA.Android/AndroidManifest.xml](../../../OpenRA.Android/AndroidManifest.xml): `android:versionCode` i `android:versionName`.
   - [OpenRA.Game/Game.cs](../../../OpenRA.Game/Game.cs): `public const string AndroidVersion`.
   - [upload-to-googleplay.py](../../../upload-to-googleplay.py): dwujęzyczne `release_notes` (`pl-PL` i `en-US`) oraz `STORE_LISTINGS` przy zmianach opisu (z zachowaniem licencji GPLv3 i disclaimera EA/Westwood/OpenRA).

2. **Odświeżenie assetów (gdy zmieniono `mods/` lub `glsl/`):**
   - Uruchom `.\OpenRA.Android\package-assets.ps1` (synchronizuje `Directory.SetCurrentDirectory` z katalogiem repozytorium i tworzy `OpenRA.Android/assets/openra-data.zip` oraz pilnuje obecności `ra-content.zip`).
   - Dla `openra-data.zip` obowiązuje `*.zip binary` w `.gitattributes`.

3. **Zbudowanie i podpisanie paczki produkcyjnej `.aab` + `.apk`:**
   - Uruchom `.\build-android-release.ps1` (z `-SkipAssetPackaging`, jeśli `openra-data.zip` jest już świeży).
   - Skrypt czyści `OpenRA.Android/obj` (zdejmując atrybut read-only), czyści stare `*.aab`/`*.apk` w `bin\net10.0-android`, weryfikuje hasło do `nopenra-upload.keystore` (alias `nopenra`, oczekiwany SHA-1 `B1:68:7F:21:DE:E8:F8:7F:B1:CD:5D:F6:F9:A9:23:C3:88:10:30:18`), publikuje `aab` i `apk` oraz sprawdza brak certyfikatu debug (`ANDROIDD.RSA`).

4. **Upload do Google Play Developer API (`upload-to-googleplay.py`):**
   - Najpierw wgraj na ścieżkę testową, aby uruchomić automatyczny Robo Crawler / Pre-launch report:
     ```powershell
     python .\upload-to-googleplay.py --track internal
     ```
   - Po testach na telefonie/Pre-launch report wyślij na produkcję (lub przepnij w Play Console):
     ```powershell
     python .\upload-to-googleplay.py --track production
     ```
   - Samą aktualizację opisów wykonuj przez `python .\upload-to-googleplay.py --listings-only`.
   - Uwaga: w `Publishing overview` w Play Console sprawdź, czy nie trzeba zatwierdzić zmian ręcznie (zależnie od ustawień *Managed publishing*).

5. **Weryfikacja końcowa przed wysłaniem:**
   - Uruchom testy jednostkowe (`.\make.cmd tests`) i przetestuj APK na fizycznym urządzeniu (`adb install --no-incremental -r ...`) oraz w razie potrzeby odśwież desktopowy `bin/` komendą `.\make.cmd all`.

---

## Rejestr naprawionych błędów z historii publikacji w Google Play (nie dopuścić do regresji)

| Wersja | Problem / Odrzucenie Google Play | Przyczyna źródłowa | Wdrożone rozwiązanie / Strażnik |
| :--- | :--- | :--- | :--- |
| **v1 (`1.0.0`)** | Blokada polityki uprawnień i brak możliwości tworzenia aplikacji przez API | Uprawnienie `MANAGE_EXTERNAL_STORAGE` blokowane dla gier; API `androidpublisher v3` wymaga ręcznego utworzenia pierwszej aplikacji w konsoli | Usunięcie `MANAGE_EXTERNAL_STORAGE`, ograniczenie `READ`/`WRITE_EXTERNAL_STORAGE` (`maxSdkVersion` 32/29), dodanie `PRIVACY_POLICY.md`, pierwsza rejestracja w Play Console ręcznie + Service Account w *Users & permissions* |
| **v2 (`1.0.0`)** | Awaria `SIGSEGV` w buildzie `Release` oraz błędy commita w Play API | Włączone IL Trimming / AOT wycinało typy używane dynamicznie; `edits().validate()` i brak `changesNotSentForReview=True` blokowały upload API | `PublishTrimmed=false`, `RunAOTCompilation=false`, `AndroidEnableProfiledAot=false`, `AndroidLinkMode=None`; `ClearReadOnlyJavaClasses`; usunięcie `.validate()` i obsługa `changesNotSentForReview=True` + `draft` fallback w `upload-to-googleplay.py` |
| **v3 (`1.0.2`)** | Odrzucenie: *„Aplikacja otwiera się, ale ciągle ulega awariom”* na Android 15+ | `libopenal.so` i `libfreetype.so` miały segmenty ELF `PT_LOAD` wyrównane do `4 KB` zamiast `16 KB` (`dlopen failed`) | Przekompilowanie z Android NDK r28c i flagą `-Wl,-z,max-page-size=16384` (wszystkie 8 `.so` w `arm64-v8a` i `x86_64` mają `align = 16384`); fallback audio na `DummySoundEngine`; fallback zapisu do `FilesDir` |
| **v4 (`1.0.3`)** | Odrzucenie: crash startowy `UnsatisfiedLinkError` + wyścig okna + błędne maskowanie podpisu `403` w uploadzie | Robo Crawler / Process Death uruchamiał `SDLActivity` z pominięciem `LauncherActivity`; trampoline `Finish()` kolidował z obrotem ekranu; zapis do `/storage/emulated/0/OpenRA` łamał Scoped Storage; upload wysłał paczkę podpisaną debug key i cicho ignorował `403` | `MainApplication.OnCreate()` rejestruje JNI jako pierwsze w procesie; `SDLActivity` jedynym `MAIN`/`LAUNCHER`; domyślna ścieżka `SupportDir/Content`; twarda weryfikacja braku `ANDROIDD.RSA` i łapanie wyłącznie `'already been used'` |
| **v5 (`1.0.4`)** | Odrzucenie: zawieszenie na czarnym ekranie / splash screenie w laboratoriach Google | `SDLSurface.java` (`sdl2.jar`) ustawiał `mIsSurfaceReady = false` (`Skip .. Surface is not ready`), gdy testowy telefon startował w pionie przed obrotem | Patch `sdl2.jar` (`patch-sdl.py`) usuwający blokadę orientacji oraz wymuszenie `sensorLandscape` |
| **v6 (`1.0.5`)** | Odrzucenie: *Broken Functionality – In-app experience* (wypchnięte na `production`) | Świeża instalacja uruchamiała Content Installer (`Quick Install` / `Quit`); w izolowanym środowisku pobieranie nie działa lub tester klikał `Quit` -> `Game.Exit()`; brak raportu Robo na ścieżce `production` | Dołączenie darmowych zasobów `assets/ra-content.zip` + automatyczne rozpakowanie w `AssetExtractor` przy starcie do 100% grywalnego menu offline; domyślna ścieżka uploadu zmieniona na `internal` |
| **v7 (`1.0.6`)** | Crash / minimalizacja po 10–12 s na fizycznym GPU ARM Mali (`Mali-G77 MC9`) | `Texture.SetDataFromReadBuffer` przekazywał `GL_BGRA` do `glCopyTexImage2D` (nielegalne w OpenGL ES -> `GL_INVALID_ENUM` -> przerwanie pętli przy `MenuPostProcessEffect`); brak `singleTask` blokował powrót | Zmiana na `OpenGL.GL_RGBA` dla `GLProfile.Embedded` + `try-catch`, `try-catch` w `WorldRenderer.ApplyPostProcessing`, ustawienie `launchMode="singleTask"` |
| **v8 (`1.0.7`)** | Pasy mgły wojny, drganie animacji i paski systemowe na telefonach | Niska precyzja float/int w GLSL ES oraz niestabilny frame pacing | `precision highp float/int` w `glsl/`, warunkowy `gl_FragDepth`, `CapFramerate=True`/`MaxFramerate=60`, sticky immersive fullscreen |
| **v9–v10 (`1.0.8–1.0.10`)** | Zablokowana ramka zaznaczania przy panningu, crash przy sprzedaży budynku z kolejką, wiszący proces/dźwięk po wyjściu | Zgubiony reset stanu dotyku / wyścigi po sprzedaży aktora produkcyjnego; brak `finally` dla zamknięcia silnika/audio | Stabilizacja `TouchInputAdapter`, czyszczenie po sprzedaży budynku, sprzątanie silnika/audio/serwera w `finally` (`Game.Run()`, `AndroidGameBridge`), ujednolicony panel kolejki i ustawień we wszystkich modach |
