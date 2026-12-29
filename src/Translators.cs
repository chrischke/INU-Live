using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace INULive
{
    public class ServiceException : Exception
    {
        public readonly bool Fatal; // true: Wiederholen hilft nicht (Schlüssel, Guthaben, Modell)
        public ServiceException(string message, bool fatal) : base(message) { Fatal = fatal; }
    }

    public interface ITranslator
    {
        // Übersetzt Zeile für Zeile; gleiche Reihenfolge und Anzahl. from darf null sein.
        Task<string[]> Translate(string[] texts, string from, string to);
    }

    static class Http
    {
        static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        public static async Task<Tuple<int, Dictionary<string, object>>> Post(string url, object body, Dictionary<string, string> headers)
        {
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            foreach (var h in headers) request.Headers.TryAddWithoutValidation(h.Key, h.Value);
            request.Content = new StringContent(json.Serialize(body), Encoding.UTF8, "application/json");
            try
            {
                using (var response = await client.SendAsync(request).ConfigureAwait(false))
                {
                    string text = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false));
                    Dictionary<string, object> data = null;
                    try { data = json.DeserializeObject(text) as Dictionary<string, object>; } catch (ArgumentException) { }
                    return Tuple.Create((int)response.StatusCode, data ?? new Dictionary<string, object>());
                }
            }
            catch (HttpRequestException) { throw new ServiceException(Lang.T("Keine Verbindung zum Übersetzungsdienst."), false); }
            catch (TaskCanceledException) { throw new ServiceException(Lang.T("Der Übersetzungsdienst antwortet nicht."), false); }
        }
    }

    public class DeepLTranslator : ITranslator
    {
        readonly string key, url;
        public DeepLTranslator(string key, string baseUrl)
        {
            this.key = key;
            // Schlüssel des kostenlosen Tarifs enden auf ":fx" und haben eine eigene Adresse
            url = (baseUrl ?? (key.EndsWith(":fx") ? "https://api-free.deepl.com" : "https://api.deepl.com")) + "/v2/translate";
        }

        static string Target(string code)
        {
            switch (code) { case "en": return "EN-US"; case "pt": return "PT-PT"; case "zh": return "ZH-HANS"; default: return code.ToUpperInvariant(); }
        }

        public async Task<string[]> Translate(string[] texts, string from, string to)
        {
            var body = new Dictionary<string, object> {
                { "text", texts }, { "target_lang", Target(to) },
                { "context", "Chat messages between players of the online game World of Warcraft: groups, dungeons, raids, trading." } };
            if (from != null) body["source_lang"] = from.ToUpperInvariant();
            var r = await Http.Post(url, body, new Dictionary<string, string> { { "Authorization", "DeepL-Auth-Key " + key } }).ConfigureAwait(false);
            switch (r.Item1)
            {
                case 200: break;
                case 403: throw new ServiceException(Lang.T("DeepL lehnt den Schlüssel ab. Bitte in den Einstellungen prüfen."), true);
                case 456: throw new ServiceException(Lang.T("Das DeepL-Zeichenguthaben ist aufgebraucht."), true);
                case 429: case 529: throw new ServiceException(Lang.T("DeepL ist gerade überlastet. Versuch es gleich noch einmal."), false);
                default: throw new ServiceException(Lang.T("DeepL meldet Fehler ") + r.Item1 + ".", r.Item1 < 500);
            }
            object list;
            var result = r.Item2.TryGetValue("translations", out list) && list is IEnumerable
                ? ((IEnumerable)list).Cast<Dictionary<string, object>>().Select(t => (string)t["text"]).ToArray() : new string[0];
            if (result.Length != texts.Length) throw new ServiceException(Lang.T("DeepL hat unvollständig geantwortet."), false);
            return result;
        }
    }
}
