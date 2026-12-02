using KokoroSharp.Core;
using KokoroSharp;
using System.Speech.Synthesis;
using System.Text.Json;
using UglyToad.PdfPig;
using static System.Net.Mime.MediaTypeNames;
using System.Media;
using NAudio.Utils;
using NAudio.Wave;
using KokoroSharp.Processing;
using System.Text.RegularExpressions;

namespace WinFormsLettorePDF
{
    public static class Funzioni
    {
        public static List<List<string>> Extract(string pdfPath)
        {
            var result = new List<List<string>>();

            using var document = PdfDocument.Open(pdfPath);

            foreach (UglyToad.PdfPig.Content.Page page in document.GetPages())
            {
                var pageLines = new List<string>();

                var wordsByLine = page
                    .GetWords()
                    .GroupBy(w => Math.Round(w.BoundingBox.Bottom, 1))
                    .OrderByDescending(g => g.Key);

                foreach (var line in wordsByLine)
                {
                    var lineText = string.Join(
                        " ",
                        line.OrderBy(w => w.BoundingBox.Left)
                            .Select(w => w.Text)
                    );

                    if (!string.IsNullOrWhiteSpace(lineText))
                        pageLines.Add(lineText);
                }

                result.Add(pageLines);
            }

            return result;
        }

        public static List<string> EstraiFrasi(List<string> righe)
        {
            var frasi = new List<string>();
            string testo = Regex.Replace(string.Join(" ", righe), @"\s+", " ").Trim();

            var abbreviazioni = new HashSet<string>(
                System.StringComparer.OrdinalIgnoreCase)
    {
        "mr", "mrs", "ms", "dr", "prof", "dott", "dott.ssa",
        "sig", "sig.ra", "avv", "ing",
        "art", "cap", "pag", "fig", "vol", "n", "cfr", "es",
        "p.es", "e.g", "i.e", "a.c", "d.c"
    };
            var finali = Regex.Matches(testo, @"[.!?]+[""”»’')\]]*(?=\s|$)");

            int inizio = 0;

            foreach (Match finale in finali)
            {
                if (finale.Value[0] == '.' &&
                    (finale.Length == 1 || finale.Value[1] != '.'))
                {
                    int inizioParola = finale.Index;
                    while (inizioParola > inizio &&
                           (char.IsLetter(testo[inizioParola - 1]) ||
                            testo[inizioParola - 1] == '.'))
                    {
                        inizioParola--;
                    }

                    string parola = testo[inizioParola..finale.Index];

                    bool iniziale = parola.Length == 1 && char.IsUpper(parola[0]);
                    bool sigla = Regex.IsMatch(parola, @"^\p{Lu}(?:\.\p{Lu})+$");

                    if (abbreviazioni.Contains(parola) || iniziale || sigla)
                        continue;
                }

                int fine = finale.Index + finale.Length;
                frasi.Add(testo[inizio..fine].Trim());
                inizio = fine;
            }

            string resto = testo[inizio..].Trim();
            if (resto.Length > 0)
                frasi.Add(resto);

            return frasi;
        }

        public static KokoroWavSynthesizer engine;
        public static KokoroVoice sara;
        public static SoundPlayer player;

        public static async Task<byte[]> Syntetize(string text, int speed = 100)
        {
            var config = new KokoroTTSPipelineConfig { Speed = speed * 0.01f };
            return await engine.SynthesizeAsync(text.Fix(), sara, config);
        }

        public static async Task ReadLine(byte[] line)
        {
            await Task.Run(async () =>
            {
                using var wavStream = new MemoryStream();

                using (var writer = new WaveFileWriter(
                    new IgnoreDisposeStream(wavStream),
                    KokoroPlayback.waveFormat))
                {
                    await writer.WriteAsync(line, 0, line.Length);
                }

                wavStream.Position = 0;

                using var currentPlayer = new SoundPlayer(wavStream);
                player = currentPlayer;
                player.PlaySync();
            });
        }

        public static void StopLine()
        {
            player?.Stop();
        }

        public static string Fix(this string text)
        {
            string result = "";

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLetterOrDigit(c)
                    && BetweenSpaces(text, i)) i++;
                result += c;
            }
            return result;
        }

        private static bool BetweenSpaces(string text, int index)
        {
            if(index < 0 || index >= text.Length) return false;
            bool p = index == 0 || char.IsWhiteSpace(text[index - 1]);
            bool n = index == text.Length - 1 || char.IsWhiteSpace(text[index + 1]);
            return p && n;
        }

        public class Memo
        {
            public int Page { get; set; }
            public int PageIndex { get; set; }
            public string Path { get; set; } = string.Empty;
            public int Speed { get; set; }
        }

        public static void Save(string path, int page, int pageIndex, int speed)
        {
            File.WriteAllText(GetMemoPath(), JsonSerializer.Serialize(new Memo{Page = page, PageIndex = pageIndex, Path = path, Speed = speed}));
        }
        public static (string, int, int, int) Load()
        {
            if(File.Exists(GetMemoPath()) == false) return (string.Empty, 0, 0, 100);
            var lines = File.ReadAllLines(GetMemoPath());
            var memo = JsonSerializer.Deserialize<Memo>(string.Join("", lines));
            if(memo == null) return (string.Empty, 0, 0, 100);
            return (memo.Path, memo.Page, memo.PageIndex, memo.Speed);
        }
        private static string GetMemoPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appDir = Path.Combine(appData, "PDFReader");
            Directory.CreateDirectory(appDir);
            return Path.Combine(appDir, "memo.json");

        }
    }
}
