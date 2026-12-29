using System;
using System.Reflection;
using Microsoft.Win32;

namespace INULive
{
    // Start mit Windows, nur für den angemeldeten Benutzer. Abschaltbar in den Einstellungen und im Task-Manager.
    public static class Autostart
    {
        public const string Argument = "--autostart";
        public static string Name = "INULive"; // Tests nehmen einen eigenen Namen
        public static string OldName = "ChatDolmetscherLive"; // Eintrag vor der Umbenennung
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static string Command(string exe) { return "\"" + exe + "\" " + Argument; }
        static string Mine { get { return Command(Assembly.GetEntryAssembly().Location); } }

        public static string Entry
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k == null ? null : k.GetValue(Name) as string; }
        }

        public static bool On { get { try { return Entry != null; } catch (Exception) { return false; } } }

        public static void Set(bool on)
        {
            if (on ? Entry == Mine : Entry == null) return;
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (on) k.SetValue(Name, Mine); else k.DeleteValue(Name, false);
        }

        // Wurde die EXE verschoben, zeigt der Eintrag nach dem nächsten Start wieder auf den richtigen Ort. Ein Eintrag unter dem alten Namen wird ersetzt.
        public static void Repair()
        {
            try
            {
                bool old;
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) { old = k.GetValue(OldName) != null; if (old) k.DeleteValue(OldName, false); }
                if (old || Entry != null) Set(true);
            }
            catch (Exception) { }
        }
    }
}
