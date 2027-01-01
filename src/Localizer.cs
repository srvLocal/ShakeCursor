using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShakeCursor
{
    public static class Localizer
    {
        private static string _activeLanguage = "ru";

        private static readonly Dictionary<string, string> Ru = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "app.subtitle", "Увеличение курсора при встряхивании" },
            { "window.settings_title", "ShakeCursor — Настройки" },
            { "status.active", "Активен" },
            { "status.paused", "На паузе" },
            { "tray.active_tooltip", "ShakeCursor — Активен" },
            { "tray.paused_tooltip", "ShakeCursor — На паузе" },
            { "tray.timed_pause_tooltip", "ShakeCursor — Пауза ({0} мин)" },
            { "tray.status_timed_pause", "Пауза · {0} мин" },
            { "tray.settings", "Настройки…" },
            { "tray.preview", "Проверить эффект" },
            { "tray.pause", "Пауза" },
            { "tray.pause_for", "Пауза на…" },
            { "tray.pause_15m", "15 минут" },
            { "tray.pause_30m", "30 минут" },
            { "tray.pause_1h", "1 час" },
            { "tray.resume", "Возобновить" },
            { "tray.autostart", "Автозапуск с Windows" },
            { "tray.click_highlight", "Подсветка кликов" },
            { "tray.check_updates", "Проверить обновления" },
            { "tray.update_available", "Доступна версия {0}" },
            { "tray.exit", "Выход" },
            { "lang.auto", "Авто" },
            { "lang.ru", "RU" },
            { "lang.en", "EN" },
            { "theme.auto", "Авто" },
            { "theme.dark", "Тёмная" },
            { "theme.light", "Светлая" },
            { "theme.tooltip", "Тема: {0} (нажмите для смены)" },

            { "tab.general", "Основные" },
            { "tab.appearance", "Внешний вид" },
            { "tab.games", "Игры" },

            { "card.general", "Общие настройки" },
            { "card.system", "Система" },
            { "card.hotkeys", "Поиск и горячие клавиши" },
            { "card.shortcuts", "Горячие клавиши (нажмите для смены)" },
            { "card.effects", "Эффекты" },
            { "card.game_protection", "Защита в играх" },
            { "general.autostart.title", "Запускать вместе с Windows" },
            { "general.autostart.sub", "Утилита стартует тихо в области уведомлений" },
            { "general.fullscreen.title", "Автопауза в полноэкранном режиме" },
            { "general.fullscreen.sub", "Не мешает в играх, плеерах и презентациях" },
            { "general.fullscreen_browsers.title", "Разрешить в полноэкранных браузерах" },
            { "general.fullscreen_browsers.sub", "Работает поверх YouTube и видео на весь экран в браузере" },
            { "general.autogames.title", "Автоопределение игр" },
            { "general.autogames.sub", "Steam, Epic, Riot и др. — добавляет игры сам" },
            { "general.doublectrl.title", "Поиск по двойному Ctrl" },
            { "general.doublectrl.sub", "Увеличивает курсор без движения мыши" },
            { "general.teleport.title", "Переброс на другой монитор" },
            { "general.teleport.sub", "Переносит и подсвечивает курсор на соседнем мониторе" },
            { "general.quick_hotkeys.title", "Быстрые клавиши управления" },
            { "general.quick_hotkeys.sub", "Включает глобальные клавиши паузы и открытия настроек" },
            { "general.ring.title", "Кольцо-маячок при появлении" },
            { "general.ring.sub", "Мягкое цветное кольцо вокруг курсора на старте" },
            { "general.spotlight.title", "Режим «Прожектор» при поиске" },
            { "general.spotlight.sub", "Мягко затемняет экран со светлым кругом вокруг курсора" },
            { "general.crosshair.title", "Направляющие линии при поиске" },
            { "general.crosshair.sub", "Тонкие линии до краёв экрана — для больших и нескольких мониторов" },
            { "general.click_highlight.title", "Подсветка кликов (ЛКМ / ПКМ)" },
            { "general.click_highlight.sub", "Мягкие кольца при нажатии — для презентаций и записи" },
            { "general.tray_icon.title", "Показывать иконку в трее" },
            { "general.tray_icon.sub", "Если скрыть — открывайте через Ctrl + Alt + S или повторный запуск" },
            { "general.locate_wake.title", "Подсветить после сна и смены экрана" },
            { "general.locate_wake.sub", "Коротко показывает курсор после разблокировки и подключения монитора" },
            { "shortcut.shake.key", "Встряхнуть мышь" },
            { "shortcut.shake.desc", "Динамически увеличивает курсор" },
            { "shortcut.doublectrl.key", "Двойной Ctrl" },
            { "shortcut.doublectrl.desc", "Показать курсор без движения мыши" },
            { "shortcut.teleport.key", "Ctrl + Alt + ← / →" },
            { "shortcut.teleport.desc", "Перенести курсор на соседний монитор" },
            { "shortcut.quick.key", "Ctrl + Alt + P / S" },
            { "shortcut.quick.desc", "Пауза / открыть окно настроек" },
            { "hotkey.press_keys", "Нажмите клавиши…" },
            { "hotkey.tooltip", "Нажмите для смены (Esc — отмена, ПКМ — сброс)" },
            { "hotkey.pause_desc", "Пауза / возобновить" },
            { "hotkey.settings_desc", "Открыть окно настроек" },
            { "hotkey.left_desc", "Переброс на левый монитор" },
            { "hotkey.right_desc", "Переброс на правый монитор" },
            { "hotkey.conflict", "Эта комбинация уже используется другой командой." },

            { "card.appearance", "Внешний вид и отклик" },
            { "banner.style.title", "Определён системный стиль Windows" },
            { "banner.style.sub", "При встряхивании увеличивается твой цветной/тёмный курсор" },
            { "banner.custom.title", "Определён кастомный курсор" },
            { "banner.custom.title_file", "Определён кастомный курсор ({0})" },
            { "banner.custom.sub", "При встряхивании увеличивается именно твой курсор" },
            { "banner.default.title", "Авторежим — стандартный курсор Windows" },
            { "banner.default.sub", "Кастомный курсор подхватится автоматически" },
            { "banner.test_hint", "Тест" },
            { "slider.sensitivity", "Чувствительность" },
            { "slider.maxscale", "Макс. размер" },
            { "slider.hold", "Длительность" },
            { "slider.ring_color", "Цвет кольца" },
            { "ring.sapphire", "Синий" },
            { "ring.white", "Белый" },
            { "ring.emerald", "Зелёный" },
            { "ring.amber", "Оранжевый" },
            { "ring.system", "Системный" },
            { "hold.fast", "Быстро" },
            { "hold.mac", "Как на Mac" },
            { "hold.long", "Подольше" },
            { "unit.sec", "с" },
            { "sens.low", "Низкая" },
            { "sens.mid", "Средняя" },
            { "sens.high", "Высокая" },

            { "card.exclusions", "Исключения для игр и приложений" },
            { "excl.empty", "Пока пусто — игры добавятся сами или нажми «Найти игры»" },
            { "excl.auto_badge", "авто" },
            { "excl.scan", "Найти игры" },
            { "excl.running", "+ Из запущенных" },
            { "excl.manual", "+ Вручную" },

            { "footer.preview", "Проверить эффект" },
            { "footer.close", "Закрыть" },
            { "footer.updates", "Обновления" },
            { "footer.profile", "Профиль ▾" },
            { "profile.presets", "Пресеты стиля" },
            { "preset.mac", "Как на Mac (классика)" },
            { "preset.ultra", "Ультра-заметный (2+ монитора)" },
            { "preset.presentation", "Презентация / запись экрана" },
            { "profile.export", "Экспорт настроек…" },
            { "profile.import", "Импорт настроек…" },
            { "profile.reset", "Сбросить по умолчанию" },
            { "profile.export_title", "Экспорт настроек ShakeCursor" },
            { "profile.import_title", "Импорт настроек ShakeCursor" },
            { "profile.file_filter", "Настройки ShakeCursor (*.json)|*.json|Все файлы (*.*)|*.*" },
            { "profile.export_ok", "Настройки успешно сохранены." },
            { "profile.import_ok", "Настройки успешно загружены." },
            { "profile.import_err", "Не удалось загрузить файл настроек:\n{0}" },
            { "profile.reset_confirm", "Сбросить все настройки ShakeCursor к значениям по умолчанию?" },
            { "profile.exit", "Выйти из ShakeCursor" },
            { "update.checking", "Проверка…" },
            { "update.latest", "Установлена последняя версия (v{0})." },
            { "update.available", "Доступна новая версия {0}!\nОткрыть страницу загрузки на GitHub?" },
            { "update.unavailable", "Не удалось проверить обновления (релиз ещё не опубликован или нет сети)." },
            { "update.banner_text", "Доступна новая версия {0}" },
            { "update.download", "Скачать" },
            { "toast.auto_game_added", "Игра {0} автоматически добавлена в исключения" },

            { "setup.title_install", "Установка ShakeCursor" },
            { "setup.title_update", "Обновление ShakeCursor" },
            { "setup.subtitle", "Увеличение курсора при встряхивании · SystemFix" },
            { "setup.path_label", "Папка установки" },
            { "setup.opt_shortcut", "Создать ярлык в меню «Пуск»" },
            { "setup.opt_autostart", "Запускать вместе с Windows" },
            { "setup.opt_launch", "Запустить после установки" },
            { "setup.btn_install", "Установить" },
            { "setup.btn_update", "Обновить" },
            { "setup.btn_cancel", "Отмена" },
            { "setup.done_install", "ShakeCursor успешно установлен!" },
            { "setup.done_update", "ShakeCursor успешно обновлён!" },
            { "setup.error_title", "Ошибка установки" },
            { "uninstall.title", "Удаление ShakeCursor" },
            { "uninstall.confirm", "Удалить ShakeCursor с этого компьютера?" },
            { "uninstall.remove_settings", "Также удалить мои настройки и исключения" },
            { "uninstall.btn_remove", "Удалить" },
            { "uninstall.done", "ShakeCursor удалён." },

            { "dlg.scan.title", "Найденные игры" },
            { "dlg.scan.hint", "Отметь игры, которые нужно добавить в исключения:" },
            { "dlg.scan.empty", "Новых игр не найдено (или они уже в списке исключений)." },
            { "dlg.scan.uncheck_all", "Снять все" },
            { "dlg.scan.check_all", "Выбрать все" },
            { "dlg.scan.add_selected", "Добавить выбранные" },

            { "dlg.running.title", "Выберите запущенное приложение" },
            { "dlg.add", "Добавить" },
            { "dlg.cancel", "Отмена" },

            { "dlg.manual.title", "Добавить исключение" },
            { "dlg.manual.hint", "Имя процесса (например, cs2.exe):" },
            { "dlg.manual.browse", "Обзор..." },
            { "dlg.manual.file_title", "Выберите исполняемый файл" },
            { "dlg.manual.file_filter", "Программы (*.exe)|*.exe|Все файлы (*.*)|*.*" },

            { "error.unexpected", "Произошла непредвиденная ошибка ShakeCursor:\n{0}" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "app.subtitle", "Shake mouse pointer to locate it" },
            { "window.settings_title", "ShakeCursor — Settings" },
            { "status.active", "Active" },
            { "status.paused", "Paused" },
            { "tray.active_tooltip", "ShakeCursor — Active" },
            { "tray.paused_tooltip", "ShakeCursor — Paused" },
            { "tray.timed_pause_tooltip", "ShakeCursor — Paused ({0}m left)" },
            { "tray.status_timed_pause", "Paused · {0}m left" },
            { "tray.settings", "Settings…" },
            { "tray.preview", "Test effect" },
            { "tray.pause", "Pause" },
            { "tray.pause_for", "Pause for…" },
            { "tray.pause_15m", "15 minutes" },
            { "tray.pause_30m", "30 minutes" },
            { "tray.pause_1h", "1 hour" },
            { "tray.resume", "Resume" },
            { "tray.autostart", "Launch at startup" },
            { "tray.click_highlight", "Click highlight" },
            { "tray.check_updates", "Check for updates" },
            { "tray.update_available", "Update available ({0})" },
            { "tray.exit", "Exit" },
            { "lang.auto", "Auto" },
            { "lang.ru", "RU" },
            { "lang.en", "EN" },
            { "theme.auto", "Auto" },
            { "theme.dark", "Dark" },
            { "theme.light", "Light" },
            { "theme.tooltip", "Theme: {0} (click to switch)" },

            { "tab.general", "General" },
            { "tab.appearance", "Appearance" },
            { "tab.games", "Games" },

            { "card.general", "General" },
            { "card.system", "System" },
            { "card.hotkeys", "Locate & Hotkeys" },
            { "card.shortcuts", "Hotkeys (click to rebind)" },
            { "card.effects", "Visual Effects" },
            { "card.game_protection", "Game Protection" },
            { "general.autostart.title", "Launch at Windows startup" },
            { "general.autostart.sub", "Starts silently in the system tray" },
            { "general.fullscreen.title", "Auto-pause in fullscreen" },
            { "general.fullscreen.sub", "Stays out of the way in games, media players, and presentations" },
            { "general.fullscreen_browsers.title", "Allow in fullscreen browsers" },
            { "general.fullscreen_browsers.sub", "Keep working over fullscreen YouTube and web videos" },
            { "general.autogames.title", "Auto-detect games" },
            { "general.autogames.sub", "Steam, Epic, Riot, etc. — auto-adds to exclusions" },
            { "general.doublectrl.title", "Locate with double Ctrl" },
            { "general.doublectrl.sub", "Enlarges cursor right from the keyboard" },
            { "general.teleport.title", "Jump to adjacent monitor" },
            { "general.teleport.sub", "Moves and highlights cursor on the adjacent monitor" },
            { "general.quick_hotkeys.title", "Quick control hotkeys" },
            { "general.quick_hotkeys.sub", "Enables global hotkeys for pause and opening settings" },
            { "general.ring.title", "Locate pulse ring" },
            { "general.ring.sub", "Soft expanding accent ring when cursor enlarges" },
            { "general.spotlight.title", "Spotlight mode on locate" },
            { "general.spotlight.sub", "Softly dims the screen with a bright halo around the cursor" },
            { "general.crosshair.title", "Crosshair guides on locate" },
            { "general.crosshair.sub", "Subtle edge-to-edge guide lines for wide and multi-monitor setups" },
            { "general.click_highlight.title", "Click highlight (left / right)" },
            { "general.click_highlight.sub", "Soft click ripples — ideal for demos and recordings" },
            { "general.tray_icon.title", "Show tray icon" },
            { "general.tray_icon.sub", "When hidden, reopen via Ctrl + Alt + S or relaunching ShakeCursor" },
            { "general.locate_wake.title", "Locate after wake or display change" },
            { "general.locate_wake.sub", "Briefly highlights cursor after waking, unlocking, or plugging a monitor" },
            { "shortcut.shake.key", "Shake mouse" },
            { "shortcut.shake.desc", "Dynamically enlarges the cursor" },
            { "shortcut.doublectrl.key", "Double Ctrl" },
            { "shortcut.doublectrl.desc", "Locate cursor from the keyboard" },
            { "shortcut.teleport.key", "Ctrl + Alt + ← / →" },
            { "shortcut.teleport.desc", "Jump cursor to adjacent monitor" },
            { "shortcut.quick.key", "Ctrl + Alt + P / S" },
            { "shortcut.quick.desc", "Toggle pause / open settings" },
            { "hotkey.press_keys", "Press keys…" },
            { "hotkey.tooltip", "Click to rebind (Esc cancels, right-click resets)" },
            { "hotkey.pause_desc", "Pause / resume" },
            { "hotkey.settings_desc", "Open settings window" },
            { "hotkey.left_desc", "Jump to previous monitor" },
            { "hotkey.right_desc", "Jump to next monitor" },
            { "hotkey.conflict", "This shortcut is already assigned to another action." },

            { "card.appearance", "Appearance & Response" },
            { "banner.style.title", "Windows pointer style detected" },
            { "banner.style.sub", "Enlarges your active dark or colored Windows cursor" },
            { "banner.custom.title", "Custom cursor detected" },
            { "banner.custom.title_file", "Custom cursor detected ({0})" },
            { "banner.custom.sub", "Enlarges your actual custom cursor on shake" },
            { "banner.default.title", "Auto mode — standard Windows cursor" },
            { "banner.default.sub", "Custom cursors are detected automatically" },
            { "banner.test_hint", "Test" },
            { "slider.sensitivity", "Sensitivity" },
            { "slider.maxscale", "Max size" },
            { "slider.hold", "Hold duration" },
            { "slider.ring_color", "Ring color" },
            { "ring.sapphire", "Blue" },
            { "ring.white", "White" },
            { "ring.emerald", "Green" },
            { "ring.amber", "Orange" },
            { "ring.system", "System" },
            { "hold.fast", "Fast" },
            { "hold.mac", "Mac" },
            { "hold.long", "Long" },
            { "unit.sec", "s" },
            { "sens.low", "Low" },
            { "sens.mid", "Medium" },
            { "sens.high", "High" },

            { "card.exclusions", "Game & App Exclusions" },
            { "excl.empty", "Empty — games are added automatically or click \"Find games\"" },
            { "excl.auto_badge", "auto" },
            { "excl.scan", "Find games" },
            { "excl.running", "+ From running" },
            { "excl.manual", "+ Add manually" },

            { "footer.preview", "Test effect" },
            { "footer.close", "Close" },
            { "footer.updates", "Updates" },
            { "footer.profile", "Profile ▾" },
            { "profile.presets", "Style presets" },
            { "preset.mac", "macOS Classic" },
            { "preset.ultra", "Ultra Visible (multi-monitor)" },
            { "preset.presentation", "Presentation & Recording" },
            { "profile.export", "Export settings…" },
            { "profile.import", "Import settings…" },
            { "profile.reset", "Reset to defaults" },
            { "profile.export_title", "Export ShakeCursor settings" },
            { "profile.import_title", "Import ShakeCursor settings" },
            { "profile.file_filter", "ShakeCursor Settings (*.json)|*.json|All files (*.*)|*.*" },
            { "profile.export_ok", "Settings exported successfully." },
            { "profile.import_ok", "Settings imported successfully." },
            { "profile.import_err", "Could not import settings file:\n{0}" },
            { "profile.reset_confirm", "Reset all ShakeCursor settings to their defaults?" },
            { "profile.exit", "Exit ShakeCursor" },
            { "update.checking", "Checking…" },
            { "update.latest", "You have the latest version (v{0})." },
            { "update.available", "New version {0} is available!\nOpen the GitHub release page?" },
            { "update.unavailable", "Could not check for updates (no release published yet or offline)." },
            { "update.banner_text", "New version {0} is available" },
            { "update.download", "Download" },
            { "toast.auto_game_added", "Game {0} was automatically added to exclusions" },

            { "setup.title_install", "Install ShakeCursor" },
            { "setup.title_update", "Update ShakeCursor" },
            { "setup.subtitle", "Shake mouse pointer to locate · SystemFix" },
            { "setup.path_label", "Install location" },
            { "setup.opt_shortcut", "Create Start Menu shortcut" },
            { "setup.opt_autostart", "Launch at Windows startup" },
            { "setup.opt_launch", "Launch ShakeCursor when done" },
            { "setup.btn_install", "Install" },
            { "setup.btn_update", "Update" },
            { "setup.btn_cancel", "Cancel" },
            { "setup.done_install", "ShakeCursor installed successfully!" },
            { "setup.done_update", "ShakeCursor updated successfully!" },
            { "setup.error_title", "Installation Error" },
            { "uninstall.title", "Uninstall ShakeCursor" },
            { "uninstall.confirm", "Remove ShakeCursor from this computer?" },
            { "uninstall.remove_settings", "Also remove my settings and exclusions" },
            { "uninstall.btn_remove", "Uninstall" },
            { "uninstall.done", "ShakeCursor has been removed." },

            { "dlg.scan.title", "Discovered Games" },
            { "dlg.scan.hint", "Select the games to add to exclusions:" },
            { "dlg.scan.empty", "No new games found (or they are already excluded)." },
            { "dlg.scan.uncheck_all", "Uncheck all" },
            { "dlg.scan.check_all", "Check all" },
            { "dlg.scan.add_selected", "Add selected" },

            { "dlg.running.title", "Select a running application" },
            { "dlg.add", "Add" },
            { "dlg.cancel", "Cancel" },

            { "dlg.manual.title", "Add exclusion" },
            { "dlg.manual.hint", "Process name (e.g., cs2.exe):" },
            { "dlg.manual.browse", "Browse..." },
            { "dlg.manual.file_title", "Select executable" },
            { "dlg.manual.file_filter", "Programs (*.exe)|*.exe|All files (*.*)|*.*" },

            { "error.unexpected", "Unexpected ShakeCursor error:\n{0}" }
        };

        public static string ActiveLanguage
        {
            get { return _activeLanguage; }
        }

        public static string NormalizeLanguageSetting(string raw)
        {
            if (string.Equals(raw, "ru", StringComparison.OrdinalIgnoreCase))
            {
                return "ru";
            }
            if (string.Equals(raw, "en", StringComparison.OrdinalIgnoreCase))
            {
                return "en";
            }
            return "Auto";
        }

        public static string ResolveLanguage(string setting, string uiCultureTwoLetterIso)
        {
            string normalized = NormalizeLanguageSetting(setting);
            if (normalized == "ru")
            {
                return "ru";
            }
            if (normalized == "en")
            {
                return "en";
            }

            if (string.Equals(uiCultureTwoLetterIso, "ru", StringComparison.OrdinalIgnoreCase))
            {
                return "ru";
            }
            return "en";
        }

        public static void SetLanguage(string setting)
        {
            string iso = "en";
            try
            {
                iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            }
            catch
            {
                iso = "en";
            }

            _activeLanguage = ResolveLanguage(setting, iso);
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            Dictionary<string, string> primary = _activeLanguage == "ru" ? Ru : En;
            Dictionary<string, string> fallback = _activeLanguage == "ru" ? En : Ru;

            string value;
            if (primary.TryGetValue(key, out value))
            {
                return value;
            }
            if (fallback.TryGetValue(key, out value))
            {
                return value;
            }
            return key;
        }

        public static string F(string key, params object[] args)
        {
            string fmt = T(key);
            return string.Format(CultureInfo.InvariantCulture, fmt, args);
        }

        public static ICollection<string> GetKeys(string lang)
        {
            return string.Equals(lang, "ru", StringComparison.OrdinalIgnoreCase) ? Ru.Keys : En.Keys;
        }
    }
}
