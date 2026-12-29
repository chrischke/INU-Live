using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("INU Live")]
[assembly: AssemblyProduct("INU Live")]
[assembly: AssemblyCompany("INU")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace INULive
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first, quiet = Array.IndexOf(args, Autostart.Argument) >= 0;
            // Vor Version 1.0 hieß das Programm „Chat Dolmetscher Live“: Einstellungen übernehmen, aber erst, wenn es nicht mehr läuft
            string data = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), folder = Path.Combine(data, "INULive"), old = Path.Combine(data, "ChatDolmetscherLive");
            Mutex running;
            if (Mutex.TryOpenExisting("ChatDolmetscherLive", out running))
            {
                running.Dispose(); Lang.Ui = Settings.Load(old).Ui;
                MessageBox.Show(Lang.T("Das alte Programm Chat Dolmetscher Live läuft noch. Beende es mit einem Rechtsklick auf das goldene D neben der Uhr und starte dann INU Live noch einmal."), "INU Live");
                return;
            }
            Settings.TakeOver(old, folder);
            var settings = Settings.Load(folder);
            Lang.Ui = settings.Ui;
            using (new Mutex(true, "INULive", out first))
            {
                if (!first && quiet) return;
                if (!first) { MessageBox.Show(Lang.T("INU Live läuft schon. Du findest es als Symbol rechts unten neben der Uhr."), "INU Live"); return; }
                Autostart.Repair();
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += (o, e) =>
                {
                    MessageBox.Show(Lang.T("Unerwarteter Fehler:\n") + e.Exception.Message, "INU Live");
                    e.Handled = true;
                };
                app.Startup += delegate { new Overlay(settings, new Pipeline(settings)).Start(quiet); };
                app.Run();
            }
            // Neue Oberflächensprache: erst starten, wenn die Sperre oben freigegeben ist
            if (Overlay.RestartWanted) Process.Start(Assembly.GetExecutingAssembly().Location);
        }
    }
}
