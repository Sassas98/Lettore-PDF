

using System.Windows.Forms.Design.Behavior;
using static UglyToad.PdfPig.Core.PdfSubpath;

namespace WinFormsLettorePDF
{

    public partial class Form1 : Form
    {
        private bool play = false;
        private string filePath = "";
        private int page = 0;
        private int pageIndex = 0;
        private int speed = 100;
        private List<List<string>> pages = [];
        private const int WM_APPCOMMAND = 0x0319;
        private const int APPCOMMAND_MEDIA_PLAY_PAUSE = 14;
        private const int APPCOMMAND_MEDIA_STOP = 13;
        private const int APPCOMMAND_MEDIA_NEXTTRACK = 11;
        private const int APPCOMMAND_MEDIA_PREVIOUSTRACK = 12;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_APPCOMMAND)
            {
                int cmd = GET_APPCOMMAND_LPARAM(m.LParam);

                switch (cmd)
                {
                    case APPCOMMAND_MEDIA_PLAY_PAUSE:
                        button1_Click(null!, null!);
                        m.Result = IntPtr.Zero;
                        return;

                    case APPCOMMAND_MEDIA_STOP:
                        m.Result = IntPtr.Zero;
                        return;

                    case APPCOMMAND_MEDIA_NEXTTRACK:
                        m.Result = IntPtr.Zero;
                        return;

                    case APPCOMMAND_MEDIA_PREVIOUSTRACK:
                        m.Result = IntPtr.Zero;
                        return;
                }
            }

            base.WndProc(ref m);
        }

        private static int GET_APPCOMMAND_LPARAM(IntPtr lParam)
        {
            return ((short)(((long)lParam >> 16) & 0xFFFF)) & ~0xF000;
        }

        public Form1()
        {
            InitializeComponent();
            var (path, indice, indicePagina, vel) = Funzioni.Load();
            filePath = path;
            page = indice;
            pageIndex = indicePagina;
            speed = vel;
            textBox1.Text = filePath;
            numericUpDown1.Value = page;
            numericUpDown2.Value = speed;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!play)
            {
                play = true;
                button1.Text = "Stop";
                try
                {
                    this.pages = Funzioni.Extract(this.filePath);
                }
                catch
                {
                    play = false;
                    button1.Text = "Play";
                    MessageBox.Show("Errore nell'apertura del file PDF.");
                    return;
                }
                if (page >= pages.Count())
                {
                    play = false;
                    button1.Text = "Play";
                    MessageBox.Show($"Pagina oltre il limite del documento ({pages.Count}).");
                }
                var pagina = pages[this.page];
                Task.Run(() =>
                {
                    while (page < pages.Count)
                    {
                        LeggiPagina(Funzioni.EstraiFrasi(pagina));
                        if (!play) break;
                        numericUpDown1.Value = ++page;
                        Funzioni.Save(this.filePath, this.page, this.pageIndex, speed);
                        pagina = pages[page];
                    }
                });
            }
            else
            {
                textBox2.Text = string.Empty;
                play = false;
                button1.Text = "Play";
                Funzioni.StopLine();
            }
        }

        private void LeggiPagina(List<string> pagina)
        {
            byte[] d1 = [], d2 = [];
            var list = new List<Task>();
            pageIndex = pageIndex >= pagina.Count ? 0 : pageIndex;
            d1 = Funzioni.Syntetize(pagina[pageIndex], speed).GetAwaiter().GetResult();
            while (pageIndex < pagina.Count)
            {
                textBox2.Text = pagina[pageIndex];
                list.Add(Funzioni.ReadLine(d1));
                if (pageIndex + 1 < pagina.Count)
                    list.Add(Task.Run(async () => d2 = await Funzioni.Syntetize(pagina[pageIndex + 1], speed)));
                Task.WaitAll([.. list]);
                d1 = d2;
                list.Clear();
                Funzioni.Save(this.filePath, this.page, this.pageIndex++, speed);
                if (!play) return;
            }
            pageIndex = 0;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            if (play) textBox1.Text = this.filePath;
            else
            {
                this.filePath = textBox1.Text;
                Funzioni.Save(this.filePath, this.page, this.pageIndex, speed);
            }
        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            if (play) numericUpDown1.Value = this.page;
            else
            {
                this.page = (int)numericUpDown1.Value;
                pageIndex = 0;
                Funzioni.Save(this.filePath, this.page, 0, speed);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void numericUpDown2_ValueChanged(object sender, EventArgs e)
        {
            if (play) numericUpDown2.Value = this.speed;
            else
            {
                this.speed = (int)numericUpDown2.Value;
                Funzioni.Save(this.filePath, this.page, this.pageIndex, speed);
            }
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {

        }

        private void openFileDialog1_FileOk(object sender, System.ComponentModel.CancelEventArgs e)
        {

        }
    }
}
