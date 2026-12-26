# nOpenRA Mobile (`eu.gfmm.nopenra`) – Zasady projektu i publikacji w Google Play

Reguły obowiązujące przy każdej zmianie w kodzie silnika, zasobach `mods/`/`glsl/`, projekcie `OpenRA.Android` oraz przy wydaniach Google Play i desktopowych. Szczegółowa procedura wydania znajduje się w [GOOGLE_PLAY_PUBLISHING_GUIDE.md](GOOGLE_PLAY_PUBLISHING_GUIDE.md) oraz w skillu `.agents/skills/nopenra-google-play-release/SKILL.md`.

## 1. Niezmienniki wydań Google Play i Androida

- **Synchronizacja numeru wersji w 4 miejscach** przed każdym wydaniem (Play odrzuca powtórzone `versionCode`):
  1. `OpenRA.Android/OpenRA.Android.csproj`: `<ApplicationVersion>` oraz `<ApplicationDisplayVersion>`
  2. `OpenRA.Android/AndroidManifest.xml`: `android:versionCode` oraz `android:versionName`
  3. `OpenRA.Game/Game.cs`: `public const string AndroidVersion`
  4. `upload-to-googleplay.py`: dwujęzyczne `release_notes` (`pl-PL`, `en-US`) i ew. `STORE_LISTINGS`
- **Klucze i tajne dane:**
  - Nigdy nie usuwaj, nie nadpisuj ani nie commituj `nopenra-upload.keystore` (alias `nopenra`, wymagany SHA-1: `B1:68:7F:21:DE:E8:F8:7F:B1:CD:5D:F6:F9:A9:23:C3:88:10:30:18`) ani pliku Service Account `gen-lang-client-0077146295-3ea3b88c5e9f.json`.
  - Zawsze weryfikuj przed uploadem, że `.aab` nie ma certyfikatu debug (`ANDROIDD.RSA` / `ANDROIDD.SF`).
- **Polityka Google Play i offline start:**
  - Nigdy nie dodawaj `MANAGE_EXTERNAL_STORAGE` do `AndroidManifest.xml`.
  - Nie wyłączaj rozpakowywania wbudowanych zasobów (`OpenRA.Android/assets/ra-content.zip`, `AssetExtractor.EnsureContentExtracted`), aby czysta instalacja ze sklepu startowała w 100% offline bez ekranu Content Installer -> `Quit`.
  - Domyślny zapis zawsze przez `GetExternalFilesDir` / `FilesDir` (`SupportDir/Content`), nie do głównego `/storage/emulated/0/OpenRA`.
- **Krytyczne poprawki stabilności (nie cofać!):**
  - **16 KB page size:** Wszystkie 8 plików `.so` w `OpenRA.Android/libs/{arm64-v8a,x86_64}/` (`libSDL2.so`, `libopenal.so`, `libfreetype.so`, `liblua51.so`) muszą zachować wyrównanie segmentów `PT_LOAD` do `16384` B (`-Wl,-z,max-page-size=16384`).
  - **`OpenRA.Android.csproj`:** Zachowaj `PublishTrimmed=false`, `RunAOTCompilation=false`, `AndroidEnableProfiledAot=false`, `AndroidLinkMode=None` oraz target `ClearReadOnlyJavaClasses`.
  - **Cykl życia JNI & SDL2:** `MainApplication.OnCreate()` musi rejestrować metody JNI przed aktywnościami (`AndroidGameBridge.RegisterJniMethods()`); `org.libsdl.app.SDLActivity` jest jedyną aktywnością `MAIN`/`LAUNCHER` (`launchMode="singleTask"`, `Exported=true`); zachowaj spatchowaną `OpenRA.Android/libs/sdl2.jar` (tworzoną przez `OpenRA.Android/patch-sdl.py`) bez blokady `Skip .. Surface is not ready` w pionie.
  - **OpenGL ES / Mali GPU / Shaders:** W `OpenRA.Platforms.Default/Texture.cs` (`SetDataFromReadBuffer`) utrzymuj `GL_RGBA` (nigdy `GL_BGRA`) dla `GLProfile.Embedded` i `try-catch`; w `WorldRenderer.cs` utrzymuj `try-catch` wokół `ApplyPostProcessing`; w `glsl/` zachowuj `highp` i bezpieczne `gl_FragDepth`; w `DefaultPlatform.cs` utrzymuj fallback audio na `DummySoundEngine`.
  - **Zamykanie procesu i dotyk:** Sprzątanie w `Game.Run()` i `AndroidGameBridge.RunManagedGame()` musi pozostać w blokach `finally` (`TouchInputAdapter.Instance.Reset()`, `Game.CloseServer()`).

## 2. Separacja desktop (Windows/Linux) i paczka assetów

- `OpenRA.Android` celowo **nie** znajduje się w głównym `OpenRA.slnx` — zachowaj izolację kodu androidowego za `OperatingSystem.IsAndroid()` (`UIScale`, sufiks wersji, zdarzenia dotyku `SDL_FINGER*`, ścieżki w `ModManagerLogic`, `AssemblyLoader`, strażniki w `Platform.cs`).
- Po każdej modyfikacji w `mods/` lub `glsl/` odśwież `OpenRA.Android/assets/openra-data.zip` przez `.\OpenRA.Android\package-assets.ps1` (w `.gitattributes` musi być `*.zip binary` oraz `eol=lf` dla skryptów).
- Ponieważ `OpenRA.Android.csproj` współdzieli katalog wyjściowy `bin/` dla projektów silnika, po budowaniu `.aab`/`.apk` uruchom ponownie `.\make.cmd all`, jeśli testujesz następnie wersję desktopową na Windowsie.
