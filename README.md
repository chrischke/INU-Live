# INU Live

**Exact translations with DeepL for the World of Warcraft addon [INU - Chat Translator](https://www.curseforge.com/projects/1917621).**

*[Deutsche Beschreibung weiter unten](#deutsch)*

INU translates foreign-language chat inside the game and works without this program. WoW addons cannot access the internet, though, so the built-in translation is a dictionary with grammar rules. INU Live is an optional Windows program that adds exact translations: it sends the text you choose to DeepL with **your own free API key** and hands the result back through the clipboard.

This is what the addon does on its own in a real raid chat, here with German as the native language (player name hidden):

![Raid chat: "brb bio while we fill", followed by the German translation in blue](images/addon-raid-chat.png)

And this is INU Live:

![Input field of INU Live with a text and its translation below](images/input-field-en.png)

## Download

**[Download the latest version](../../releases/latest)**, choose `INU-Live-…zip`, unpack it and start `INU Live.exe`. Nothing is installed.

**Windows will probably warn you** at the first start, because the program is not signed. Only continue if you downloaded it from this page. You can compare the SHA-256 checksum in the release notes, read the source code here, or build the program yourself.

**You need:** Windows 10 or 11, WoW Retail or WoW Forever with the addon INU, and a free DeepL API key.

**Versions:** The addon and the program have separate version numbers. INU Live 1.0.0 works with INU 1.0.1 and later.

## Set up

1. Create a DeepL API key: sign up for the free **DeepL API** plan at [deepl.com](https://www.deepl.com/pro-api) (a normal translator account is not enough). DeepL may ask for a credit card; check that the price really is 0 before the last click. Then copy the key from [API Keys & Limits](https://www.deepl.com/your-account/keys). Keys of the free plan end with `:fx`.
2. Open the settings of INU Live (gear in the input field, or right-click the INU icon next to the clock), paste the key, click **Test**, then **Save**.
3. Hide the input field with **–**. The program stays next to the clock and must be running while you play.

![Settings of INU Live](images/settings-en.png)

Never share your key with anyone.

## Use

**In the addon** (`/inu`): since INU 1.4.0, first click the gear at the top of the window and tick **Use INU Live (more exact with DeepL)**. You only need to do this once. Then click **[more exact]** or **[translate]** next to a message, or press **Enter** after typing your own text. Then press **Ctrl+C**, wait about a second and press **Ctrl+V**.

**With the input field:** press **Ctrl+Shift+D** and type your text. The translation appears below it. **Enter** copies it and takes you back to the game, where you paste it into the chat with **Ctrl+V**.

INU Live cannot translate messages from others during running Mythic+ keystones, boss fights and PvP, because the game hides chat from addons there.

## Planned

Google Translate as a second service, also with your own free API key. Google currently includes 500,000 free characters per month. Version 1.0.0 does not include this yet, it uses only DeepL.

## What it does and does not do

- It reacts only to requests of the addon in the clipboard (they start with `#CDL?`) and to text you type into its input field. It leaves all other clipboard content alone.
- It does not read files or memory of the game, changes nothing in the game and presses no keys there. You paste and send every message yourself.
- It contacts only DeepL. There are no ads, no statistics and no automatic updates.
- Your key is stored in `%APPDATA%\INULive`, encrypted with your Windows account.
- A daily limit protects your DeepL character credit.

## Privacy

Texts you translate are sent to DeepL, without the name of the sender. Names inside the text are sent along. The input field already sends your text while you type; you can turn that off in the settings.

**According to its terms, DeepL may store texts from the free API permanently.** Do not translate personal or confidential messages with it. See the [DeepL terms](https://www.deepl.com/en/pro-license).

## Disclaimer

INU Live is a private project. It is not affiliated with, endorsed or checked by Blizzard Entertainment, DeepL or CurseForge. We do not know of any explicit statement by Blizzard about programs like this. You use it at your own risk.

## Remove it

Untick **Start with Windows** in the settings if you turned it on, quit the program next to the clock, then delete `INU Live.exe` and the folder `%APPDATA%\INULive`.

## Build it yourself

`build.ps1` creates `INU Live.exe` with the compiler that comes with Windows. No other tools are needed:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1 -Test -Out <folder>` builds and runs the tests. The comments in the source code are in German.

## License

Free for personal use, source code published for transparency. Details are in [LICENSE.txt](LICENSE.txt).

---

# Deutsch

**Genaue Übersetzungen mit DeepL für das WoW-Addon [INU - Chat Translator](https://www.curseforge.com/projects/1917621).**

INU übersetzt fremdsprachigen Chat im Spiel und funktioniert auch ohne dieses Programm. WoW-Addons dürfen aber nicht ins Internet, deshalb arbeitet die eingebaute Übersetzung mit einem Wörterbuch und Grammatikregeln. INU Live ist ein optionales Windows-Programm für genaue Übersetzungen: Es schickt den Text, den du auswählst, mit **deinem eigenen kostenlosen API-Schlüssel** an DeepL und gibt das Ergebnis über die Zwischenablage zurück.

So arbeitet das Addon allein in einem echten Raid-Chat (Spielername abgedeckt):

![Schlachtzug-Chat: „brb bio while we fill“, dahinter in Blau die deutsche Übersetzung](images/addon-raid-chat.png)

Und das ist INU Live:

![Schreibfeld von INU Live mit Text und Übersetzung darunter](images/input-field-de.png)

## Herunterladen

**[Neueste Version herunterladen](../../releases/latest)**, dort `INU-Live-…zip` wählen, entpacken und `INU Live.exe` starten. Installiert wird nichts.

**Windows warnt dich beim ersten Start wahrscheinlich**, weil das Programm nicht signiert ist. Mach nur weiter, wenn du es von dieser Seite hast. Du kannst die Prüfsumme (SHA-256) aus den Versionshinweisen vergleichen, den Quellcode hier lesen oder das Programm selbst bauen.

**Du brauchst:** Windows 10 oder 11, WoW Retail oder WoW Forever mit dem Addon INU und einen kostenlosen DeepL-API-Schlüssel.

**Versionen:** Addon und Programm haben eigene Versionsnummern. INU Live 1.0.0 passt zu INU ab Version 1.0.1.

## Einrichten

1. DeepL-API-Schlüssel anlegen: Melde dich bei [deepl.com](https://www.deepl.com/pro-api) für die kostenlose **DeepL API** an (ein normales Übersetzer-Konto reicht nicht). DeepL fragt vielleicht nach einer Kreditkarte; prüfe vor dem letzten Klick, dass wirklich 0 € dasteht. Kopiere dann den Schlüssel unter [API Keys & Limits](https://www.deepl.com/your-account/keys). Schlüssel des kostenlosen Tarifs enden auf `:fx`.
2. Öffne die Einstellungen von INU Live (Zahnrad im Schreibfeld oder Rechtsklick auf das INU-Symbol neben der Uhr), füge den Schlüssel ein, klicke auf **Testen** und dann auf **Speichern**.
3. Blende das Schreibfeld mit **–** aus. Das Programm bleibt neben der Uhr und muss beim Spielen laufen.

Gib deinen Schlüssel nie weiter.

## Benutzen

**Im Addon** (`/inu`): Klicke seit INU 1.4.0 zuerst oben im Fenster auf das Zahnrad und setze den Haken bei **INU Live nutzen (genauer mit DeepL)**. Das ist nur einmal nötig. Klicke dann bei einer Nachricht auf **[genauer]** oder **[übersetzen]** oder drücke nach deinem eigenen Text **Enter**. Drücke dann **Strg+C**, warte etwa eine Sekunde und drücke **Strg+V**.

**Mit dem Schreibfeld:** Drücke **Strg+Umschalt+D** und tippe deinen Text. Die Übersetzung erscheint darunter. **Enter** kopiert sie und bringt dich zurück ins Spiel, dort fügst du sie mit **Strg+V** in den Chat ein.

Im laufenden Mythisch+-Schlüssel, Bosskampf und PvP kann INU Live Nachrichten von anderen nicht übersetzen, weil das Spiel den Chat dort vor Addons verbirgt.

## Geplant

Der Google Übersetzer als zweiter Dienst, ebenfalls mit deinem eigenen kostenlosen API-Schlüssel. Google bietet derzeit 500.000 kostenlose Zeichen im Monat. In Version 1.0.0 ist das noch nicht enthalten, sie nutzt nur DeepL.

## Was es tut und nicht tut

- Es reagiert nur auf Anfragen des Addons in der Zwischenablage (sie beginnen mit `#CDL?`) und auf Text, den du in sein Schreibfeld tippst. Alles andere in der Zwischenablage bleibt unberührt.
- Es liest keine Dateien und keinen Speicher des Spiels, verändert nichts im Spiel und drückt dort keine Tasten. Einfügen und Abschicken machst du selbst.
- Es verbindet sich nur mit DeepL. Es gibt keine Werbung, keine Statistik und keine automatischen Updates.
- Dein Schlüssel liegt in `%APPDATA%\INULive`, verschlüsselt mit deinem Windows-Konto.
- Ein Tageslimit schützt dein DeepL-Zeichenguthaben.

## Datenschutz

Texte, die du übersetzen lässt, gehen an DeepL, und zwar ohne den Namen des Absenders. Namen im Text selbst werden mitgeschickt. Das Schreibfeld schickt deinen Text schon beim Tippen; das lässt sich in den Einstellungen abschalten.

**DeepL darf Texte aus der kostenlosen API laut seinen Bedingungen dauerhaft speichern.** Übersetze damit keine persönlichen oder vertraulichen Nachrichten. Siehe [Bedingungen von DeepL](https://www.deepl.com/en/pro-license).

## Hinweis

INU Live ist ein privates Projekt. Es gehört nicht zu Blizzard Entertainment, DeepL oder CurseForge und wurde von ihnen weder geprüft noch empfohlen. Eine ausdrückliche Aussage von Blizzard zu solchen Programmen ist uns nicht bekannt. Du benutzt es auf eigene Verantwortung.

## Entfernen

Nimm in den Einstellungen den Haken bei **Mit Windows starten** heraus, falls er gesetzt ist, beende das Programm neben der Uhr und lösche `INU Live.exe` und den Ordner `%APPDATA%\INULive`.
