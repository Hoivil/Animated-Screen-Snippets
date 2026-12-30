using System;
using System.Collections.Generic;

namespace AnimatedScreenSnippets
{
    internal static class UiStrings
    {
        internal sealed class LangInfo
        {
            public string Code;
            public string Name;
            public LangInfo(string code, string name) { Code = code; Name = name; }
        }

        public static readonly LangInfo[] SupportedLanguages = new LangInfo[]
        {
            new LangInfo("en", "English"),
            new LangInfo("ru", "Русский"),
            new LangInfo("es", "Español"),
            new LangInfo("pt-BR", "Português (Brasil)"),
            new LangInfo("zh-CN", "简体中文"),
            new LangInfo("de", "Deutsch"),
            new LangInfo("fr", "Français"),
            new LangInfo("ja", "日本語"),
            new LangInfo("ko", "한국어"),
            new LangInfo("tr", "Türkçe")
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"tray.start", "Start recording (select area)"},
            {"tray.stop", "Stop recording"},
            {"tray.openFolder", "Open output folder"},
            {"tray.settings", "Settings..."},
            {"tray.quit", "Quit"},
            {"tray.tipIdle", "AnimatedScreenSnippets ({0})"},
            {"tray.tipRecording", "Recording... ({0} to stop)"},
            {"balloon.runningTitle", "AnimatedScreenSnippets is running"},
            {"balloon.runningBody", "Press {0} to select an area and record a snippet."},
            {"balloon.savedTitle", "Snippet saved"},
            {"msg.alreadyRunning", "AnimatedScreenSnippets is already running."},
            {"msg.alreadyRunningTitle", "AnimatedScreenSnippets"},
            {"msg.folderMissing", "Output folder not found:\n{0}\n\nOpen Settings to choose another folder?"},
            {"msg.stopBeforeSettings", "Stop recording before changing settings."},
            {"msg.startFailed", "Could not start recording: {0}"},
            {"msg.saveFailed", "Could not save recording: {0}"},
            {"msg.iconNotFound", "Icon file not found:\n{0}"},
            {"msg.iconTooLarge", "Icon file is too large (max 5 MB)."},
            {"msg.iconChooseIco", "Please choose a .ico file."},
            {"msg.iconInvalid", "That icon file appears invalid."},
            {"msg.iconLoadFailed", "Could not load that icon file. Please choose a valid .ico."},
            {"settings.title", "AnimatedScreenSnippets Settings"},
            {"settings.language", "Language:"},
            {"settings.hotkey", "Record hotkey:"},
            {"settings.hotkeyHint", "Click the box and press a key combo (e.g. Ctrl+Shift+R)."},
            {"settings.captureCursor", "Record mouse cursor"},
            {"settings.clickEffects", "Show mouse click effects"},
            {"settings.fps", "Recording FPS:"},
            {"settings.fpsHint", "30 fps is a good default. 60 fps = smoother but larger files."},
            {"settings.maxTime", "Max recording time:"},
            {"settings.seconds", "seconds"},
            {"settings.maxTimeHint", "Auto-stops capturing at this limit (you can still save)."},
            {"settings.scale", "Scale:"},
            {"settings.scaleHint", "Smaller scale = smaller file (recorded in lower resolution)."},
            {"settings.colors", "GIF colors:"},
            {"settings.colorsHint", "Fewer colors = smaller file (can look worse)."},
            {"settings.encoder", "Encoder:"},
            {"settings.palette", "Palette:"},
            {"settings.paletteHint", "Custom encoder only. Per-frame may flicker."},
            {"settings.encoderHint", "GDI+ is simpler but usually larger/less efficient."},
            {"settings.sound", "Notification sound:"},
            {"settings.output", "Output folder:"},
            {"settings.outputHint", "Choose where recordings are saved."},
            {"settings.showAdvanced", "Show advanced options"},
            {"settings.save", "Save"},
            {"settings.cancel", "Cancel"},
            {"settings.test", "Test"},
            {"settings.browse", "Browse..."},
            {"settings.default", "Default"},
            {"settings.advanced", "Advanced"},
            {"settings.trayIcon", "Tray icon (.ico):"},
            {"settings.trayIconHint", "Choose a .ico file for tray icon (and shortcut icon)."},
            {"settings.invalidIcon", "Invalid tray icon file."},
            {"settings.chooseOutputTitle", "Choose output folder for recordings"},
            {"settings.chooseIconTitle", "Choose tray icon (.ico)"},
            {"overlay.hint", "Drag to select a rectangle to record. Esc to cancel."},
            {"overlay.hintAlt", "Tip: you can hold the move key (Alt by default) and drag inside the frame while recording to move it."},
            {"overlay.hintFolder", "Tip: you can change the output folder in Settings."},
            {"overlay.hintCurrent", "Current settings: {0} fps, {1}% scale, {2} encoder, dithering {3}, palette {4}"},
            {"overlay.hintMaxTime", "Current maximum recording time: {0} s"},
            {"overlay.hintFolderCurrent", "Current folder: \"{0}\""},
            {"overlay.hintMouse", "Tip: you can toggle mouse cursor recording on/off in Settings."},
            {"overlay.moveHint", "You can move the frame while recording.\nHold the move key and drag inside the recording area."},
            {"warn.title", "AnimatedScreenSnippets - Large area warning"},
            {"warn.body", "Large recording area selected:\n{0} x {1} ({2:F2} MP)\nFPS: {3}\n\nThis can use a lot of RAM and make a large file.\nConsider lowering FPS or choosing a smaller area."},
            {"warn.continue", "Continue anyway"},
            {"warn.lowerFps", "Lower FPS to 5"},
            {"warn.cancel", "Cancel"},
            {"overlay.stopHint", "Enter or {1} = save  |  Esc = cancel  |  {0} = stop/save  |  Hold move key + drag to move"},
            {"overlay.idleHint", "Press {0} or {1} to record. Drag green corners to resize. Esc to close."},
            {"overlay.standbyTitle", "Frame ready"},
            {"overlay.standbyHint", "Press {0} or {1} to record   •   Esc to close"},
            {"btn.stopSave.rec", "Stop and save"},
            {"btn.stopSave.idle", "Record"},
            {"btn.discard", "Stop and discard"},
            {"btn.settings", "Settings"},
            {"btn.redraw", "Redraw frame"},
            {"btn.close", "Close frame"},
        };

        private static readonly Dictionary<string, string> Ru = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"tray.start", "Начать запись (выбрать область)"},
            {"tray.stop", "Остановить запись"},
            {"tray.openFolder", "Открыть папку сохранения"},
            {"tray.settings", "Настройки..."},
            {"tray.quit", "Выход"},
            {"tray.tipIdle", "AnimatedScreenSnippets ({0})"},
            {"tray.tipRecording", "Запись... ({0} стоп)"},
            {"balloon.runningTitle", "AnimatedScreenSnippets запущен"},
            {"balloon.runningBody", "Нажмите {0}, чтобы выбрать область и записать сниппет."},
            {"balloon.savedTitle", "Сниппет сохранён"},
            {"msg.alreadyRunning", "AnimatedScreenSnippets уже запущен."},
            {"msg.alreadyRunningTitle", "AnimatedScreenSnippets"},
            {"msg.folderMissing", "Папка сохранения не найдена:\n{0}\n\nОткрыть настройки, чтобы выбрать другую папку?"},
            {"msg.stopBeforeSettings", "Остановите запись перед изменением настроек."},
            {"msg.startFailed", "Не удалось начать запись: {0}"},
            {"msg.saveFailed", "Не удалось сохранить запись: {0}"},
            {"msg.iconNotFound", "Файл иконки не найден:\n{0}"},
            {"msg.iconTooLarge", "Файл иконки слишком большой (макс. 5 МБ)."},
            {"msg.iconChooseIco", "Пожалуйста, выберите файл .ico."},
            {"msg.iconInvalid", "Этот файл иконки повреждён или не подходит."},
            {"msg.iconLoadFailed", "Не удалось загрузить файл иконки. Выберите корректный .ico."},
            {"settings.title", "Настройки AnimatedScreenSnippets"},
            {"settings.language", "Язык:"},
            {"settings.hotkey", "Горячая клавиша:"},
            {"settings.hotkeyHint", "Нажмите на поле и введите сочетание (например Ctrl+Shift+R)."},
            {"settings.captureCursor", "Записывать курсор мыши"},
            {"settings.clickEffects", "Показывать эффекты кликов мыши"},
            {"settings.fps", "FPS записи:"},
            {"settings.fpsHint", "30 fps — хороший вариант. 60 fps = плавнее, но файл больше."},
            {"settings.maxTime", "Макс. время записи:"},
            {"settings.seconds", "сек."},
            {"settings.maxTimeHint", "Запись автоматически остановится на этом лимите (можно сохранить)."},
            {"settings.scale", "Масштаб:"},
            {"settings.scaleHint", "Меньше масштаб = меньше файл (запись в меньшем разрешении)."},
            {"settings.colors", "Цвета GIF:"},
            {"settings.colorsHint", "Меньше цветов = меньше файл (но качество хуже)."},
            {"settings.encoder", "Кодировщик:"},
            {"settings.palette", "Палитра:"},
            {"settings.paletteHint", "Только для Custom. Per-frame может мерцать."},
            {"settings.encoderHint", "GDI+ проще, но обычно даёт больший/менее эффективный файл."},
            {"settings.sound", "Звук уведомления:"},
            {"settings.output", "Папка сохранения:"},
            {"settings.outputHint", "Выберите, куда сохранять записи."},
            {"settings.showAdvanced", "Показать дополнительные настройки"},
            {"settings.save", "Сохранить"},
            {"settings.cancel", "Отмена"},
            {"settings.test", "Тест"},
            {"settings.browse", "Обзор..."},
            {"settings.default", "По умолчанию"},
            {"settings.advanced", "Дополнительно"},
            {"settings.trayIcon", "Иконка в трее (.ico):"},
            {"settings.trayIconHint", "Выберите .ico файл для иконки в трее (и ярлыка)."},
            {"settings.invalidIcon", "Некорректный файл иконки трея."},
            {"settings.chooseOutputTitle", "Выберите папку для сохранения записей"},
            {"settings.chooseIconTitle", "Выберите иконку трея (.ico)"},
            {"overlay.hint", "Выделите область экрана для записи. Esc — отмена."},
            {"overlay.hintAlt", "Подсказка: во время записи можно удерживать клавишу перемещения (по умолчанию Alt) и перетаскивать рамку мышью."},
            {"overlay.hintFolder", "Подсказка: папку сохранения можно изменить в настройках."},
            {"overlay.hintCurrent", "Текущие настройки: {0} fps, масштаб {1}%, энкодер {2}, дизеринг {3}, палитра {4}"},
            {"overlay.hintMaxTime", "Текущее максимальное время записи: {0} с"},
            {"overlay.hintFolderCurrent", "Текущая папка: \"{0}\""},
            {"overlay.hintMouse", "Подсказка: запись курсора мыши можно включить/выключить в Настройках."},
            {"overlay.moveHint", "Вы можете перемещать рамку во время записи.\nУдерживайте клавишу перемещения и перетаскивайте рамку внутри области."},
            {"warn.title", "AnimatedScreenSnippets - Предупреждение о большой области"},
            {"warn.body", "Выбрана большая область записи:\n{0} x {1} ({2:F2} MP)\nFPS: {3}\n\nЭто может использовать много памяти и создать большой файл.\nПодумайте о меньшем FPS или меньшей области."},
            {"warn.continue", "Продолжить"},
            {"warn.lowerFps", "Снизить FPS до 5"},
            {"warn.cancel", "Отмена"},
            {"overlay.stopHint", "Enter или {1} = сохранить  |  Esc = отмена  |  {0} = стоп/сохранить  |  клавиша перемещения + перетащить"},
            {"overlay.idleHint", "Нажмите {0} или {1} для записи. Тяните зелёные углы для изменения размера. Esc — закрыть."},
            {"overlay.standbyTitle", "Рамка готова"},
            {"overlay.standbyHint", "Нажмите {0} или {1} для записи   •   Esc — закрыть"},
            {"btn.stopSave.rec", "Остановить и сохранить"},
            {"btn.stopSave.idle", "Записать"},
            {"btn.discard", "Остановить без сохранения"},
            {"btn.settings", "Настройки"},
            {"btn.redraw", "Выбрать область заново"},
            {"btn.close", "Закрыть рамку"},
        };

        private static Dictionary<string, Dictionary<string, string>> _extra;

        private static Dictionary<string, Dictionary<string, string>> GetExtra()
        {
            if (_extra != null) return _extra;
            var d = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            // Minimal core translations for recommended languages; missing keys fall back to English.
            Action<string,string,string> A = null;
            Func<string, Dictionary<string,string>> L = (code) => { Dictionary<string,string> x; if(!d.TryGetValue(code,out x)){x=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); d[code]=x;} return x; };
            A = (code,key,val) => { L(code)[key]=val; };

            string[] langs = new string[] { "es","pt-BR","zh-CN","de","fr","ja","ko","tr" };
            // Common keys
            foreach (string code in langs) {
                if (code=="es") {
                    A(code,"tray.start","Iniciar grabación (seleccionar área)"); A(code,"tray.stop","Detener grabación"); A(code,"tray.openFolder","Abrir carpeta de salida"); A(code,"tray.settings","Configuración..."); A(code,"tray.quit","Salir");
                    A(code,"balloon.savedTitle","Recorte guardado"); A(code,"msg.saveFailed","No se pudo guardar la grabación: {0}"); A(code,"settings.title","Configuración de AnimatedScreenSnippets"); A(code,"settings.language","Idioma:"); A(code,"settings.save","Guardar"); A(code,"settings.cancel","Cancelar"); A(code,"settings.browse","Examinar..."); A(code,"settings.test","Probar");
                } else if (code=="pt-BR") {
                    A(code,"tray.start","Iniciar gravação (selecionar área)"); A(code,"tray.stop","Parar gravação"); A(code,"tray.openFolder","Abrir pasta de saída"); A(code,"tray.settings","Configurações..."); A(code,"tray.quit","Sair");
                    A(code,"balloon.savedTitle","Trecho salvo"); A(code,"msg.saveFailed","Não foi possível salvar a gravação: {0}"); A(code,"settings.title","Configurações do AnimatedScreenSnippets"); A(code,"settings.language","Idioma:"); A(code,"settings.save","Salvar"); A(code,"settings.cancel","Cancelar"); A(code,"settings.browse","Procurar..."); A(code,"settings.test","Testar");
                } else if (code=="zh-CN") {
                    A(code,"tray.start","开始录制（选择区域）"); A(code,"tray.stop","停止录制"); A(code,"tray.openFolder","打开输出文件夹"); A(code,"tray.settings","设置..."); A(code,"tray.quit","退出");
                    A(code,"balloon.savedTitle","片段已保存"); A(code,"msg.saveFailed","无法保存录制：{0}"); A(code,"settings.title","AnimatedScreenSnippets 设置"); A(code,"settings.language","语言："); A(code,"settings.save","保存"); A(code,"settings.cancel","取消"); A(code,"settings.browse","浏览..."); A(code,"settings.test","测试");
                } else if (code=="de") {
                    A(code,"tray.start","Aufnahme starten (Bereich auswählen)"); A(code,"tray.stop","Aufnahme stoppen"); A(code,"tray.openFolder","Ausgabeordner öffnen"); A(code,"tray.settings","Einstellungen..."); A(code,"tray.quit","Beenden");
                    A(code,"balloon.savedTitle","Snippet gespeichert"); A(code,"msg.saveFailed","Aufnahme konnte nicht gespeichert werden: {0}"); A(code,"settings.title","AnimatedScreenSnippets – Einstellungen"); A(code,"settings.language","Sprache:"); A(code,"settings.save","Speichern"); A(code,"settings.cancel","Abbrechen"); A(code,"settings.browse","Durchsuchen..."); A(code,"settings.test","Test");
                } else if (code=="fr") {
                    A(code,"tray.start","Démarrer l'enregistrement (sélectionner une zone)"); A(code,"tray.stop","Arrêter l'enregistrement"); A(code,"tray.openFolder","Ouvrir le dossier de sortie"); A(code,"tray.settings","Paramètres..."); A(code,"tray.quit","Quitter");
                    A(code,"balloon.savedTitle","Extrait enregistré"); A(code,"msg.saveFailed","Impossible d'enregistrer : {0}"); A(code,"settings.title","Paramètres d'AnimatedScreenSnippets"); A(code,"settings.language","Langue :"); A(code,"settings.save","Enregistrer"); A(code,"settings.cancel","Annuler"); A(code,"settings.browse","Parcourir..."); A(code,"settings.test","Tester");
                } else if (code=="ja") {
                    A(code,"tray.start","録画開始（範囲を選択）"); A(code,"tray.stop","録画停止"); A(code,"tray.openFolder","保存先フォルダを開く"); A(code,"tray.settings","設定..."); A(code,"tray.quit","終了");
                    A(code,"balloon.savedTitle","スニペットを保存しました"); A(code,"msg.saveFailed","録画を保存できませんでした: {0}"); A(code,"settings.title","AnimatedScreenSnippets 設定"); A(code,"settings.language","言語:"); A(code,"settings.save","保存"); A(code,"settings.cancel","キャンセル"); A(code,"settings.browse","参照..."); A(code,"settings.test","テスト");
                } else if (code=="ko") {
                    A(code,"tray.start","녹화 시작 (영역 선택)"); A(code,"tray.stop","녹화 중지"); A(code,"tray.openFolder","출력 폴더 열기"); A(code,"tray.settings","설정..."); A(code,"tray.quit","종료");
                    A(code,"balloon.savedTitle","스니펫 저장됨"); A(code,"msg.saveFailed","녹화를 저장할 수 없습니다: {0}"); A(code,"settings.title","AnimatedScreenSnippets 설정"); A(code,"settings.language","언어:"); A(code,"settings.save","저장"); A(code,"settings.cancel","취소"); A(code,"settings.browse","찾아보기..."); A(code,"settings.test","테스트");
                } else if (code=="tr") {
                    A(code,"tray.start","Kaydı başlat (alan seç)"); A(code,"tray.stop","Kaydı durdur"); A(code,"tray.openFolder","Çıkış klasörünü aç"); A(code,"tray.settings","Ayarlar..."); A(code,"tray.quit","Çıkış");
                    A(code,"balloon.savedTitle","Snippet kaydedildi"); A(code,"msg.saveFailed","Kayıt kaydedilemedi: {0}"); A(code,"settings.title","AnimatedScreenSnippets Ayarları"); A(code,"settings.language","Dil:"); A(code,"settings.save","Kaydet"); A(code,"settings.cancel","İptal"); A(code,"settings.browse","Gözat..."); A(code,"settings.test","Test");
                }
            }
            _extra = d;
            return _extra;
        }

        public static string T(string lang, string key)
        {
            if (string.IsNullOrEmpty(lang)) lang = "en";
            if (string.Equals(lang, "ru", StringComparison.OrdinalIgnoreCase))
            {
                string value;
                if (Ru.TryGetValue(key, out value)) return value;
                if (En.TryGetValue(key, out value)) return value;
                return key;
            }
            if (!string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase))
            {
                Dictionary<string, Dictionary<string, string>> extra = GetExtra();
                Dictionary<string, string> dict;
                if (extra.TryGetValue(lang, out dict))
                {
                    string v;
                    if (dict.TryGetValue(key, out v)) return v;
                }
                // fallback to English
                string en;
                if (En.TryGetValue(key, out en)) return en;
                return key;
            }
            {
                string value;
                if (En.TryGetValue(key, out value)) return value;
                return key;
            }
        }
    }
}