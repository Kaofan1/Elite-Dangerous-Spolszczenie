# Instalacja i przywracanie

## Wymagania

- Windows 10 lub 11, 64-bit.
- Elite Dangerous zainstalowane przez Steam, Epic Games lub Frontier.
- Odyssey albo Horizons — launcher obsługuje oba warianty.

Launcher jest samodzielnym plikiem EXE. Nie wymaga instalowania .NET.

## Instalacja przez launcher

1. Pobierz `ED-Spolszczenie-Launcher.exe` z zakładki **Releases**.
2. Uruchom plik.
3. Sprawdź listę **Wykryte instalacje**. Jeśli gry nie ma, kliknij **Dodaj folder...** i wskaż folder z `EliteDangerous64.exe`, np.:
   `D:\Steam\steamapps\common\Elite Dangerous\Products\elite-dangerous-odyssey-64`
4. Kliknij **Zainstaluj spolszczenie**.
5. Uruchom grę.

Launcher kopiuje pliki paczki do folderu produktu gry. Przed zmianą zapisuje oryginały w:
`%LOCALAPPDATA%\ED-Spolszczenie\backup`.

## Przywracanie angielskiego

1. Uruchom launcher.
2. Kliknij **Przywróć angielski**.
3. Wybierz wersję gry, jeśli jest ich kilka.

Jeśli launcher nie ma już zapisu kopii, usuń ręcznie z folderu produktu:

```text
DINPUT8.dll
ed_loc_ru.bin
ed_loc_config.ini
ed_loc_patch.json
ed_raw_patch.json
ed_cyrillic_font*.log
```

Następnie w Steam wybierz **Właściwości → Zainstalowane pliki → Sprawdź spójność plików gry**.

## Instalacja ręczna bez launchera

Skopiuj zawartość folderu `dist/Spolszczenie` do folderu produktu gry. Ważne, aby pliki z `files/` znalazły się bezpośrednio w folderze produktu, a nie w podfolderze `files`.

Folder produktu to ten, w którym znajduje się `EliteDangerous64.exe`:

```text
...\Elite Dangerous\Products\elite-dangerous-odyssey-64
...\Elite Dangerous\Products\elite-dangerous-64
```

## Aktualizacja

Launcher sam sprawdza GitHub Releases. Gdy pojawi się nowa wersja:

1. Kliknij **Sprawdź aktualizacje** albo poczekaj na informację przy starcie.
2. Potwierdź pobranie.
3. Launcher zamknie się, podmieni plik EXE i uruchomi się ponownie.

Jeśli automatyczna podmiana nie zadziała, pobierz nowy EXE z Releases i zastąp stary plik ręcznie.

## Częste problemy

### Launcher nie wykrywa gry

Dodaj folder ręcznie. Wskaż katalog, w którym leży `EliteDangerous64.exe`, a nie główny folder Elite Dangerous.

### Polskie znaki są zniekształcone

- Użyj najnowszej paczki i launchera.
- Nie kopiuj starych plików `ed_custom_fonts.gfx` ani własnych czcionek.
- Sprawdź, czy w `ed_loc_config.ini` jest `custom_fonts=0`.

### Aktualizacja pokazuje błąd 404

Repozytorium nie ma jeszcze opublikowanego release. To nie blokuje gry ani instalacji spolszczenia.

### Gra nie uruchamia się po instalacji

Kliknij **Przywróć angielski**. Jeśli to nie pomoże, sprawdź spójność plików w Steam.

## Odinstalowanie

Użyj **Przywróć angielski** w launcherze. Możesz też usunąć folder `%LOCALAPPDATA%\ED-Spolszczenie` po przywróceniu plików gry.
