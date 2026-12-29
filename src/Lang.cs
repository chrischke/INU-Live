using System.Collections.Generic;
using System.Globalization;

namespace INULive
{
    // Sprache der Oberfläche. Die deutschen Texte stehen im Code und dienen hier als Schlüssel.
    public static class Lang
    {
        public static string Ui = OfWindows(); // "de" oder "en"; wird beim Start aus den Einstellungen gesetzt

        public static string OfWindows() { return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "de" : "en"; }
        public static string T(string german) { string t; return Ui == "en" && English.TryGetValue(german, out t) ? t : german; }

        public static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            {"Schreibfeld ein-/ausblenden", "Show/hide the input field"},
            {"Bitte zuerst in den Einstellungen den DeepL-Schlüssel eintragen.", "Please enter your DeepL key in the settings first."},
            {"Zum Verschieben hier ziehen", "Drag here to move"},
            {"Enter übersetzt und kopiert, dann im Chat Strg+V · heute ", "Enter translates and copies, then Ctrl+V in chat · today "},
            {"Enter kopiert die Übersetzung, dann im Chat Strg+V · heute ", "Enter copies the translation, then Ctrl+V in chat · today "},
            {"Zu lang für eine Chatzeile: ", "Too long for one chat line: "},
            {"Tageslimit fast erreicht. Übersetzt wird jetzt erst mit Enter.", "Daily limit almost reached. Translation now only happens with Enter."},
            {"Im Schreibfeld schon beim Tippen übersetzen (braucht mehr DeepL-Zeichen)", "Translate in the input field while typing (uses more DeepL characters)"},
            {"Läuft im Hintergrund weiter. Strg+Umschalt+D oder das Symbol neben der Uhr holt das Schreibfeld zurück.", "Keeps running in the background. Ctrl+Shift+D or the icon next to the clock brings the input field back."},
            {"Gilt für das Schreibfeld. Im Spiel stellst du sie in den Optionen des Addons ein.", "Applies to the input field. In the game you set it in the addon options."},
            {"Deckkraft des Schreibfelds", "Opacity of the input field"},
            {"Diese Anfrage kann das Programm nicht übersetzen.", "The program cannot translate this request."},
            {"Tageslimit erreicht. Es lässt sich in den Einstellungen erhöhen.", "Daily limit reached. You can raise it in the settings."},
            {"Im Programm ist noch kein Übersetzungsdienst eingetragen.", "No DeepL key has been entered in the program yet."},
            {"Tageslimit erreicht. Es lässt sich im Programm erhöhen.", "Daily limit reached. You can raise it in the program."},
            {"Das alte Programm Chat Dolmetscher Live läuft noch. Beende es mit einem Rechtsklick auf das goldene D neben der Uhr und starte dann INU Live noch einmal.", "The old program Chat Dolmetscher Live is still running. Quit it with a right-click on the golden D next to the clock, then start INU Live again."},
            {"INU Live läuft schon. Du findest es als Symbol rechts unten neben der Uhr.", "INU Live is already running. You find its icon at the bottom right next to the clock."},
            {"Unerwarteter Fehler:\n", "Unexpected error:\n"},
            {"Keine Verbindung zum Übersetzungsdienst.", "No connection to the translation service."},
            {"Der Übersetzungsdienst antwortet nicht.", "The translation service does not answer."},
            {"DeepL lehnt den Schlüssel ab. Bitte in den Einstellungen prüfen.", "DeepL rejects the key. Please check it in the settings."},
            {"Das DeepL-Zeichenguthaben ist aufgebraucht.", "Your DeepL character credit is used up."},
            {"DeepL ist gerade überlastet. Versuch es gleich noch einmal.", "DeepL is overloaded right now. Please try again in a moment."},
            {"DeepL meldet Fehler ", "DeepL reports error "},
            {"DeepL hat unvollständig geantwortet.", "DeepL sent an incomplete answer."},
            {"Einstellungen", "Settings"},
            {"Beenden", "Quit"},
            {"Ausblenden. Das Programm übersetzt im Hintergrund weiter für das Addon.", "Hide. The program keeps translating for the addon in the background."},
            {"Sprache, in die du schreibst", "Language you write to"},
            {"Übersetzen", "Translate"},
            {"Übersetzen und in die Zwischenablage legen (Enter)", "Translate and copy to the clipboard (Enter)"},
            {"Läuft im Hintergrund. Im Spiel /inu eingeben.", "Running in the background. Type /inu in the game."},
            {"Dein Text auf ", "Your text in "},
            {". Strg+Umschalt+D springt hierher.", ". Ctrl+Shift+D jumps here."},
            {" Zeichen", " characters"},
            {" · Tastenkürzel ist belegt", " · shortcut is taken"},
            {"Die Zwischenablage ist belegt. Drücke bitte noch einmal Enter.", "The clipboard is busy. Please press Enter again."},
            {"Kopiert, aber zu lang für eine Chatzeile: ", "Copied, but too long for one chat line: "},
            {" von 255 Bytes", " of 255 bytes"},
            {"Kopiert, jetzt im Chat Strg+V drücken", "Copied, now press Ctrl+V in the chat"},
            {"INU Live – Einstellungen", "INU Live – Settings"},
            {"Übersetzungsdienst: DeepL (kostenlos)", "Translation service: DeepL (free)"},
            {"Schlüssel im Browser holen", "Get key in browser"},
            {"Testen", "Test"},
            {"Übersetzt einen kurzen Beispielsatz", "Translates a short example sentence"},
            {"Meine Muttersprache", "My native language"},
            {"Sonstiges", "Other"},
            {"Tageslimit in Zeichen (schützt vor überraschenden Kosten)", "Daily limit in characters (saves your DeepL credit)"},
            {"Mit Windows starten und neben der Uhr auf WoW warten", "Start with Windows and wait for WoW next to the clock"},
            {"Der Start mit Windows ließ sich nicht ändern: ", "Could not change the start with Windows: "},
            {"Abbrechen", "Cancel"},
            {"Speichern", "Save"},
            {"Schließen", "Close"},
            {"API-Schlüssel (gespeichert; zum Ändern einfach einen neuen einfügen)", "API key (saved; to change it, just paste a new one)"},
            {"API-Schlüssel (endet auf :fx)", "API key (ends with :fx)"},
            {"Bitte einen API-Schlüssel eintragen.", "Please enter an API key."},
            {"Das ist kein Schlüssel für das kostenlose DeepL. Der endet auf :fx.", "This is not a key for the free DeepL. Those end with :fx."},
            {"Das Tageslimit muss eine Zahl sein.", "The daily limit must be a number."},
            {"Teste …", "Testing …"},
            {"Funktioniert: ", "It works: "},
            {"Deutsch", "German"},
            {"Englisch", "English"},
            {"Französisch", "French"},
            {"Spanisch", "Spanish"},
            {"Italienisch", "Italian"},
            {"Portugiesisch", "Portuguese"},
            {"Polnisch", "Polish"},
            {"Türkisch", "Turkish"},
            {"Russisch", "Russian"},
            {"Ukrainisch", "Ukrainian"},
            {"Chinesisch", "Chinese"},
            {"Koreanisch", "Korean"},
            {"Japanisch", "Japanese"},
        };
    }
}
