using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace INULive
{
    // Übersetzt für das Addon (über die Zwischenablage) und für das Schreibfeld; achtet auf Tageslimit und Zwischenspeicher.
    public class Pipeline
    {
        const int CacheSize = 500;
        readonly Settings settings;
        readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        readonly Queue<string> cacheOrder = new Queue<string>();
        ITranslator translator;
        string lastKey; Task<string> last; // zuletzt Geschriebenes: Enter nach der Vorschau kostet nichts und wartet nicht doppelt

        public bool Ready { get { return translator != null; } }

        public Pipeline(Settings settings) { this.settings = settings; Reconfigure(); }

        public void Reconfigure() { translator = settings.CreateTranslator(); lastKey = null; }

        static string Key(string text, string to) { return to + "\n" + text; }

        void Remember(string text, string translation)
        {
            if (!cache.ContainsKey(text)) cacheOrder.Enqueue(text);
            cache[text] = translation;
            while (cacheOrder.Count > CacheSize) cache.Remove(cacheOrder.Dequeue());
        }

        // Mehrere Texte für das Addon; bereits Übersetztes kommt aus dem Zwischenspeicher
        public async Task<string[]> TranslateAll(string[] texts, string from, string to)
        {
            if (translator == null) throw new ServiceException(Lang.T("Im Programm ist noch kein Übersetzungsdienst eingetragen."), true);
            var result = new Dictionary<string, string>();
            foreach (string t in texts) { string known; if (cache.TryGetValue(Key(t, to), out known)) result[t] = known; }
            string[] open = texts.Where(t => !result.ContainsKey(t)).Distinct().ToArray();
            if (open.Length > 0)
            {
                if (!settings.Spend(open.Sum(t => t.Length), DateTime.Now)) throw new ServiceException(Lang.T("Tageslimit erreicht. Es lässt sich im Programm erhöhen."), true);
                string[] fresh = await translator.Translate(open, from, to);
                for (int i = 0; i < open.Length; i++) { result[open[i]] = fresh[i]; Remember(Key(open[i], to), fresh[i]); }
            }
            return texts.Select(t => result[t]).ToArray();
        }

        // Eigener Text -> Fremdsprache. Die Vorschau beim Tippen lässt ein Fünftel des Tageslimits für Enter und das Addon übrig.
        public Task<string> Write(string text, string target, bool preview = false)
        {
            string key = settings.Native + ">" + Key(text, target);
            if (key == lastKey && !last.IsFaulted) return last;
            if (translator == null) throw new ServiceException(Lang.T("Bitte zuerst in den Einstellungen den DeepL-Schlüssel eintragen."), true);
            if (!settings.Spend(text.Length, DateTime.Now, preview ? settings.DailyLimit / 5 : 0))
                throw new ServiceException(preview ? Lang.T("Tageslimit fast erreicht. Übersetzt wird jetzt erst mit Enter.") : Lang.T("Tageslimit erreicht. Es lässt sich in den Einstellungen erhöhen."), true);
            lastKey = key;
            return last = OneLine(translator.Translate(new[] { text }, settings.Native, target));
        }

        static async Task<string> OneLine(Task<string[]> answer) { return (await answer)[0].Replace("\r", "").Replace("\n", " ").Trim(); }
    }
}
