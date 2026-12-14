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

### Instalator (zalecany)

1. Wejdź w zakładkę **Releases** i pobierz `ED-Spolszczenie-Setup-<wersja>.exe`.
2. Uruchom instalator. Nie trzeba mieć uprawnień administratora, nie trzeba instalować .NET.
3. Instalator kopiuje launcher i pełną paczkę tłumaczenia do `%LOCALAPPDATA%\Programs\ED Spolszczenie` i dodaje skrót w menu Start.
4. Uruchom launcher i wybierz wykrytą wersję gry.
5. Kliknij **Zainstaluj spolszczenie**.
6. Uruchom grę.

Odinstalowanie: **Ustawienia → Aplikacje** albo skrót **Odinstaluj ED Spolszczenie** w menu Start. Kopia zapasowa i ustawienia w `%LOCALAPPDATA%\ED-Spolszczenie` zostają na dysku.

### Wersja przenośna

1. Pobierz `ED-Spolszczenie-Launcher.exe`.
2. Uruchom plik. Gdy nie ma paczki obok launchera, pobiera ją sam z GitHuba.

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

Paczka zawiera **pełne tłumaczenie tekstów gry**:

- ponad 179 tysięcy tekstów: menu, opcje, stacje, stocznia, wyposażenie, mapa galaktyki, kodeks, misje, komunikaty i opisy,
- 5 plików dodatku,
- pełna czcionka Hypatia Sans Pro z gry (`custom_fonts=0`),
- polskie znaki są poprawne, bez prostokątów i zniekształceń.

Teksty przetłumaczył model językowy, a najważniejsze pojęcia gry poprawia ręczny słownik. Nazwy własne, statków i malowań mogą zostać po angielsku.

Gra jest aktualizowana przez Frontier. Po dużej aktualizacji nowe teksty mogą być po angielsku — wtedy uruchom launcher i pobierz nowszą paczkę.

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

Instalator Windows (Inno Setup 6):

```bash
ISCC.exe /DMyAppVersion=2.2.1 installer\ED-Spolszczenie.iss
```

Wynik to `dist/ED-Spolszczenie-Setup-2.2.1.exe`. Workflow wydania buduje go sam.

Ponowne wygenerowanie paczki:

```bash
python tools/build-pack.py
```

Skrypt pobiera pełną listę tekstów angielskich z projektu ED RU FIX, a tłumaczenia bierze z `tools/curated_pl.json` i `tools/glossary_pl.json` oraz z pamięci tłumaczeń w `.work/pl_cache.jsonl`.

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
