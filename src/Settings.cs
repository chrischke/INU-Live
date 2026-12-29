using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace INULive
{
    public class Settings
    {
        public string Service = "";          // "deepl", sobald ein Schlüssel gespeichert ist
        public string ProtectedKey = "";     // mit dem Windows-Konto verschlüsselt
        public string Native = Languages.OfWindows(); // Muttersprache: dorthin wird übersetzt
        public string Target = "en";
        public string Ui = Lang.OfWindows(); // Sprache der Oberfläche: "de" oder "en"
        public int DailyLimit = 50000;       // Zeichen pro Tag, Schutz vor überraschenden Kosten
        public bool WhileTyping = true;      // Schreibfeld übersetzt schon beim Tippen (braucht mehr Zeichen)
        public string UsageDay = "";
        public int UsageChars = 0;
        public double Left = 60, Top = 200, Opacity = 0.95;
        public bool Hidden = true;           // nur im Hintergrund für das Addon übersetzen
        public string BaseUrl = null;        // nur für Tests

        [ScriptIgnore] public string File;

        // Einstellungen samt verschlüsseltem Schlüssel aus dem Ordner des früheren Programmnamens holen
        public static void TakeOver(string old, string folder)
        {
            try
            {
                string from = Path.Combine(old, "settings.json"), to = Path.Combine(folder, "settings.json");
                if (!System.IO.File.Exists(from) || System.IO.File.Exists(to)) return;
                Directory.CreateDirectory(folder);
                System.IO.File.Move(from, to);
                if (!Directory.EnumerateFileSystemEntries(old).Any()) Directory.Delete(old);
            }
            catch (Exception) { }
        }

        public static Settings Load(string folder)
        {
            string file = Path.Combine(folder, "settings.json");
            Settings s = null;
            try { if (System.IO.File.Exists(file)) s = new JavaScriptSerializer().Deserialize<Settings>(System.IO.File.ReadAllText(file, Encoding.UTF8)); }
            catch (Exception) { System.IO.File.Copy(file, file + ".defekt", true); }
            s = s ?? new Settings();
            s.File = file;
            if (!Languages.Codes.Contains(s.Native)) s.Native = Languages.OfWindows();
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File));
            string temp = File + ".neu";
            System.IO.File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this), new UTF8Encoding(false));
            if (System.IO.File.Exists(File)) System.IO.File.Replace(temp, File, null); else System.IO.File.Move(temp, File);
        }

        public void SetKey(string key)
        {
            ProtectedKey = string.IsNullOrEmpty(key) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser));
        }

        public string GetKey()
        {
            if (ProtectedKey == "") return "";
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(ProtectedKey), null, DataProtectionScope.CurrentUser)); }
            catch (Exception) { return ""; }
        }

        // Zensierte Anzeige: nur die letzten vier Zeichen sind lesbar
        public string MaskedKey()
        {
            string key = GetKey();
            return key == "" ? "" : new string('•', 24) + (key.Length >= 12 ? key.Substring(key.Length - 4) : "");
        }

        // Bucht Zeichen auf den heutigen Tag; false = Tageslimit erreicht. reserve = Zeichen, die übrig bleiben sollen
        public bool Spend(int chars, DateTime today, int reserve = 0)
        {
            string day = today.ToString("yyyy-MM-dd");
            if (UsageDay != day) { UsageDay = day; UsageChars = 0; }
            if (UsageChars + chars > DailyLimit - reserve) return false;
            UsageChars += chars;
            return true;
        }

        public ITranslator CreateTranslator()
        {
            string key = GetKey();
            if (key == "") return null;
            if (Service == "deepl") return new DeepLTranslator(key, BaseUrl);
            return null;
        }
    }
}
