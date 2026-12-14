# Elite Dangerous — Spolszczenie PL

Polskie tłumaczenie interfejsu Elite Dangerous (Odyssey i Horizons) oraz launcher z instalacją, kopią zapasową i automatyczną aktualizacją.

Repozytorium: <https://github.com/Kaofan1/Elite-Dangerous-Spolszczenie>

## Najważniejsze

- Prosty launcher dla Windows z ciemnym interfejsem.
- Sam znajduje zainstalowane wersje gry.
- Instaluje paczkę tłumaczenia i robi kopię zapasową.
- Pozwala jednym przyciskiem przywrócić angielskie pliki.
- Sprawdza nowe wersje launchera na GitHub Releases.

## Pobieranie i instalacja

1. Wejdź w zakładkę **Releases** i pobierz `ED-Spolszczenie-Launcher.exe`.
2. Uruchom plik. Nie trzeba instalować .NET — launcher jest samodzielny.
3. Wybierz wykrytą wersję gry.
4. Kliknij **Zainstaluj spolszczenie**.
5. Uruchom grę.

Launcher zapisuje kopię zapasową w `%LOCALAPPDATA%\ED-Spolszczenie\backup`. Przycisk **Przywróć angielski** odkłada oryginalne pliki.

Instrukcja ręcznej instalacji i rozwiązywanie problemów: [INSTALL.md](INSTALL.md).

## Automatyczna aktualizacja

Launcher sprawdza przy starcie najnowszy release w tym repozytorium. Gdy znajdzie nowszą wersję, pokazuje przycisk **Aktualizacja**. Po potwierdzeniu pobiera nowy plik EXE, zamyka się i uruchamia ponownie z nową wersją.

Wymagania dla release:

- tag w formacie `v2.1.0` (albo `2.1.0`),
- asset dokładnie o nazwie `ED-Spolszczenie-Launcher.exe`.

Workflow `.github/workflows/release.yml` robi to automatycznie po wysłaniu tagu:

```bash
git tag v2.1.0
git push origin v2.1.0
```

## Co tłumaczy paczka

To **pakiet startowy**, a nie pełne tłumaczenie całej gry:

- 225 tekstów: menu, opcje, wspólne przyciski,
- 5 plików dodatku,
- pełna czcionka Hypatia Sans Pro z gry (`custom_fonts=0`),
- polskie znaki są poprawne, bez prostokątów i zniekształceń.

Gra jest aktualizowana przez Frontier. Po dużej aktualizacji część tekstów może wrócić do angielskiego — wtedy uruchom launcher i sprawdź paczkę ponownie.

## Struktura projektu

```text
src/EdSpolszczenieLauncher/   launcher .NET 10 WinForms
packs/Spolszczenie-PL/        źródłowa paczka tłumaczenia
dist/                         gotowy EXE i kopia paczki do pobrania
tools/build-pack.py           generator paczki
```

## Budowanie ze źródeł

Wymagania: Windows x64 i .NET SDK 10.

```bash
dotnet build src/EdSpolszczenieLauncher/EdSpolszczenieLauncher.csproj -c Release
```

Samodzielny plik EXE:

```bash
dotnet publish src/EdSpolszczenieLauncher/EdSpolszczenieLauncher.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -o dist
```

Ponowne wygenerowanie paczki:

```bash
python tools/build-pack.py
```

Sprawdzenie paczki z linii poleceń:

```bash
ED-Spolszczenie-Launcher.exe --check
ED-Spolszczenie-Launcher.exe --validate packs/Spolszczenie-PL
```

## Pliki dodatku

Paczka zawiera `DINPUT8.dll` z projektu **ED RU FIX** (GPL-3.0). Pełny tekst licencji jest w `packs/Spolszczenie-PL/LICENSE-ED-RU-FIX.txt`, a informacje o pochodzeniu w `THIRD-PARTY.txt`.

Projekt nie jest powiązany z Frontier Developments. Elite Dangerous jest znakiem towarowym Frontier Developments plc.

## Problemy

- **Launcher nie widzi gry** — dodaj folder ręcznie przyciskiem **Dodaj folder...**. Wskaż folder, w którym leży `EliteDangerous64.exe`.
- **Polskie znaki są złe** — upewnij się, że używasz najnowszej paczki i launchera. Nie dodawaj własnych plików czcionek.
- **Aktualizacja nie działa** — sprawdź, czy release ma asset `ED-Spolszczenie-Launcher.exe`. GitHub API musi być dostępne.
- **Gra nie startuje po instalacji** — kliknij **Przywróć angielski** i sprawdź grę w Steam.
