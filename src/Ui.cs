using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace INULive
{
    public class LanguageItem
    {
        public string Code;
        public override string ToString() { return Languages.Name(Code); }
    }

    // Kleines Schreibfeld über dem Spiel. Auch ausgeblendet beantwortet es die Anfragen des Addons.
    public class Overlay : Window
    {
        const int HotkeyId = 1, ChatBytes = 255;
        readonly Settings settings;
        readonly Pipeline pipeline;
        readonly TextBlock status = Theme.Label("", 11.5, Theme.Muted);
        readonly TextBox input = Theme.Box("");
        readonly TextBlock preview = Theme.Label("", 14, Theme.Text); // Übersetzung direkt unter dem Eingabefeld
        readonly DispatcherTimer pause = new DispatcherTimer();
        DateTime? changed;  // erste Änderung, die noch in keiner Vorschau steckt
        bool asking;        // eine Vorschau ist unterwegs
        int round;          // zählt hoch, sobald unterwegs befindliche Vorschauen nicht mehr passen
        bool copied;        // im Vorschaufeld steht die bereits kopierte Übersetzung des vorigen Textes
        string stopped;     // Grund, warum die Vorschau ruht (Schlüssel, Guthaben, Tageslimit)
        readonly ComboBox target = new ComboBox { Width = 122, VerticalContentAlignment = VerticalAlignment.Center };
        readonly Button copy;
        readonly ClipboardBridge bridge;
        Tray tray;
        bool hotkey, quitting;
        bool borrowed; // nur für eine Antwort geöffnet (Strg+Umschalt+D), danach wieder ausblenden
        double placed; // vom Spieler gewählte Höhe; bei langem Text rückt das Feld vorübergehend nach oben
        public static bool RestartWanted; // nach dem Beenden neu starten (andere Oberflächensprache)

        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
        [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();

        public Overlay(Settings settings, Pipeline pipeline)
        {
            this.settings = settings; this.pipeline = pipeline; bridge = new ClipboardBridge(pipeline);
            Title = "INU Live";
            Theme.Apply(this);
            Topmost = true; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
            Width = 680; SizeToContent = SizeToContent.Height; Left = settings.Left; Top = settings.Top; Opacity = settings.Opacity;

            FillTargets();
            target.SelectionChanged += delegate { if (target.SelectedItem == null) return; settings.Target = ((LanguageItem)target.SelectedItem).Code; round++; ShowPreview(""); Typed(); };
            target.ToolTip = Lang.T("Sprache, in die du schreibst");
            copy = Theme.Button(Lang.T("Übersetzen"), Lang.T("Übersetzen und in die Zwischenablage legen (Enter)"), delegate { Write(); });
            input.MaxLength = 400; input.Padding = new Thickness(4, 1.5, 4, 1.5); input.VerticalContentAlignment = VerticalAlignment.Center;
            input.TextWrapping = TextWrapping.Wrap; input.MaxLines = 5; // langer Text bleibt ganz sichtbar, das Feld wächst mit
            input.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; Write(); }
                else if (e.Key == Key.Escape) { e.Handled = true; BackToGame(); }
            };
            input.TextChanged += delegate { Typed(); };
            pause.Tick += delegate { Preview(); };

            var emblem = new Image { Source = Theme.Picture(64), Width = 30, Height = 30, Cursor = Cursors.SizeAll, ToolTip = Lang.T("Zum Verschieben hier ziehen") };
            RenderOptions.SetBitmapScalingMode(emblem, BitmapScalingMode.HighQuality);
            var row = new DockPanel();
            Put(row, emblem, Dock.Left); Put(row, target, Dock.Left);
            Put(row, Theme.Button("–", Lang.T("Ausblenden. Das Programm übersetzt im Hintergrund weiter für das Addon."), HideWindow), Dock.Right);
            Put(row, Theme.Button("⚙", Lang.T("Einstellungen"), OpenSettings), Dock.Right);
            Put(row, copy, Dock.Right);
            row.Children.Add(input);

            var root = new StackPanel { Margin = new Thickness(10, 9, 10, 7), Background = Brushes.Transparent };
            preview.Margin = new Thickness(177, 5, 4, 1); preview.Visibility = Visibility.Collapsed;
            status.Margin = new Thickness(38, 4, 0, 0);
            root.Children.Add(row); root.Children.Add(preview); root.Children.Add(status);
            var frame = Theme.Frame(root);
            frame.MouseLeftButtonDown += delegate { DragMove(); placed = Top; };
            Content = frame;
            SizeChanged += delegate { StayAboveEdge(); };

            SourceInitialized += delegate
            {
                KeepOnScreen(); placed = Top;
                var h = new WindowInteropHelper(this).Handle;
                HwndSource.FromHwnd(h).AddHook(Hook);
                AddClipboardFormatListener(h);
                hotkey = RegisterHotKey(h, HotkeyId, 0x0002 | 0x0004 | 0x4000, 0x44); // Strg+Umschalt+D, keine Wiederholung
            };
            Closing += delegate(object o, System.ComponentModel.CancelEventArgs e)
            {
                // Alt+F4 blendet nur aus; beendet wird über das Symbol neben der Uhr
                if (!quitting) { e.Cancel = true; HideWindow(); }
            };
        }

        static void Put(DockPanel row, FrameworkElement e, Dock side)
        {
            e.Margin = side == Dock.Left ? new Thickness(0, 0, 7, 0) : new Thickness(5, 0, 0, 0);
            e.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(e, side); row.Children.Add(e);
        }

        // Einmal nach dem Erzeugen aufrufen; zeigt das Fenster nur, wenn es gebraucht wird.
        // quiet = Start mit Windows: nur das Symbol neben der Uhr, ohne Fenster und ohne Hinweis
        public void Start(bool quiet)
        {
            new WindowInteropHelper(this).EnsureHandle();
            tray = new Tray(delegate { if (IsVisible) HideWindow(); else { ShowWindow(); Activate(); input.Focus(); } }, OpenSettings, Quit);
            if (quiet) return;
            if (settings.Hidden && pipeline.Ready) tray.Tell(Lang.T("Läuft im Hintergrund. Im Spiel /inu eingeben."));
            else ShowWindow();
        }

        void ShowWindow()
        {
            settings.Hidden = borrowed; stopped = null;
            Show(); Typed(); ShowStatus();
        }

        void HideWindow()
        {
            pause.Stop(); StorePlace(); borrowed = false; settings.Hidden = true; settings.Save();
            Hide();
            if (tray != null) tray.Tell(Lang.T("Läuft im Hintergrund weiter. Strg+Umschalt+D oder das Symbol neben der Uhr holt das Schreibfeld zurück."));
        }

        void StorePlace()
        {
            if (!IsVisible) return;
            settings.Left = Left; settings.Top = placed;
        }

        void Quit()
        {
            quitting = true; StorePlace(); settings.Save();
            var h = new WindowInteropHelper(this).Handle;
            UnregisterHotKey(h, HotkeyId); RemoveClipboardFormatListener(h);
            if (tray != null) tray.Dispose();
            Application.Current.Shutdown();
        }

        static async System.Threading.Tasks.Task<T> Retry<T>(Func<T> action)
        {
            // Die Zwischenablage ist oft für Millisekunden von einem anderen Programm belegt
            for (int i = 0; ; i++)
            {
                try { return action(); }
                catch (ExternalException) { if (i >= 9) return default(T); }
                await System.Threading.Tasks.Task.Delay(30);
            }
        }

        async void OnClipboard()
        {
            string text = await Retry(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);
            uint number = GetClipboardSequenceNumber();
            string answer = await bridge.Answer(text);
            // Wurde inzwischen etwas anderes kopiert, bleibt das unangetastet
            if (answer == null || GetClipboardSequenceNumber() != number) return;
            await Retry(() => { Clipboard.SetDataObject(answer, true); return true; });
            settings.Save();
        }

        // Nach einem Monitorwechsel kann die gespeicherte Position außerhalb liegen
        void KeepOnScreen()
        {
            double l = SystemParameters.VirtualScreenLeft, t = SystemParameters.VirtualScreenTop;
            Left = Math.Max(l, Math.Min(Left, l + SystemParameters.VirtualScreenWidth - 120));
            Top = Math.Max(t, Math.Min(Top, t + SystemParameters.VirtualScreenHeight - 80));
        }

        // Wächst das Feld über den unteren Rand des Monitors, rückt es so weit nach oben, dass alles lesbar bleibt
        void StayAboveEdge()
        {
            var source = PresentationSource.FromVisual(this);
            if (source == null || !IsVisible) return;
            var screen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).Bounds;
            double bottom = source.CompositionTarget.TransformFromDevice.Transform(new Point(screen.Right, screen.Bottom)).Y;
            Top = Math.Min(placed, bottom - ActualHeight);
        }

        IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x0312 && w.ToInt32() == HotkeyId) { handled = true; if (!IsVisible) { borrowed = true; ShowWindow(); } Activate(); input.Focus(); input.SelectAll(); }
            if (msg == 0x031D) OnClipboard();
            return IntPtr.Zero;
        }

        // Alle Sprachen außer der Muttersprache
        void FillTargets()
        {
            string chosen = settings.Target;
            target.Items.Clear();
            foreach (string c in Languages.Codes.Where(c => c != settings.Native)) target.Items.Add(new LanguageItem { Code = c });
            SelectTarget(chosen);
            settings.Target = ((LanguageItem)target.SelectedItem).Code;
            input.ToolTip = Lang.T("Dein Text auf ") + Languages.Name(settings.Native) + Lang.T(". Strg+Umschalt+D springt hierher.");
        }

        void SelectTarget(string code)
        {
            foreach (LanguageItem i in target.Items) if (i.Code == code) target.SelectedItem = i;
            if (target.SelectedItem == null) target.SelectedIndex = 0;
        }

        // Beim Tippen: nach einer kurzen Pause übersetzen, bei flüssigem Tippen alle paar Sekunden. Beide Abstände wachsen mit
        // der Länge, weil jede Vorschau den ganzen Text kostet und das Guthaben bei DeepL begrenzt ist.
        void Typed()
        {
            pause.Stop();
            int length = input.Text.Trim().Length;
            if (length == 0) { round++; changed = null; ShowPreview(""); return; }
            if (copied) ShowPreview("");
            ShowStatus();
            if (!settings.WhileTyping || !pipeline.Ready || stopped != null) return;
            if (preview.Text == "") ShowPreview("…");
            changed = changed ?? DateTime.UtcNow;
            double steady = 2500 + 30 * length - (DateTime.UtcNow - changed.Value).TotalMilliseconds;
            pause.Interval = TimeSpan.FromMilliseconds(Math.Max(1, Math.Min(500 + 4 * length, steady)));
            pause.Start();
        }

        async void Preview()
        {
            pause.Stop();
            string text = input.Text.Trim();
            if (text == "" || !copy.IsEnabled) return;
            if (asking) { pause.Interval = TimeSpan.FromMilliseconds(100); pause.Start(); return; }
            asking = true; changed = null; int mine = round;
            try
            {
                string result = await pipeline.Write(text, settings.Target, true);
                if (mine == round) { ShowPreview(result); ShowStatus(); }
            }
            catch (ServiceException e)
            {
                if (e.Fatal) stopped = e.Message;
                if (mine == round) { if (preview.Text == "…") ShowPreview(""); Notice(e.Message, Theme.Bad); }
            }
            finally { asking = false; }
        }

        void ShowPreview(string text)
        {
            preview.Text = text; copied = false;
            preview.Visibility = text == "" ? Visibility.Collapsed : Visibility.Visible;
        }

        public void ShowStatus()
        {
            if (!pipeline.Ready) { Notice(Lang.T("Bitte zuerst in den Einstellungen den DeepL-Schlüssel eintragen."), Theme.Bad); return; }
            if (stopped != null) { Notice(stopped, Theme.Bad); return; }
            int bytes = Encoding.UTF8.GetByteCount(preview.Text);
            if (bytes > ChatBytes) { Notice(Lang.T("Zu lang für eine Chatzeile: ") + bytes + Lang.T(" von 255 Bytes"), Theme.Bad); return; }
            Notice((settings.WhileTyping ? Lang.T("Enter kopiert die Übersetzung, dann im Chat Strg+V · heute ") : Lang.T("Enter übersetzt und kopiert, dann im Chat Strg+V · heute ")) + settings.UsageChars.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo(Lang.Ui)) + Lang.T(" Zeichen")
                + (hotkey || !IsVisible ? "" : Lang.T(" · Tastenkürzel ist belegt")), Theme.Muted);
        }

        void Notice(string text, Brush color) { status.Text = text; status.Foreground = color; }

        async void Write()
        {
            string text = input.Text.Trim();
            if (text == "" || !copy.IsEnabled) return;
            copy.IsEnabled = false; pause.Stop();
            try
            {
                string result = await pipeline.Write(text, settings.Target); // steht sie schon als Vorschau da, kommt sie sofort
                int bytes = Encoding.UTF8.GetByteCount(result);
                try { Copy(result); }
                catch (ExternalException) { round++; ShowPreview(result); Notice(Lang.T("Die Zwischenablage ist belegt. Drücke bitte noch einmal Enter."), Theme.Bad); return; }
                input.Text = ""; ShowPreview(result); copied = true; stopped = null; // die Übersetzung bleibt stehen, bis man weiterschreibt
                if (bytes > ChatBytes) { Notice(Lang.T("Kopiert, aber zu lang für eine Chatzeile: ") + bytes + Lang.T(" von 255 Bytes"), Theme.Bad); return; }
                Notice(Lang.T("Kopiert, jetzt im Chat Strg+V drücken"), Theme.Good);
                BackToGame();
            }
            catch (ServiceException e) { Notice(e.Message, Theme.Bad); }
            finally { copy.IsEnabled = true; }
        }

        void BackToGame()
        {
            pause.Stop();
            FocusGame();
            if (!borrowed) return;
            borrowed = false; StorePlace(); settings.Save(); Hide();
        }

        // Beide austauschbar, damit Tests weder das Spiel noch die Zwischenablage anfassen
        public static Action<string> Copy = text => Clipboard.SetDataObject(text, true);
        public static Action FocusGame = delegate
        {
            var wow = Process.GetProcessesByName("Wow").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
            if (wow != null) SetForegroundWindow(wow.MainWindowHandle);
        };

        void OpenSettings()
        {
            if (Application.Current.Windows.OfType<SettingsWindow>().Any()) return;
            var window = new SettingsWindow(settings);
            if (IsVisible) window.Owner = this;
            if (window.ShowDialog() == true)
            {
                if (settings.Ui != Lang.Ui) { RestartWanted = true; Quit(); return; }
                Opacity = settings.Opacity;
                pipeline.Reconfigure(); stopped = null;
                FillTargets(); // stößt auch die Vorschau neu an
                ShowStatus();
            }
        }
    }

    public class SettingsWindow : Window
    {
        readonly Settings settings;
        readonly PasswordBox key = new PasswordBox();
        readonly TextBlock savedKey = Theme.Label("", 12.5, Theme.Text);
        readonly TextBlock keyLabel = Theme.Label("", 12.5, Theme.Muted), result = Theme.Label("", 12.5, Theme.Muted);
        readonly TextBox limit;
        readonly CheckBox autostart, typing;
        readonly ComboBox native = new ComboBox { HorizontalAlignment = HorizontalAlignment.Left, Width = 200 };
        readonly ComboBox ui = new ComboBox { HorizontalAlignment = HorizontalAlignment.Left, Width = 200 };
        readonly Slider opacity;

        static CheckBox Check(string text, bool on) { return new CheckBox { Content = text, IsChecked = on, Margin = new Thickness(0, 0, 16, 6) }; }

        public SettingsWindow(Settings s)
        {
            settings = s;
            Title = Lang.T("INU Live – Einstellungen");
            Theme.Apply(this);
            Width = 520; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize; Topmost = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            MaxHeight = SystemParameters.WorkArea.Height;
            var p = new StackPanel { Margin = new Thickness(18, 0, 14, 14) };

            Head(p, Lang.T("Übersetzungsdienst: DeepL (kostenlos)"));
            keyLabel.Margin = new Thickness(0, 8, 0, 3); p.Children.Add(keyLabel);
            var keyField = new Grid(); keyField.Children.Add(key); keyField.Children.Add(savedKey); p.Children.Add(keyField);
            savedKey.IsHitTestVisible = false; savedKey.VerticalAlignment = VerticalAlignment.Center; savedKey.Margin = new Thickness(9, 0, 9, 0);
            key.PasswordChanged += delegate { ShowSavedKey(); };
            var links = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            links.Children.Add(Theme.Button(Lang.T("Schlüssel im Browser holen"), null, delegate
            { Process.Start("https://www.deepl.com/your-account/keys"); }));
            var test = Theme.Button(Lang.T("Testen"), Lang.T("Übersetzt einen kurzen Beispielsatz"), Test); test.Margin = new Thickness(6, 0, 0, 0);
            links.Children.Add(test); p.Children.Add(links);
            result.Margin = new Thickness(0, 6, 0, 0); p.Children.Add(result);
            Head(p, Lang.T("Meine Muttersprache"));
            foreach (string c in Languages.Codes) { var item = new LanguageItem { Code = c }; native.Items.Add(item); if (c == s.Native) native.SelectedItem = item; }
            p.Children.Add(native);
            p.Children.Add(Theme.Label(Lang.T("Gilt für das Schreibfeld. Im Spiel stellst du sie in den Optionen des Addons ein."), 11.5, Theme.Muted));

            Head(p, "Sprache der Oberfläche / Interface language");
            ui.Items.Add("Deutsch"); ui.Items.Add("English"); ui.SelectedIndex = s.Ui == "en" ? 1 : 0;
            p.Children.Add(ui);

            Head(p, Lang.T("Sonstiges"));
            autostart = Check(Lang.T("Mit Windows starten und neben der Uhr auf WoW warten"), Autostart.On); p.Children.Add(autostart);
            typing = Check(Lang.T("Im Schreibfeld schon beim Tippen übersetzen (braucht mehr DeepL-Zeichen)"), s.WhileTyping); p.Children.Add(typing);
            p.Children.Add(Theme.Label(Lang.T("Tageslimit in Zeichen (schützt vor überraschenden Kosten)"), 12.5, Theme.Muted));
            limit = Theme.Box(s.DailyLimit.ToString()); limit.Margin = new Thickness(0, 3, 0, 8); p.Children.Add(limit);
            p.Children.Add(Theme.Label(Lang.T("Deckkraft des Schreibfelds"), 12.5, Theme.Muted));
            opacity = new Slider { Minimum = 0.4, Maximum = 1, Value = s.Opacity, Margin = new Thickness(0, 3, 0, 0) }; p.Children.Add(opacity);

            var end = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            end.Children.Add(Theme.Button(Lang.T("Abbrechen"), null, Close));
            var save = Theme.Button(Lang.T("Speichern"), null, Save); save.Margin = new Thickness(6, 0, 0, 0); end.Children.Add(save);
            p.Children.Add(end);
            var root = new DockPanel();
            var header = Theme.Header(this, Lang.T("Einstellungen"), Theme.Button("✕", Lang.T("Schließen"), Close));
            DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
            root.Children.Add(new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            Content = Theme.Frame(root);

            ShowKeyState();
        }

        string Native { get { return ((LanguageItem)native.SelectedItem).Code; } }

        static void Head(StackPanel p, string text)
        {
            var t = Theme.Title(text, 15); t.Margin = new Thickness(0, 12, 0, 6); p.Children.Add(t);
        }

        bool KeepsKey { get { return settings.GetKey() != "" && settings.Service == "deepl"; } }
        void ShowSavedKey() { savedKey.Text = KeepsKey && key.Password == "" ? settings.MaskedKey() : ""; }

        void ShowKeyState()
        {
            keyLabel.Text = KeepsKey ? Lang.T("API-Schlüssel (gespeichert; zum Ändern einfach einen neuen einfügen)") : Lang.T("API-Schlüssel (endet auf :fx)");
            ShowSavedKey();
        }

        // Prüft die Eingaben; null = in Ordnung
        string Validate()
        {
            int n;
            if (key.Password.Trim() == "" && !KeepsKey) return Lang.T("Bitte einen API-Schlüssel eintragen.");
            if (key.Password.Trim() != "" && !key.Password.Trim().EndsWith(":fx")) return Lang.T("Das ist kein Schlüssel für das kostenlose DeepL. Der endet auf :fx.");
            if (!int.TryParse(limit.Text.Replace(".", "").Trim(), out n) || n < 0) return Lang.T("Das Tageslimit muss eine Zahl sein.");
            return null;
        }

        void Apply(Settings s)
        {
            if (key.Password.Trim() != "") s.SetKey(key.Password);
            else if (!ReferenceEquals(s, settings)) s.ProtectedKey = settings.ProtectedKey;
            s.Service = "deepl";
        }

        async void Test()
        {
            string problem = Validate();
            if (problem != null) { result.Text = problem; result.Foreground = Theme.Bad; return; }
            var trial = new Settings { BaseUrl = settings.BaseUrl };
            Apply(trial);
            result.Text = Lang.T("Teste …"); result.Foreground = Theme.Muted;
            try
            {
                string[] r = await trial.CreateTranslator().Translate(new[] { Native == "ru" ? "Hello everyone, we need a healer for the key +12" : "Всем привет, нужен хил в ключ +12" }, null, Native);
                result.Text = Lang.T("Funktioniert: ") + r[0]; result.Foreground = Theme.Good;
            }
            catch (ServiceException e) { result.Text = e.Message; result.Foreground = Theme.Bad; }
        }

        void Save()
        {
            string problem = Validate();
            if (problem != null) { result.Text = problem; result.Foreground = Theme.Bad; result.BringIntoView(); return; }
            try { Autostart.Set(autostart.IsChecked == true); }
            catch (Exception e) { result.Text = Lang.T("Der Start mit Windows ließ sich nicht ändern: ") + e.Message; result.Foreground = Theme.Bad; result.BringIntoView(); return; }
            Apply(settings);
            settings.Native = Native; settings.Ui = ui.SelectedIndex == 1 ? "en" : "de";
            settings.DailyLimit = int.Parse(limit.Text.Replace(".", "").Trim());
            settings.Opacity = opacity.Value; settings.WhileTyping = typing.IsChecked == true;
            settings.Save();
            DialogResult = true;
        }
    }
}
