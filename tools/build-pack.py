import json
import struct
import sys
from pathlib import Path

english_path = Path(sys.argv[1])
pack_dir = Path(sys.argv[2])
release_dir = Path(sys.argv[3])

translations = {
    # Main menu
    "menu_newgame": "Graj",
    "menu_multiplayer": "Kontynuuj",
    "menu_buygameextras": "Malowanie i dowódca",
    "menu_options": "Opcje",
    "menu_title_gamenews": "Co nowego",
    "menu_title_helpandinfo": "Pomoc i informacje",
    "menu_quit": "Wyjście",
    "menu_friends_and_private_groups": "Społeczność",
    "menu_opengamestore2": "Sklep",
    "menu_title_main_menu": "Menu główne",
    "menu_resume": "Wznów",
    "menu_quit_to_main": "Powrót do menu głównego",
    "menu_quit_to_desktop": "Zamknij grę",
    "menu_quit_pg": "Zamknij grę",
    "menu_back_to_main": "Powrót do menu głównego",
    "menu_back_to_options": "Powrót do opcji",
    "menu_back_to_pause": "Powrót do menu gry",
    "menu_open_play": "Gra otwarta",
    "menu_solo": "Gra solo",
    "menu_training": "Szkolenie",
    "menu_apply": "Zastosuj",
    "menu_back": "Anuluj",
    "menu_controlsoptions": "Sterowanie",

    # Options titles
    "menu_title_options": "Opcje",
    "menu_title_audio_options": "Dźwięk",
    "menu_title_graphic_options": "Grafika",
    "menu_title_binding_options": "Sterowanie",
    "menu_title_network_options": "SIEĆ",
    "menu_title_credits": "Autorzy",

    # Common buttons and labels
    "commonui_back": "Wstecz",
    "commonui_exit": "Wyjście",
    "commonui_cancel": "Anuluj",
    "commonui_apply": "Zastosuj",
    "commonui_applychanges": "Zastosuj zmiany",
    "commonui_close": "Zamknij",
    "commonui_confirm": "Potwierdź",
    "commonui_help": "Pomoc",
    "commonui_nextstep": "Następny krok",
    "commonui_previousstep": "Poprzedni krok",
    "commonui_search": "Szukaj",
    "commonui_sortby": "Sortuj według",
    "commonui_filter": "Filtr",
    "commonui_savechanges": "Zapisz zmiany",
    "commonui_buyarx": "Kup Arx",
    "commonui_balance": "Saldo",
    "commonui_loadingdata": "Ładowanie danych...",
    "commonui_processing": "Przetwarzanie...",
    "commonui_low": "Niska",
    "commonui_medium": "Średnia",
    "commonui_high": "Wysoka",
    "commonui_none": "Brak",
    "commonui_all": "Wszystko",
    "commonui_active": "Aktywne",
    "commonui_purchase": "Kup",
    "commonui_show": "Pokaż",
    "commonui_edit": "Edytuj",
    "commonui_delete": "Usuń",
    "commonui_sort": "Sortuj",
    "commonui_toggleall": "Przełącz wszystko",
    "dialog_yes": "Tak",
    "dialog_no": "Nie",
    "dialog_ok": "OK",
    "dialog_cancel": "Anuluj",
    "menu_audio_dtshp3d_enabled": "Włączone",
    "menu_audio_dtshp3d_disabled": "Wyłączone",

    # Arx and session rewards
    "arcs_wallet": "Moje Arx",
    "frontiercurrency_balance": "Moje Arx",
    "frontiercurrency_totalrewards": "Nagrody z poprzedniej sesji:",
    "frontiercurrency_capstatus": "Limit tygodniowy: $#currValue;/$#maxValue;",

    # Audio options
    "menu_audio_music": "Muzyka",
    "menu_audio_sfx": "Efekty dźwiękowe",
    "menu_audio_ship_voice": "Głos statku",
    "menu_audio_subtitles": "Napisy",
    "menu_audio_mute": "Wycisz",
    "menu_audio_music_mute": "Wycisz muzykę",
    "menu_audio_sfx_mute": "Wycisz efekty",
    "menu_audio_ship_voice_mute": "Wycisz głos statku",
    "menu_audio_music_volume": "Głośność muzyki",
    "menu_audio_sfx_volume": "Głośność efektów dźwiękowych",
    "menu_audio_voice_volume": "Głośność głosu",
    "menu_audio_ship_voice_volume": "Głośność głosu statku",
    "menu_audio_suit_voice_volume": "Głośność głosu kombinezonu",
    "menu_audio_menu_music": "Muzyka menu",
    "menu_audio_combat_music": "Muzyka walki",
    "menu_audio_exploration_music": "Muzyka eksploracji",
    "menu_audio_controllerrumble": "Wibracje pada",
    "menu_audio_galnet_audio_language": "Język audio GalNet",
    "menu_audio_galnet_audio_volume": "Głośność playlisty",
    "menu_audio_standard": "Normalny",
    "menu_audio_dynamic_range": "Zakres dynamiki",
    "menu_audio_home_theatre": "Pełny zakres",
    "menu_audio_small_speakers": "Małe głośniki",
    "menu_audio_optimise_for": "Optymalizuj dla",
    "menu_audio_licensed_music_label": "Tryb streamera",
    "menu_audio_licensed_music_notstreaming": "Nie transmituję",
    "menu_audio_licensed_music_streaming": "Transmituję",
    "menu_audio_player_communication": "Komunikacja głosowa graczy",
    "menu_audio_air_traffic_control_volume": "Głośność głosów NPC",

    # Graphics options
    "menu_graphic_resolution": "Rozdzielczość",
    "menu_graphic_resolution_setting": "Rozdzielczość",
    "menu_graphic_fullscreen": "Pełny ekran",
    "menu_graphic_fullscreen_full": "Pełny ekran",
    "menu_graphic_fullscreen_borderless": "Okno bez ramki",
    "menu_graphic_fullscreen_windowed": "Okno",
    "menu_graphic_refresh_rate": "Częstotliwość odświeżania",
    "menu_graphic_vertical_sync": "Synchronizacja pionowa",
    "menu_graphic_frame_limiter": "Limit klatek",
    "menu_graphic_fov": "Pole widzenia",
    "menu_graphic_humanoidfov": "Pole widzenia pieszo",
    "menu_graphic_gamma": "Gamma",
    "menu_graphic_gamma_settings_title": "Ustawienia gamma",
    "menu_graphic_gamma_option": "Dostosuj gamma",
    "menu_graphic_dashboard_gui_brightness": "Jasność pulpitu",
    "menu_graphic_preset": "Ustawienie wstępne",
    "menu_graphic_preset_low": "Niska",
    "menu_graphic_preset_mid": "Średnia",
    "menu_graphic_preset_high": "Wysoka",
    "menu_graphic_preset_ultra": "Ultra",
    "menu_graphic_preset_custom": "Własne",
    "menu_graphic_title_display": "Ekran",
    "menu_graphic_title_quality": "Jakość",
    "menu_graphic_texture_quality": "Jakość tekstur",
    "menu_graphic_texturefilter_quality": "Jakość filtrowania tekstur",
    "menu_graphic_shadow_quality": "Jakość cieni",
    "menu_graphic_spotshadow_quality": "Jakość cieni punktowych",
    "menu_graphic_directionalshadow_quality": "Jakość cieni kierunkowych",
    "menu_graphic_environment_quality": "Jakość otoczenia",
    "menu_graphic_model_quality": "Jakość modeli",
    "menu_graphic_model_lod_distance": "Zasięg rysowania modeli",
    "menu_graphic_material_quality": "Jakość materiałów",
    "menu_graphic_terrain_quality": "Jakość terenu",
    "menu_graphic_terrain_material_quality": "Jakość materiałów terenu",
    "menu_graphic_terrain_sampler_quality": "Jakość próbkowania terenu",
    "menu_graphic_terrain_lod_blending_quality": "Przenikanie LOD terenu",
    "menu_graphic_galaxymap_quality": "Jakość mapy galaktyki",
    "menu_graphic_galaxy_background_quality": "Jakość tła galaktyki",
    "menu_graphic_planet_quality": "Jakość planet",
    "menu_graphic_antialiasing": "Wygładzanie krawędzi",
    "menu_graphic_ssaa": "Superpróbkowanie",
    "menu_graphic_ambient_occlusion": "Okluzja otoczenia",
    "menu_graphic_bloom": "Poświata",
    "menu_graphic_blur": "Rozmycie",
    "menu_graphic_lens_flares": "Jakość odblasków soczewki",
    "menu_graphic_volumetrics_quality": "Jakość efektów objętościowych",
    "menu_graphic_particleeffects_quality": "Jakość cząsteczek",
    "menu_graphic_jet_cone_quality": "Jakość stożka odrzutu",
    "menu_graphic_adapter": "Karta graficzna",
    "menu_graphic_adpater": "Monitor",
    "menu_graphic_uiscale": "Skala interfejsu",
    "menu_graphic_upscaling": "Skalowanie obrazu",
    "menu_graphic_hardware_cursor": "Kursor myszy",
    "menu_graphic_cursor_os": "Kursor systemowy",
    "menu_graphic_disablecamerashake": "Ogranicz wstrząs kamery",
    "menu_graphic_shader_warming": "Przygotowanie shaderów przy starcie",
    "menu_graphic_ffxcas_intensity": "Ostrość obrazu",
    "menu_graphic_dof_quality": "Głębia ostrości",
    "menu_graphic_performance_quality_setting": "Wydajność i jakość",

    # Panels and services
    "comms_chat": "Czat",
    "comms_social": "Społeczność",
    "comms_panel_contacts": "Kontakty",
    "comms_back": "Wstecz",
    "comms_cancel": "Anuluj",
    "comms_options": "Opcje",
    "menu_commandershipstatus_docked": "Zadokowany",
    "menu_commandershipstatus_dead": "Martwy",
    "int_panel_options": "Opcje",
    "int_panel_ship_tab_label": "Statek",
    "int_panel_modules_tab_label": "Moduły",
    "int_panel_codex": "Kodeks",
    "int_panel_squadrons": "Eskadry",
    "int_panel_training": "Szkolenie",
    "galaxy_map_title": "Mapa galaktyki",
    "galaxy_map_mode": "Mapa galaktyki",
    "galaxy_map_back": "Wstecz",
    "galaxy_map_exit": "Wyjście",
    "galaxy_map_options_panel_label": "Opcje",
    "galaxy_map_info_services_contacts": "Kontakty",
    "galaxy_map_info_services_missions": "Misje",
    "galaxy_map_info_services_outfitting": "Wyposażenie",
    "galaxy_map_info_services_shipyard": "Stocznia",
    "galaxy_map_missions_header": "Misje",
    "galaxy_map_engineer_marker_option_label": "Inżynierowie",
    "shipyard_title": "Stocznia",
    "shipyard_back": "Wstecz",
    "shipyard_exit": "Wyjście",
    "outfitting2_outfitting": "Wyposażenie",
    "outfitting2_store": "Sklep",
    "outfitting2_livery": "Malowanie",
    "station_services_missions_menu": "Tablica misji",
    "station_services_contacts_menu": "Kontakty",
    "station_services_news_title": "Wiadomości",
    "station_services_back": "Wstecz",
    "station_services_exit": "Wyjście",
    "station_services_services_menu": "Główna",
    "station_services_shipwright": "Stocznia",
    "station_services_maintenance_menu_short": "Konserwacja",
    "market_category_missions": "Misje",
    "market_exit": "Wyjście",
    "market_cancel": "Anuluj",
    "market_settings": "Ustawienia",
    "friendsman_title": "Społeczność",
    "friendsman_back": "Wstecz",
    "friendsman_exit": "Wyjście",
    "friendsman_yes": "Tak",
    "friendsman_no": "Nie",
    "friendsman_accept": "Akceptuj",
    "codex": "Kodeks",
    "codex_back": "Wstecz",
    "codex_exit": "Wyjście",
    "codex_commander_button_header": "Dowódca",
    "codex_pilotshandbook_engineers_header": "Inżynierowie",
    "video_title_engineers": "Inżynierowie",
    "crew_type_shipyard": "Stocznia",
    "crew_type_outfitting": "Wyposażenie",
    "support_ship_services_shipyard": "Stocznia",
    "support_ship_services_outfitting": "Wyposażenie",
    "multicrew_back": "Wstecz",
    "multicrew_cancel": "Anuluj",
    "multicrew_continue": "Kontynuuj",
    "multicrew_exit": "Wyjście",
    "multicrew_ship": "Statek",
    "currency_unit": "kredyty",
    "gamestore2_new": "Nowe",
    "transaction_panel_status_new": "Nowy",
    "pg_outfitting_new": "Nowe",
}

with english_path.open("r", encoding="utf-8-sig") as f:
    english = json.load(f)

missing = [key for key in translations if key not in english]
if missing:
    print("MISSING KEYS:", missing)
    raise SystemExit(1)

files_dir = pack_dir / "files"
files_dir.mkdir(parents=True, exist_ok=True)

entries = []
dictionary = {}
for key, polish in translations.items():
    source = english[key]
    entries.append({
        "key": key,
        "english": source,
        "polish": polish,
        "reviewed": True,
    })
    dictionary[key.lower()] = polish
    print(f"{key}: {source!r} -> {polish!r}")

# EDLP v1: header + (uint16 keyLen, uint32 valLen, key, value)*
payload = bytearray()
payload += b"EDLP"
payload += struct.pack("<I", 1)
payload += struct.pack("<I", len(dictionary))
for key, value in dictionary.items():
    key_bytes = key.encode("utf-8")
    value_bytes = value.encode("utf-8")
    payload += struct.pack("<HI", len(key_bytes), len(value_bytes))
    payload += key_bytes
    payload += value_bytes

(files_dir / "ed_loc_ru.bin").write_bytes(payload)
print("packed entries:", len(dictionary), "bytes:", len(payload))

with (pack_dir / "strings.json").open("w", encoding="utf-8") as f:
    json.dump(entries, f, ensure_ascii=False, indent=2)

# Hook files from the GPL-3.0 release. Keep the license with the pack.
# ed_custom_fonts.gfx is built separately with build-polish-fonts.py and must not be overwritten.
for name in ["DINPUT8.dll"]:
    source = release_dir / name
    if source.exists():
        (files_dir / name).write_bytes(source.read_bytes())

(files_dir / "ed_loc_patch.json").write_text("{}\n", encoding="utf-8")
(files_dir / "ed_raw_patch.json").write_text("{}\n", encoding="utf-8")
(files_dir / "ed_loc_config.ini").write_text(
    "config_version=1\n"
    "enable_loc=1\n"
    "enable_raw=1\n"
    "auto_ru_only=1\n"
    "ui_fov_fix=0\n"
    "ui_lang_en=0\n"
    "custom_fonts=0\n"
    "disable_font_fix=0\n"
    "en_key_hints=1\n"
    "overlay_lang=2\n"
    "debug_dump=0\n",
    encoding="utf-8",
)

manifest = {
    "name": "Spolszczenie PL (pakiet startowy)",
    "version": "0.3.5",
    "gameVersion": "4.5.0.0",
    "description": "Polskie menu, opcje i wspólne przyciski. Pełna czcionka gry, bez zmiany fontów.",
    "stringsFile": "strings.json",
    "files": [
        {"source": "files/DINPUT8.dll", "target": "DINPUT8.dll"},
        {"source": "files/ed_loc_ru.bin", "target": "ed_loc_ru.bin"},
        {"source": "files/ed_loc_config.ini", "target": "ed_loc_config.ini"},
        {"source": "files/ed_loc_patch.json", "target": "ed_loc_patch.json"},
        {"source": "files/ed_raw_patch.json", "target": "ed_raw_patch.json"},
    ],
}
with (pack_dir / "manifest.json").open("w", encoding="utf-8") as f:
    json.dump(manifest, f, ensure_ascii=False, indent=2)

print("pack ready:", pack_dir)
