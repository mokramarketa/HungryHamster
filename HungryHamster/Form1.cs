#nullable disable

using System;
using System.Drawing;
using System.Windows.Forms;

namespace HungryHamster
{
    public partial class Form1 : Form
    {
        // čtyři obrazovky hry
        enum Obrazovka { uvod, hra, vyhra, prohra }
        Obrazovka obrazovka = Obrazovka.uvod;

        Mapa mapa;
        Graphics g;
        Bitmap buffer;                     
        Bitmap imgUvod, imgVyhra, imgProhra;   // celoobrazovkové obrázky

        public Form1()
        {
            InitializeComponent();
            button1.Visible = false;        

            imgUvod = NactiObrazek("uvod.png");
            imgVyhra = NactiObrazek("vyhra.png");
            imgProhra = NactiObrazek("prohra.png");

            timer1.Enabled = true;             // časovač běží pořád; podle obrazovky dělá různé věci
        }

        // načte obrázek; když ještě neexistuje, vrátí null
        static Bitmap NactiObrazek(string cesta)
        {
            try { return new Bitmap(cesta); }
            catch { return null; }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (g == null) g = CreateGraphics();   // vytvoříme až když okno existuje

            if (obrazovka == Obrazovka.hra)
            {
                mapa.PohniVsemiPrvky(stisknutaSipka);
                mapa.VykresliSe(g, ClientSize.Width, ClientSize.Height);
                this.Text = "Hungry Hamster – " + mapa.CisloLevelu + ". " + mapa.NazevLevelu +
                            "   |   zbývá jídla: " + mapa.ZbyvaJidla + "   životy: " + mapa.Zivoty;

                if (mapa.stav == Stav.vyhra) obrazovka = Obrazovka.vyhra;
                if (mapa.stav == Stav.prohra) obrazovka = Obrazovka.prohra;
            }
            else
            {
                Bitmap img = obrazovka == Obrazovka.uvod ? imgUvod
                           : obrazovka == Obrazovka.vyhra ? imgVyhra
                                                          : imgProhra;
                KresliObrazovku(img, obrazovka);
            }
        }

        // vykreslí celoobrazovkový obrázek (nebo náhradní barvu s textem) + spodní nápovědu
        void KresliObrazovku(Bitmap img, Obrazovka o)
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            if (buffer == null || buffer.Width != w || buffer.Height != h)
            {
                if (buffer != null) buffer.Dispose();
                buffer = new Bitmap(w, h);
            }

            using (Graphics bg = Graphics.FromImage(buffer))
            {
                if (img != null)
                {
                    bg.DrawImage(img, new Rectangle(0, 0, w, h));
                }
                else   
                {
                    Color pozadi = o == Obrazovka.uvod ? Color.FromArgb(60, 60, 90)
                                 : o == Obrazovka.vyhra ? Color.FromArgb(40, 120, 60)
                                                        : Color.FromArgb(120, 40, 40);
                    bg.Clear(pozadi);
                    string t = o == Obrazovka.uvod ? "HUNGRY HAMSTER"
                             : o == Obrazovka.vyhra ? "VÝHRA!" : "PROHRA!";
                    using (var f = new Font("Segoe UI", 40, FontStyle.Bold))
                        bg.DrawString(t, f, Brushes.White, 40, h / 2 - 70);
                }

                using (var fh = new Font("Segoe UI", 16))
                    bg.DrawString("Klikni myší nebo stiskni Enter", fh, Brushes.White, 40, h - 48);
            }

            g.DrawImage(buffer, 0, 0);
        }

        void StartHry()
        {
            mapa = new Mapa("plan.txt", "ikonky.png");
            stisknutaSipka = StisknutaSipka.zadna;
            obrazovka = Obrazovka.hra;
        }

        // reakce na klik / Enter podle toho, na jaké obrazovce jsme
        void Potvrdit()
        {
            if (obrazovka == Obrazovka.uvod)
                StartHry();
            else if (obrazovka == Obrazovka.vyhra || obrazovka == Obrazovka.prohra)
                obrazovka = Obrazovka.uvod;   // zpět na úvod; odtud další klik spustí novou hru
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Potvrdit();
            base.OnMouseDown(e);
        }

        // Po změně velikosti okna zahodíme staré Graphics – to si drží
        // původní velikost plochy a kreslilo by jen do starého obdélníku.
        // Nové se vytvoří v nejbližším tiku (viz timer1_Tick).
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (g != null) { g.Dispose(); g = null; }
        }

        private void button1_Click(object sender, EventArgs e) { Potvrdit(); }

        // Nepřetržitý pohyb: šipka nastaví směr, který drží, dokud hráč nezmáčkne jiný.
        StisknutaSipka stisknutaSipka = StisknutaSipka.zadna;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (obrazovka == Obrazovka.hra)
            {
                switch (keyData)
                {
                    case Keys.Up: stisknutaSipka = StisknutaSipka.nahoru; return true;
                    case Keys.Down: stisknutaSipka = StisknutaSipka.dolu; return true;
                    case Keys.Left: stisknutaSipka = StisknutaSipka.doleva; return true;
                    case Keys.Right: stisknutaSipka = StisknutaSipka.doprava; return true;
                }
            }
            else if (keyData == Keys.Enter || keyData == Keys.Space)
            {
                Potvrdit();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Form1_KeyUp(object sender, KeyEventArgs e) { }
    }
}