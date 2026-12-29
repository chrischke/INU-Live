using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace INULive
{
    // Beantwortet Anfragen, die das Addon über die Zwischenablage stellt (Format: Core/Bridge.lua im Addon).
    public class ClipboardBridge
    {
        const int MaxTexts = 20;
        static readonly Regex Head = new Regex(@"^#CDL\?(\d+);([a-z]{2}|-);([a-z]{2})$");
        readonly Pipeline pipeline;
        public ClipboardBridge(Pipeline pipeline) { this.pipeline = pipeline; }

        // null = keine Anfrage des Addons; solche Inhalte werden nicht angefasst
        public async Task<string> Answer(string clipboard)
        {
            if (clipboard == null || !clipboard.StartsWith("#CDL?") || clipboard.Length > 20000) return null;
            string[] lines = clipboard.Replace("\r", "").TrimEnd('\n').Split('\n');
            var head = Head.Match(lines[0]);
            if (!head.Success || lines.Length < 3 || lines[lines.Length - 1] != "#CDL.") return null;
            string id = head.Groups[1].Value, from = head.Groups[2].Value, to = head.Groups[3].Value;
            var texts = new List<string>();
            for (int i = 1; i < lines.Length - 1; i++)
            {
                string number = i + " ";
                if (!lines[i].StartsWith(number)) return null;
                texts.Add(lines[i].Substring(number.Length));
            }
            if (texts.Count > MaxTexts || !Languages.Codes.Contains(to)) return Format("!", id, new[] { Lang.T("Diese Anfrage kann das Programm nicht übersetzen.") });
            try { return Format("=", id, await pipeline.TranslateAll(texts.ToArray(), from == "-" ? null : from, to)); }
            catch (ServiceException e) { return Format("!", id, new[] { e.Message }); }
        }

        static string Format(string kind, string id, IEnumerable<string> texts)
        {
            var sb = new StringBuilder("#CDL" + kind + id + "\r\n");
            int n = 0;
            foreach (string t in texts) sb.Append(++n).Append(' ').Append(Regex.Replace(t, @"[\r\n\t|]+", " ").Trim()).Append("\r\n");
            return sb.Append("#CDL.\r\n").ToString();
        }
    }
}
