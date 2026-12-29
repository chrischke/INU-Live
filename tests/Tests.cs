using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using INULive;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

static class Tests
{
    static int ok, bad;
    static void Is(string name, object got, object want) { if (Equals(got, want)) ok++; else { bad++; Console.WriteLine("FEHLER " + name + "\n   erhalten: " + got + "\n   erwartet: " + want); } }

    // Nachgebauter Dienst: antwortet im Format von DeepL
    class Fake
    {
        public readonly string Url; public int Status = 200, Delay = 0; public bool Short;
        public readonly List<string> Bodies = new List<string>(); public string Auth, Path;
        public Fake(int port)
        {
            Url = "http://localhost:" + port; var l = new HttpListener(); l.Prefixes.Add(Url + "/"); l.Start();
            new Thread(() => { while (true) Handle(l.GetContext()); }) { IsBackground = true }.Start();
        }
        void Handle(HttpListenerContext c)
        {
            string body = new StreamReader(c.Request.InputStream, Encoding.UTF8).ReadToEnd();
            lock (Bodies) Bodies.Add(body); if (Delay > 0) Thread.Sleep(Delay);
            Auth = c.Request.Headers["Authorization"]; Path = c.Request.Url.AbsolutePath;
            var js = new JavaScriptSerializer(); var d = (Dictionary<string, object>)js.DeserializeObject(body); object answer;
            Func<object, string[]> tr = a => ((object[])a).Select(x => "<" + x + ">").Skip(Short ? 1 : 0).ToArray();
            if (Status != 200) answer = new { type = "error", error = new { type = "x", message = "nein" } };
            else answer = new { translations = tr(d["text"]).Select(t => new { text = t, detected_source_language = "RU" }) };
            byte[] b = Encoding.UTF8.GetBytes(js.Serialize(answer)); c.Response.StatusCode = Status; c.Response.OutputStream.Write(b, 0, b.Length); c.Response.Close();
        }
    }

    // Startet das Programm im Hintergrund und stellt über die echte Zwischenablage eine Anfrage wie das Addon.
    static int RealClipboard(string folder)
    {
        string before = Clipboard.ContainsText() ? Clipboard.GetText() : null;
        var fake = new Fake(47312); var st = new Settings { File = Path.Combine(folder, "echt.json"), Service = "deepl", BaseUrl = fake.Url }; st.SetKey("k:fx");
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Overlay ui = null;
        app.Startup += async delegate
        {
            ui = new Overlay(st, new Pipeline(st)); ui.Start(false); Is("startet unsichtbar", ui.IsVisible, false);
            Clipboard.SetText("etwas Privates"); await Task.Delay(500); Is("Fremdes bleibt", Clipboard.GetText(), "etwas Privates"); Is("und wird nicht gesendet", fake.Bodies.Count, 0);
            var watch = System.Diagnostics.Stopwatch.StartNew(); Clipboard.SetText("#CDL?42;-;de\n1 привет\n#CDL.");
            while (watch.ElapsedMilliseconds < 5000 && !Clipboard.GetText().StartsWith("#CDL=")) await Task.Delay(20);
            Is("Antwort in der Zwischenablage", Clipboard.GetText(), "#CDL=42\r\n1 <привет>\r\n#CDL.\r\n"); Console.WriteLine("Antwort nach " + watch.ElapsedMilliseconds + " ms (ohne Internet)");
            if (before != null) Clipboard.SetText(before); else Clipboard.Clear();
            Console.WriteLine(ok + " bestanden, " + bad + " fehlgeschlagen"); app.Shutdown();
        };
        app.Run(); return bad == 0 ? 0 : 1;
    }

    // Fenstertests auf einem unsichtbaren Desktop, damit nichts ins laufende Spiel springt
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    struct StartupInfo { public int cb; public string a, Desktop, b; public int x, y, w, h, cx, cy, fill, flags; public short show, c; public IntPtr d, i, o, e; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct ProcessInfo { public IntPtr Process, Thread; public int Pid, Tid; }
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string app, StringBuilder line, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref StartupInfo start, out ProcessInfo info);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    static int OnHiddenDesktop(string folder, string mode)
    {
        const string name = "INUTest"; string report = Path.Combine(folder, mode + ".txt"); File.Delete(report);
        if (CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero) == IntPtr.Zero) { Console.WriteLine("kein zweiter Desktop"); return 1; }
        var start = new StartupInfo { Desktop = "WinSta0\\" + name }; start.cb = System.Runtime.InteropServices.Marshal.SizeOf(start); ProcessInfo info;
        var line = new StringBuilder("\"" + System.Reflection.Assembly.GetEntryAssembly().Location + "\" \"" + folder + "\" " + mode + "-innen");
        if (!CreateProcess(null, line, IntPtr.Zero, IntPtr.Zero, false, 0x08000000, IntPtr.Zero, null, ref start, out info)) { Console.WriteLine("Start misslungen"); return 1; }
        var child = System.Diagnostics.Process.GetProcessById(info.Pid); if (!child.WaitForExit(60000)) child.Kill();
        string text = File.Exists(report) ? File.ReadAllText(report) : "kein Ergebnis"; Console.WriteLine(text); return text.Contains(" 0 fehlgeschlagen") ? 0 : 1;
    }

    static T Child<T>(DependencyObject o) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); var hit = c as T ?? Child<T>(c); if (hit != null) return hit; }
        return null;
    }

    // Strg+Umschalt+D bei ausgeblendetem Fenster: schreiben, Enter, Fenster ist wieder weg
    static int Reply(string folder)
    {
        var report = new StringWriter(); Console.SetOut(report); Action finish = delegate { Console.WriteLine(ok + " bestanden, " + bad + " fehlgeschlagen"); File.WriteAllText(Path.Combine(folder, "antwort.txt"), report.ToString()); };
        var fake = new Fake(47313); var st = new Settings { File = Path.Combine(folder, "antwort.json"), Service = "deepl", BaseUrl = fake.Url, Native = "de", Target = "en" }; st.SetKey("k:fx"); Lang.Ui = "de";
        int focused = 0; string copied = null; Overlay.FocusGame = delegate { focused++; }; Overlay.Copy = x => copied = x; var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (o, e) => { bad++; Console.WriteLine("FEHLER " + e.Exception); e.Handled = true; finish(); app.Shutdown(); };
        app.Startup += async delegate
        {
            var ui = new Overlay(st, new Pipeline(st)); ui.Start(true); var h = new System.Windows.Interop.WindowInteropHelper(ui).Handle; Is("startet ausgeblendet", ui.IsVisible, false);
            Action<System.Windows.Input.Key> press = key => Child<System.Windows.Controls.TextBox>(ui).RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(ui), 0, key) { RoutedEvent = UIElement.KeyDownEvent });
            Func<Func<bool>, Task> until = async f => { for (int i = 0; i < 200 && !f(); i++) await Task.Delay(20); };
            for (int round = 1; round <= 2; round++)
            {
                copied = null; SendMessage(h, 0x0312, new IntPtr(1), IntPtr.Zero); Is("Tastenkürzel öffnet " + round, ui.IsVisible && st.Hidden, true);
                Child<System.Windows.Controls.TextBox>(ui).Text = "Bitte wartet kurz"; press(System.Windows.Input.Key.Enter); await until(() => !ui.IsVisible);
                Is("kopiert, Fenster weg, Spiel vorn " + round, copied + ui.IsVisible + focused, "<Bitte wartet kurz>False" + round);
            }
            fake.Status = 456; SendMessage(h, 0x0312, new IntPtr(1), IntPtr.Zero); Child<System.Windows.Controls.TextBox>(ui).Text = "Moment"; press(System.Windows.Input.Key.Enter); await Task.Delay(500); Is("bei Fehler bleibt es offen", ui.IsVisible, true); fake.Status = 200;
            press(System.Windows.Input.Key.Escape); Is("Esc schließt", ui.IsVisible, false);
            SendMessage(h, 0x0312, new IntPtr(1), IntPtr.Zero); var field = Child<System.Windows.Controls.TextBox>(ui); field.Text = ""; await Task.Delay(100); double small = ui.ActualHeight, top = ui.Top; Is("klein", small < 100 && ui.ActualWidth <= 700, true);
            typeof(Overlay).GetField("placed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(ui, SystemParameters.PrimaryScreenHeight - small); ui.Top = SystemParameters.PrimaryScreenHeight - small;
            field.Text = string.Join(" ", Enumerable.Repeat("Bitte wartet kurz, ich bin gleich wieder da.", 8)); await Task.Delay(100); Is("wächst mit und bleibt über dem Rand", ui.ActualHeight > small + 30 && ui.Top + ui.ActualHeight <= SystemParameters.PrimaryScreenHeight + 1, true);
            field.Text = ""; await Task.Delay(100); Is("danach wieder am alten Platz", Math.Round(ui.Top + small - SystemParameters.PrimaryScreenHeight), 0.0); press(System.Windows.Input.Key.Escape); Is("gewählter Platz gespeichert", Math.Round(st.Top + small - SystemParameters.PrimaryScreenHeight), 0.0);
            typeof(Overlay).GetMethod("ShowWindow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ui, null); SendMessage(h, 0x0312, new IntPtr(1), IntPtr.Zero); Child<System.Windows.Controls.TextBox>(ui).Text = "Los"; copied = null; press(System.Windows.Input.Key.Enter); await until(() => copied != null); await Task.Delay(100);
            Is("selbst geöffnetes Fenster bleibt offen", ui.IsVisible && !st.Hidden, true);

            // Vorschau beim Tippen
            Func<string, object> get = f => typeof(Overlay).GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ui);
            var shown = (System.Windows.Controls.TextBlock)get("preview"); var line = (System.Windows.Controls.TextBlock)get("status"); var lang = (System.Windows.Controls.ComboBox)get("target"); var box = (System.Windows.Controls.TextBox)get("input");
            Func<int> sent = () => { lock (fake.Bodies) return fake.Bodies.Count; };
            Is("nach dem Kopieren bleibt sie stehen", shown.Text + shown.IsVisible + line.Text, "<Los>TrueKopiert, jetzt im Chat Strg+V drücken");
            int n = sent(); copied = null; box.Text = "Ich"; Is("alte Übersetzung weg, neue unterwegs", shown.Text, "…"); await until(() => shown.Text == "<Ich>"); Is("Vorschau ohne Enter", shown.Text + (copied == null) + (sent() - n), "<Ich>True1");
            Is("steht direkt unter dem Eingabefeld", shown.TranslatePoint(new Point(0, 0), box).Y >= box.ActualHeight && shown.TranslatePoint(new Point(0, 0), box).Y < box.ActualHeight + 12 && Math.Abs(shown.TranslatePoint(new Point(0, 0), box).X - box.GetRectFromCharacterIndex(0).X) < 2.5, true);
            n = sent(); foreach (char c in " komme gleich zum Boss") { box.Text += c; await Task.Delay(60); } Is("flüssig getippt: noch keine Anfrage je Buchstabe", sent() - n <= 1, true); await until(() => shown.Text == "<Ich komme gleich zum Boss>"); Is("ganzer Text", shown.Text, "<Ich komme gleich zum Boss>");
            n = sent(); box.Text += " "; await Task.Delay(900); Is("Leerzeichen kostet nichts", sent() - n, 0);
            press(System.Windows.Input.Key.Enter); await until(() => copied != null); Is("Enter kopiert genau die Vorschau, ohne neue Anfrage", copied + (sent() - n) + box.Text + shown.Text, "<Ich komme gleich zum Boss>0<Ich komme gleich zum Boss>");
            n = sent(); string dauer = ""; for (int i = 0; i < 45; i++) { dauer += "ab "[i % 3]; box.Text = dauer; await Task.Delay(100); } Is("ohne Pause getippt: trotzdem zwischendurch übersetzt", sent() - n >= 1 && sent() - n <= 2 && shown.Text != "…", true);
            box.Text = ""; Is("leeres Feld, keine Vorschau", shown.IsVisible, false); await Task.Delay(700); Is("bleibt leer", shown.Text, "");
            fake.Delay = 400; box.Text = "alt"; await until(() => (bool)get("asking")); box.Text = ""; box.Text = "neu"; await Task.Delay(500); Is("veraltete Antwort erscheint nicht", shown.Text, "…"); await until(() => shown.Text == "<neu>"); Is("dann die richtige", shown.Text, "<neu>");
            n = sent(); copied = null; box.Text = "schnell"; await until(() => (bool)get("asking")); press(System.Windows.Input.Key.Enter); await until(() => copied != null); Is("Enter wartet auf die laufende Vorschau", copied + (sent() - n), "<schnell>1"); fake.Delay = 0;
            box.Text = "Hallo"; await until(() => shown.Text == "<Hallo>"); n = sent(); lang.SelectedIndex = 1; Is("andere Sprache: alte Übersetzung weg", shown.Text, "…"); await until(() => shown.Text == "<Hallo>"); Is("neu übersetzt", sent() - n == 1 && fake.Bodies.Last().Contains("\"" + st.Target.ToUpperInvariant()), true); lang.SelectedIndex = 0; await until(() => shown.Text == "<Hallo>");
            box.Text = string.Join(" ", Enumerable.Repeat("Bitte wartet kurz.", 16)); await until(() => shown.Text.StartsWith("<Bitte")); Is("zu lang wird gleich gemeldet", line.Text, "Zu lang für eine Chatzeile: " + Encoding.UTF8.GetByteCount(shown.Text) + " von 255 Bytes");
            box.Text = "kurz"; await until(() => shown.Text == "<kurz>"); Overlay.Copy = x => { throw new System.Runtime.InteropServices.ExternalException(); }; press(System.Windows.Input.Key.Enter); await Task.Delay(100); Is("Zwischenablage belegt: Text bleibt", box.Text + shown.Text + line.Text.Contains("noch einmal Enter"), "kurz<kurz>True"); Overlay.Copy = x => copied = x;
            press(System.Windows.Input.Key.Enter); await Task.Delay(100); Is("zweites Enter kopiert", copied, "<kurz>");
            fake.Status = 456; box.Text = "nichts mehr"; await until(() => line.Text.Contains("aufgebraucht")); n = sent(); box.Text = "nichts mehr da"; await Task.Delay(800); Is("Guthaben leer: meldet es und fragt nicht weiter", line.Text.Contains("aufgebraucht") + shown.Text + (sent() - n), "True0"); fake.Status = 200;
            copied = null; press(System.Windows.Input.Key.Enter); await until(() => copied != null); box.Text = "wieder da"; await until(() => shown.Text == "<wieder da>"); Is("danach geht die Vorschau wieder", shown.Text, "<wieder da>");
            st.WhileTyping = false; box.Text = ""; n = sent(); box.Text = "ohne Vorschau"; await Task.Delay(900); Is("abgeschaltet: erst mit Enter", shown.IsVisible + "" + (sent() - n) + line.Text.StartsWith("Enter übersetzt"), "False0True"); copied = null; press(System.Windows.Input.Key.Enter); await until(() => copied != null); Is("Enter übersetzt dann", copied + shown.Text, "<ohne Vorschau><ohne Vorschau>");
            finish(); app.Shutdown();
        };
        app.Run(); return 0;
    }

    static string Error(Func<Task> f) { try { f().GetAwaiter().GetResult(); return ""; } catch (ServiceException e) { return (e.Fatal ? "!" : "") + e.Message; } }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 1 && args[1] == "zwischenablage") return RealClipboard(args[0]);
        if (args.Length > 1 && args[1] == "antwort") return OnHiddenDesktop(args[0], "antwort");
        if (args.Length > 1 && args[1] == "antwort-innen") return Reply(args[0]);
        if (args.Length > 1) { Theme.WriteIcon(args[1]); return 0; }
        string dir = Path.Combine(args[0], "testdaten"); if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);

        // Dienste
        var fake = new Fake(47311); var two = new[] { "а\"б", "в" };
        var dl = new DeepLTranslator("k:fx", fake.Url); Is("DeepL", string.Join("|", dl.Translate(two, null, "de").Result), "<а\"б>|<в>"); Is("DeepL-Kopfzeile", fake.Auth, "DeepL-Auth-Key k:fx");
        dl.Translate(two, "de", "en").Wait(); Is("Zielcode", fake.Bodies.Last().Contains("\"EN-US\"") && fake.Bodies.Last().Contains("\"source_lang\":\"DE\""), true);
        fake.Short = true; Is("unvollständig", Error(() => dl.Translate(two, null, "de")).Contains("unvollständig"), true); fake.Short = false;
        foreach (int code in new[] { 403, 456, 429, 500 }) { fake.Status = code; Is("DeepL " + code, Error(() => dl.Translate(two, null, "de")).StartsWith("!"), code == 403 || code == 456); }
        fake.Status = 200;
        Is("keine Verbindung", Error(() => new DeepLTranslator("k", "http://localhost:1").Translate(two, null, "de")), "Keine Verbindung zum Übersetzungsdienst.");

        // Einstellungen
        var st = Settings.Load(dir); st.SetKey(" geheim "); st.Service = "deepl"; st.BaseUrl = fake.Url; st.Native = "de"; st.Save(); st.Save();
        Is("Schlüssel nicht im Klartext", File.ReadAllText(Path.Combine(dir, "settings.json")).Contains("geheim"), false);
        st = Settings.Load(dir); Is("Schlüssel lesbar", st.GetKey(), "geheim"); Is("kurzer Schlüssel ganz verdeckt", st.MaskedKey().Trim('•'), "");
        st.DailyLimit = 10; var day = new DateTime(2026, 1, 1); Is("Limit", st.Spend(10, day) && !st.Spend(1, day) && st.Spend(1, day.AddDays(1)), true); st.DailyLimit = 50000;

        // Schreiben und Tageslimit
        var pipe = new Pipeline(st); Is("Schreiben", pipe.Write("Hallo", "ru").Result, "<Hallo>"); Is("ohne Schlüssel", Error(() => new Pipeline(new Settings()).Write("x", "en")).StartsWith("!Bitte zuerst"), true);
        st.DailyLimit = 12; st.UsageChars = 0; st.UsageDay = ""; Is("Tageslimit beim Schreiben", Error(() => pipe.Write("zehn Zeich", "ru")) + Error(() => pipe.Write("noch mehr", "ru")).Substring(0, 11), "!Tageslimit");
        Is("Tageslimit für das Addon", Error(() => pipe.TranslateAll(new[] { "neuer Text" }, null, "en")).StartsWith("!Tageslimit"), true); st.DailyLimit = 50000;

        // Vorschau beim Tippen: Enter danach kostet nichts, ein Fünftel des Tageslimits bleibt frei
        st.UsageChars = 0; fake.Bodies.Clear(); Is("Vorschau, dann Enter", pipe.Write("Bin gleich da", "en", true).Result + pipe.Write("Bin gleich da", "en").Result + fake.Bodies.Count + "/" + st.UsageChars, "<Bin gleich da><Bin gleich da>1/13");
        Is("andere Sprache neu", pipe.Write("Bin gleich da", "ru").Result + fake.Bodies.Count, "<Bin gleich da>2"); fake.Status = 500; Is("Fehler", Error(() => pipe.Write("kaputt", "en", true)) != "", true); fake.Status = 200; Is("Fehler wird nicht gemerkt", pipe.Write("kaputt", "en").Result, "<kaputt>");
        st.DailyLimit = 100; st.UsageChars = 75; Is("Vorschau pausiert", Error(() => pipe.Write("zehn Zeich", "en", true)), "!Tageslimit fast erreicht. Übersetzt wird jetzt erst mit Enter."); Is("Enter geht noch", pipe.Write("zehn Zeich", "en").Result + st.UsageChars, "<zehn Zeich>85"); st.DailyLimit = 50000;

        // Anfragen des Addons über die Zwischenablage
        var br = new ClipboardBridge(pipe); Func<string, string> ask = t => br.Answer(t).Result;
        fake.Bodies.Clear(); Is("Addon-Anfrage", ask("#CDL?7;-;de\n1 новый раз\n2 два\n#CDL."), "#CDL=7\r\n1 <новый раз>\r\n2 <два>\r\n#CDL.\r\n");
        Is("Windows-Zeilenenden", ask("#CDL?8;-;de\r\n1 два\r\n#CDL.\r\n"), "#CDL=8\r\n1 <два>\r\n#CDL.\r\n"); Is("Wiederholung kostet nichts", fake.Bodies.Count, 1);
        Is("Schreiben", ask("#CDL?9;de;fr\n1 Hallo\n#CDL."), "#CDL=9\r\n1 <Hallo>\r\n#CDL.\r\n"); Is("Zielsprache", fake.Bodies.Last().Contains("\"FR\"") && fake.Bodies.Last().Contains("\"source_lang\":\"DE\""), true);
        Is("andere Sprache eigener Speicher", ask("#CDL?9;de;es\n1 Hallo\n#CDL.") != null && fake.Bodies.Last().Contains("\"ES\""), true);
        foreach (string other in new[] { null, "", "Passwort123", "#CDL=7\n1 x\n#CDL.", "#CDL?7;-;de\n1 abgeschnitten", "#CDL?7;-;de\n2 falsch\n#CDL." }) Is("fremder Inhalt: " + other, ask(other), null);
        string lang = string.Join(" ", Enumerable.Repeat("Ich wollte fragen, ob du heute Abend mitkommst.", 20)); Is("langer Text ungekürzt", ask("#CDL?6;de;en\n1 " + lang + "\n#CDL."), "#CDL=6\r\n1 <" + lang + ">\r\n#CDL.\r\n");
        fake.Status = 456; Is("Fehler geht ins Spiel", ask("#CDL?5;-;de\n1 ой\n#CDL.").StartsWith("#CDL!5\r\n1 Das DeepL-Zeichenguthaben"), true); fake.Status = 200;

        // Andere Muttersprache
        st.Native = "fr";
        pipe.Write("salut", "de").Wait(); Is("aus dem Französischen", fake.Bodies.Last().Contains("\"source_lang\":\"FR\"") && fake.Bodies.Last().Contains("\"DE\""), true); st.Native = "de";
        File.WriteAllText(Path.Combine(dir, "settings.json"), "{\"Service\":\"deepl\",\"Known\":[\"de\"],\"WowFolder\":\"C:\\\\x\",\"Whisper\":true,\"Width\":420,\"Left\":77}"); var old = Settings.Load(dir);
        Is("sehr alte Einstellungen bleiben", old.Service + old.Left + Languages.Codes.Contains(old.Native) + File.Exists(Path.Combine(dir, "settings.json.defekt")), "deepl77TrueFalse"); old.Save(); Is("alte Angaben zum Mitlesen weg", File.ReadAllText(Path.Combine(dir, "settings.json")).Contains("Whisper"), false);

        // Oberfläche auf Englisch: jeder Text im Code hat eine Übersetzung
        var keys = new HashSet<string>();
        foreach (string f in Directory.GetFiles(Sources(), "*.cs")) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "Lang\\.T\\(\"((?:[^\"\\\\]|\\\\.)*)\"\\)")) keys.Add(m.Groups[1].Value.Replace("\\n", "\n"));
        Is("Texte gefunden", keys.Count > 45, true); Is("ohne Übersetzung", string.Join("|", keys.Where(k => !Lang.English.ContainsKey(k))), ""); string all = string.Join("\n", Directory.GetFiles(Sources(), "*.cs").Where(f => !f.EndsWith("Lang.cs")).Select(File.ReadAllText)); Is("unbenutzte Texte", string.Join("|", Lang.English.Keys.Where(k => !all.Contains("\"" + k.Replace("\n", "\\n") + "\""))), "");
        Lang.Ui = "en"; Is("englisch", Lang.T("Speichern") + Languages.Name("ru"), "SaveRussian"); Lang.Ui = "de"; Is("deutsch", Lang.T("Speichern") + Languages.Name("ru"), "SpeichernRussisch");

        // Start mit Windows, unter eigenem Namen
        Autostart.Name = "INULiveTest"; Autostart.OldName = "INULiveTestAlt"; Autostart.Set(false); Is("Autostart aus", Autostart.On, false); Autostart.Repair(); Is("bleibt aus", Autostart.On, false);
        Autostart.Set(true); string mine = Autostart.Command(System.Reflection.Assembly.GetEntryAssembly().Location); Is("Autostart an", Autostart.Entry, mine); Is("Befehl", mine.StartsWith("\"") && mine.EndsWith("LiveTests.exe\" --autostart"), true);
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) k.SetValue(Autostart.Name, Autostart.Command(@"C:\alt\x.exe"));
        Autostart.Repair(); Is("verschobene EXE", Autostart.Entry, mine); Autostart.Set(false); Autostart.Set(false); Is("wieder aus", Autostart.Entry, null);
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) { k.SetValue(Autostart.OldName, "x"); Autostart.Repair(); Is("Eintrag unter altem Namen ersetzt", Autostart.Entry + (k.GetValue(Autostart.OldName) == null), mine + "True"); }
        Autostart.Set(false);

        foreach (int size in new[] { 16, 20, 24, 32 }) using (var small = Tray.Small(size)) using (var shot = small.ToBitmap()) { Is("Symbol neben der Uhr " + size, small.Width + "" + (shot.GetPixel(size / 2, size / 2).A > 200), size + "True"); shot.Save(Path.Combine(args[0], "uhr" + size + ".png")); }

        // Einstellungen aus der Zeit vor der Umbenennung
        string before = Path.Combine(dir, "alt"), after = Path.Combine(dir, "neu"); var was = Settings.Load(before); was.SetKey("alter:fx"); was.Service = "deepl"; was.Target = "fr"; was.Save();
        Settings.TakeOver(before, after); var now = Settings.Load(after); Is("alte Einstellungen übernommen", now.GetKey() + now.Service + now.Target + Directory.Exists(before), "alter:fxdeeplfrFalse");
        was = Settings.Load(before); was.Target = "es"; was.Save(); Settings.TakeOver(before, after); Is("neue bleiben unberührt", Settings.Load(after).Target + File.Exists(Path.Combine(before, "settings.json")), "frTrue");
        Settings.TakeOver(Path.Combine(dir, "gibt es nicht"), Path.Combine(dir, "leer")); Is("ohne alte Einstellungen passiert nichts", Directory.Exists(Path.Combine(dir, "leer")), false);

        // Fenster: aufbauen, füllen, als Bild speichern
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        foreach (string l in new[] { "de", "en" })
        {
            Lang.Ui = l; var st2 = new Settings { File = Path.Combine(dir, "ui.json"), UsageChars = 1284, Native = l, Target = l == "de" ? "en" : "ru", Service = "deepl", Ui = l }; st2.SetKey("test-schluessel-ab12:fx"); Is("nur Ende sichtbar", st2.MaskedKey().Trim('•'), "2:fx");
            var ui = new Overlay(st2, new Pipeline(st2)) { Left = -5000, Top = -5000 }; var box = Find<System.Windows.Controls.TextBox>((DependencyObject)ui.Content);
            box.Text = l == "de" ? "Bitte wartet kurz, ich bin gleich wieder da." : "Please wait a moment, I will be right back."; Preview(ui, l == "de" ? "Please wait a moment, I'll be right back." : "Пожалуйста, подождите немного, я скоро вернусь."); Shot(ui, 680, 0, Path.Combine(args[0], "schreibfeld_" + l + ".png"));
            var ui3 = new Overlay(st2, new Pipeline(st2)) { Left = -5000, Top = -5000 }; Find<System.Windows.Controls.TextBox>((DependencyObject)ui3.Content).Text = string.Join(" ", Enumerable.Repeat(box.Text, 5)); Preview(ui3, string.Join(" ", Enumerable.Repeat(l == "de" ? "Please wait a moment, I'll be right back." : "Пожалуйста, подождите немного, я скоро вернусь.", 5))); Shot(ui3, 680, 0, Path.Combine(args[0], "schreibfeld_lang_" + l + ".png"));
            var ui4 = new Overlay(new Settings { File = Path.Combine(dir, "leer.json") }, new Pipeline(new Settings())) { Left = -5000, Top = -5000 }; ui4.ShowStatus(); Shot(ui4, 680, 0, Path.Combine(args[0], "schreibfeld_leer_" + l + ".png"));
            Shot(new SettingsWindow(st2), 520, 0, Path.Combine(args[0], "settings_" + l + ".png"));
        }
        Lang.Ui = "de";
        Console.WriteLine(ok + " bestanden, " + bad + " fehlgeschlagen"); Directory.Delete(dir, true); return bad == 0 ? 0 : 1;
    }

    static void Preview(Overlay ui, string text) { typeof(Overlay).GetMethod("ShowPreview", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ui, new object[] { text }); ui.ShowStatus(); }

    static string Sources([System.Runtime.CompilerServices.CallerFilePath] string file = "") { return Path.Combine(Path.GetDirectoryName(file), "..", "src"); }

    static T Find<T>(DependencyObject o) where T : DependencyObject
    {
        foreach (object c in LogicalTreeHelper.GetChildren(o)) { var d = c as DependencyObject; if (d == null) continue; var hit = d as T ?? Find<T>(d); if (hit != null) return hit; }
        return null;
    }

    // h = 0: so hoch wie der Inhalt, wie das echte Fenster
    static void Shot(Window window, int w, int h, string file)
    {
        var e = (FrameworkElement)window.Content; window.Content = null;
        var host = new System.Windows.Controls.Border { Child = e, Background = Brushes.Transparent, Resources = window.Resources };
        System.Windows.Documents.TextElement.SetFontFamily(host, Theme.Body); System.Windows.Documents.TextElement.SetForeground(host, Theme.Text);
        if (h == 0) { host.Measure(new Size(w, double.PositiveInfinity)); h = (int)Math.Ceiling(host.DesiredSize.Height); }
        host.Measure(new Size(w, h)); host.Arrange(new Rect(0, 0, w, h)); host.UpdateLayout(); Dispatcher.CurrentDispatcher.Invoke(new Action(() => { }), DispatcherPriority.ApplicationIdle);
        var bmp = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32); bmp.Render(host); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp)); using (var f = File.Create(file)) enc.Save(f);
    }
}
