using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace INULive
{
    // Dieselben 13 Sprachen wie im Addon
    public static class Languages
    {
        public static readonly string[] Codes = { "de", "en", "fr", "es", "it", "pt", "pl", "tr", "ru", "uk", "zh", "ko", "ja" };
        static readonly Dictionary<string, string> Names = new Dictionary<string, string> {
            {"de","Deutsch"},{"en","Englisch"},{"fr","Französisch"},{"es","Spanisch"},{"it","Italienisch"},{"pt","Portugiesisch"},
            {"pl","Polnisch"},{"tr","Türkisch"},{"ru","Russisch"},{"uk","Ukrainisch"},{"zh","Chinesisch"},{"ko","Koreanisch"},{"ja","Japanisch"} };

        public static string Name(string code) { string n; return code != null && Names.TryGetValue(code, out n) ? Lang.T(n) : code; }

        public static string OfWindows()
        {
            string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return Codes.Contains(code) ? code : "de";
        }
    }
}
