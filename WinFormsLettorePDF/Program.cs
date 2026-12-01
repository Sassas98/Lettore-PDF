using KokoroSharp;

namespace WinFormsLettorePDF
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Funzioni.engine = KokoroWavSynthesizer.LoadModelAsync().GetAwaiter().GetResult();
            var voicePath = Path.Combine(
                AppContext.BaseDirectory, "voices", "im_nicola.npy");

            using (var stream = File.OpenRead(voicePath))
            {
                Funzioni.sara = new KokoroSharp.Core.KokoroVoice
                {
                    Name = "im_nicola",
                    Features = NumSharp.np.Load<float[,,]>(stream)
                };
            }
            Application.Run(new Form1());
        }
    }
}