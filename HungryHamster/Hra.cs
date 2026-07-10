#nullable disable  

using System;
using System.Collections.Generic;
using System.Drawing;

namespace HungryHamster
{
    public enum Stav { nezacala, bezi, vyhra, prohra }
    enum StisknutaSipka { zadna, doleva, nahoru, doprava, dolu }

    abstract class Prvek { }

    abstract class PohyblivyPrvek : Prvek
    {
        public Mapa mapa;
        public int x, y;
        public int Smer;          // 0=doleva 1=nahoru 2=doprava 3=dolu, -1=stojí

        // kde prvek stál na začátku tiku (kvůli detekci "prohození" při kolizi)
        public int predchoziX, predchoziY;

        public abstract void UdelejKrok();

        // posun souřadnic pro jednotlivé směry
        protected static readonly int[] dX = { -1, 0, +1, 0 };
        protected static readonly int[] dY = { 0, -1, 0, +1 };
    }
    class Krecek : PohyblivyPrvek
    {
        public int startX, startY;   // kam se vrací po chycení

        public Krecek(Mapa mapa, int kdeX, int kdeY)
        {
            this.mapa = mapa;
            x = startX = kdeX;
            y = startY = kdeY;
            Smer = -1;               // na začátku stojí
        }

        public void VratNaStart()
        {
            x = startX; y = startY; Smer = -1;
        }

        public override void UdelejKrok()
        {
            predchoziX = x; predchoziY = y;

            // 1) požadovaný směr z klávesnice
            int pozadovany = SipkaNaSmer(mapa.stisknutaSipka);

            // 2) pokud lze zatočit do požadovaného směru, zatoč
            if (pozadovany != -1 && mapa.MuzeKrecek(x + dX[pozadovany], y + dY[pozadovany]))
                Smer = pozadovany;

            // 3) posun v aktuálním směru
            if (Smer != -1)
            {
                int nx = x + dX[Smer];
                int ny = y + dY[Smer];

                if (mapa.MuzeKrecek(nx, ny))
                {
                    x = nx; y = ny;
                    mapa.KrecekVstoupil(nx, ny);   // sní jídlo / spustí power-up / východ

                    // tunel: přeskoč na druhý konec páru a vyjeď z něj ve
                    // STEJNÉM směru (o políčko dál, ať hned neteleportuje zpět)
                    if (mapa.JeTunel(x, y))
                    {
                        System.Drawing.Point cil = mapa.DruhyKonecTunelu(x, y);
                        int vx = cil.X + dX[Smer];
                        int vy = cil.Y + dY[Smer];
                        if (mapa.MuzeKrecek(vx, vy)) { x = vx; y = vy; }
                        else { x = cil.X; y = cil.Y; }
                        mapa.KrecekVstoupil(x, y);   // sníst jídlo i na políčku za tunelem
                    }
                }
                else
                {
                    Smer = -1; // narazil do zdi → zastaví se, dokud hráč nezmáčkne jiný směr
                }
            }
        }

        static int SipkaNaSmer(StisknutaSipka s)
        {
            switch (s)
            {
                case StisknutaSipka.doleva: return 0;
                case StisknutaSipka.nahoru: return 1;
                case StisknutaSipka.doprava: return 2;
                case StisknutaSipka.dolu: return 3;
                default: return -1;
            }
        }
    }

    class Prisera : PohyblivyPrvek
    {
        public int startX, startY, startSmer;

        public int krokKazdy = 2;
        int citac = 0;

        public Prisera(Mapa mapa, int kdeX, int kdeY, char charSmer)
        {
            this.mapa = mapa;
            x = startX = kdeX;
            y = startY = kdeY;
            Smer = startSmer = "<^>v".IndexOf(charSmer);
        }

        public void VratNaStart()
        {
            x = startX; y = startY; Smer = startSmer; citac = 0;
        }

        public override void UdelejKrok()
        {
            predchoziX = x; predchoziY = y;

            citac++;
            if (citac < krokKazdy) return;   // tenhle tik ještě nemá krok
            citac = 0;

            int opacny = (Smer == -1) ? -1 : (Smer + 2) % 4;

            int nejlepsiSmer = -1;
            int nejlepsiVzdalenost = mapa.PanikaAktivni ? int.MinValue : int.MaxValue;

            for (int s = 0; s < 4; s++)
            {
                if (s == opacny) continue;
                int nx = x + dX[s];
                int ny = y + dY[s];
                if (!mapa.MuzePrisera(nx, ny)) continue;

                int vzdalenost = Math.Abs(nx - mapa.krecek.x) + Math.Abs(ny - mapa.krecek.y);

                bool lepsi = mapa.PanikaAktivni ? (vzdalenost > nejlepsiVzdalenost)
                                                : (vzdalenost < nejlepsiVzdalenost);
                if (lepsi)
                {
                    nejlepsiVzdalenost = vzdalenost;
                    nejlepsiSmer = s;
                }
            }

            // slepá ulička – povol i couvání
            if (nejlepsiSmer == -1 && opacny != -1 && mapa.MuzePrisera(x + dX[opacny], y + dY[opacny]))
                nejlepsiSmer = opacny;

            if (nejlepsiSmer != -1)
            {
                Smer = nejlepsiSmer;
                x += dX[Smer];
                y += dY[Smer];
            }
        }
    }

    class Mapa
    {
        // syrová data jednoho levelu (tak jak se načtou z textového souboru)
        class SyrovyLevel
        {
            public int sirka, vyska;
            public string[] radky;
        }

        char[,] plan;             // POUZE statické dlaždice (viz legenda dole)
        int sirka, vyska;

        public int ZbyvaJidla;
        public int Zivoty = 3;
        public Stav stav = Stav.nezacala;

        public Krecek krecek;
        public List<Prisera> prisery;
        List<System.Drawing.Point> tunely;   // pozice všech dlaždic 'T'

        public StisknutaSipka stisknutaSipka;

        // ---- power-up / panika  ----
        public bool PanikaAktivni { get { return panikaCasovac > 0; } }
        int panikaCasovac = 0;
        const int PANIKA_DELKA = 60;   // v tikách (60 tiků ≈ 6 s při intervalu 100 ms)

        // ---- levely ----
        List<SyrovyLevel> levely;
        int aktualniLevel = 0;

        // názvy a barvy jednotlivých úrovní (podle pořadí v plan.txt)
        static readonly string[] NAZVY = { "Klec", "Pokoj", "Zahrada" };
        static readonly Color[] BARVY = {
            Color.FromArgb(150, 113, 74),   // 1. klec –
            Color.FromArgb(200, 148, 92),   // 2. pokoj 
            Color.FromArgb(116, 158, 92),   // 3. zahrada 
        };
        public int CisloLevelu { get { return aktualniLevel + 1; } }
        public string NazevLevelu
        {
            get { return aktualniLevel < NAZVY.Length ? NAZVY[aktualniLevel] : "Úroveň " + CisloLevelu; }
        }
        Color BarvaLevelu()
        {
            return aktualniLevel < BARVY.Length ? BARVY[aktualniLevel] : Color.Black;
        }

        // ---- grafika ----
        Bitmap[] ikonky;
        int sx;                   // velikost jednoho čtverečku (bere se z výšky PNG)
        Bitmap buffer;            // skrytá bitmapa proti blikání

        public Mapa(string cestaMapa, string cestaIkonky)
        {
            NactiIkonky(cestaIkonky);
            NactiVsechnyLevely(cestaMapa);
            NactiLevel(0);
            stav = Stav.bezi;
        }

        // ============================ NAČÍTÁNÍ ============================
        // Formát plan.txt: pro každý level řádek se šířkou, řádek s výškou, pak 'výška' řádků mapy.
        // Levely jdou za sebou (oddělené prázdným řádkem).
        //
        // Znaky v mapě:
        //   ' ' prázdno (podlaha)   'X' zeď          '.' jídlo
        //   '*' power-up            'E' zavřený vých. 'e' otevřený východ
        //   'T' tunel               'H' křeček        '<^>v' příšera + její směr

        void NactiVsechnyLevely(string cesta)
        {
            levely = new List<SyrovyLevel>();
            using (var sr = new System.IO.StreamReader(cesta))
            {
                string radek;
                while ((radek = PrectiNeprazdny(sr)) != null)
                {
                    var lvl = new SyrovyLevel();
                    lvl.sirka = int.Parse(radek);
                    lvl.vyska = int.Parse(PrectiNeprazdny(sr));
                    lvl.radky = new string[lvl.vyska];
                    for (int i = 0; i < lvl.vyska; i++)
                        lvl.radky[i] = sr.ReadLine();
                    levely.Add(lvl);
                }
            }
        }

        static string PrectiNeprazdny(System.IO.StreamReader sr)
        {
            string s;
            do { s = sr.ReadLine(); } while (s != null && s.Trim() == "");
            return s;
        }

        void NactiLevel(int cislo)
        {
            aktualniLevel = cislo;
            SyrovyLevel lvl = levely[cislo];
            sirka = lvl.sirka;
            vyska = lvl.vyska;
            plan = new char[sirka, vyska];
            prisery = new List<Prisera>();
            tunely = new List<System.Drawing.Point>();
            ZbyvaJidla = 0;
            panikaCasovac = 0;

            for (int y = 0; y < vyska; y++)
            {
                string radek = lvl.radky[y];
                for (int x = 0; x < sirka; x++)
                {
                    char znak = radek[x];
                    switch (znak)
                    {
                        case 'H':
                            krecek = new Krecek(this, x, y);
                            plan[x, y] = ' ';        // pod křečkem je podlaha
                            break;

                        case '<':
                        case '^':
                        case '>':
                        case 'v':
                            prisery.Add(new Prisera(this, x, y, znak));
                            plan[x, y] = ' ';        // pod příšerou je podlaha
                            break;

                        case '.':
                            plan[x, y] = '.';
                            ZbyvaJidla++;
                            break;

                        case '*':
                            plan[x, y] = '*';
                            ZbyvaJidla++;            // power-up se taky počítá jako jídlo
                            break;

                        case 'T':
                            plan[x, y] = 'T';
                            tunely.Add(new System.Drawing.Point(x, y));
                            break;

                        default:
                            plan[x, y] = znak;       // ' ', 'X', 'E', 'e'
                            break;
                    }
                }
            }

            // rychlost příšer (větší číslo = pomalejší; křeček se hýbe každý tik)
            // 2. level pomalé, 3. level rychlejší, ale stále pomalejší než křeček
            foreach (var p in prisery)
                p.krokKazdy = (cislo >= 2) ? 2 : 3;
        }


        bool VMape(int x, int y)
        {
            return x >= 0 && y >= 0 && x < sirka && y < vyska;
        }

        // kam smí křeček: cokoli kromě zdi a zavřeného východu
        public bool MuzeKrecek(int x, int y)
        {
            if (!VMape(x, y)) return false;
            char c = plan[x, y];
            return c != 'X' && c != 'E';
        }

        // kam smí příšera: ne zeď, ne východ a ne na jinou příšeru
        public bool MuzePrisera(int x, int y)
        {
            if (!VMape(x, y)) return false;
            char c = plan[x, y];
            if (c == 'X' || c == 'E' || c == 'e') return false;
            foreach (var p in prisery)
                if (p.x == x && p.y == y) return false;
            return true;
        }

        public bool JeTunel(int x, int y)
        {
            return VMape(x, y) && plan[x, y] == 'T';
        }

        // druhý konec tunelu. Tunely se párují v pořadí načtení: 0-1, 2-3, ...
        // (i ^ 1 vrátí souseda v páru: 0<->1, 2<->3, ...)
        public System.Drawing.Point DruhyKonecTunelu(int x, int y)
        {
            for (int i = 0; i < tunely.Count; i++)
                if (tunely[i].X == x && tunely[i].Y == y)
                    return tunely[i ^ 1];
            return new System.Drawing.Point(x, y);
        }

        // co se stane, když křeček vstoupí na políčko
        public void KrecekVstoupil(int x, int y)
        {
            char c = plan[x, y];

            if (c == '.')
            {
                plan[x, y] = ' ';
                ZbyvaJidla--;
                if (ZbyvaJidla == 0) OtevriVychod();
            }
            else if (c == '*')
            {
                plan[x, y] = ' ';
                ZbyvaJidla--;
                if (ZbyvaJidla == 0) OtevriVychod();
                panikaCasovac = PANIKA_DELKA;    // spustí odpuzující efekt
            }
            else if (c == 'e')
            {
                DokoncenLevel();
            }
        }

        void OtevriVychod()
        {
            for (int x = 0; x < sirka; x++)
                for (int y = 0; y < vyska; y++)
                    if (plan[x, y] == 'E') plan[x, y] = 'e';
        }

        void DokoncenLevel()
        {
            if (aktualniLevel + 1 < levely.Count)
                NactiLevel(aktualniLevel + 1);   // další level (životy zůstávají)
            else
                stav = Stav.vyhra;               // poslední level → výhra
        }

        // ========================= HERNÍ KROK =========================

        public void PohniVsemiPrvky(StisknutaSipka sipka)
        {
            stisknutaSipka = sipka;

            if (panikaCasovac > 0) panikaCasovac--;

            krecek.UdelejKrok();          // nejdřív křeček
            foreach (var p in prisery)    // pak příšery (jdou za ním)
                p.UdelejKrok();

            ZkontrolujKolize();
        }

        void ZkontrolujKolize()
        {
            if (PanikaAktivni) return;    // během paniky křeček smrdí a nedá se chytit

            foreach (var p in prisery)
            {
                bool prekryv = p.x == krecek.x && p.y == krecek.y;

                // "prohození": křeček a příšera si v jednom tiku vyměnili políčka
                bool prohozeni = p.x == krecek.predchoziX && p.y == krecek.predchoziY
                              && p.predchoziX == krecek.x && p.predchoziY == krecek.y;

                if (prekryv || prohozeni)
                {
                    ZtratZivot();
                    return;
                }
            }
        }

        void ZtratZivot()
        {
            Zivoty--;
            if (Zivoty <= 0)
            {
                stav = Stav.prohra;
                return;
            }
            // respawn: vrátit křečka i příšery na start, snědené jídlo zůstane snědené
            krecek.VratNaStart();
            foreach (var p in prisery) p.VratNaStart();
        }

        // ========================= VYKRESLOVÁNÍ =========================
        // Pořadí ikonek v ikonky.png (vedle sebe, každá čtvereček stejné velikosti):
        //   0 podlaha/prázdno | 1 jídlo | 2 power-up | 3 zeď |
        //   4 zavřený východ  | 5 otevřený východ    | 6 tunel |
        //   7 křeček          | 8 příšera             | 9 příšera při panice
        // Šířka jednoho čtverečku se bere z VÝŠKY obrázku

        static int IndexStatickeDlazdice(char c)
        {
            switch (c)
            {
                case ' ': return 0;
                case '.': return 1;
                case '*': return 2;
                case 'X': return 3;
                case 'E': return 4;
                case 'e': return 5;
                case 'T': return 6;
                default: return 0;
            }
        }

        // Vykreslí CELOU mapu roztaženou tak, aby vyplnila okno (a vycentruje ji).
        public void VykresliSe(Graphics g, int sirkaPixely, int vyskaPixely)
        {
            // velikost jedné dlaždice tak, aby se celá mapa vešla a vyplnila okno
            int dlazdice = Math.Min(sirkaPixely / sirka, vyskaPixely / vyska);
            if (dlazdice < 1) dlazdice = 1;

            int celkovaW = dlazdice * sirka;
            int celkovaH = dlazdice * vyska;
            int ox = (sirkaPixely - celkovaW) / 2;   // vycentrování v okně
            int oy = (vyskaPixely - celkovaH) / 2;

            if (buffer == null || buffer.Width != sirkaPixely || buffer.Height != vyskaPixely)
            {
                if (buffer != null) buffer.Dispose();
                buffer = new Bitmap(sirkaPixely, vyskaPixely);
            }

            using (Graphics bg = Graphics.FromImage(buffer))
            {
                bg.Clear(BarvaLevelu());   // okolí bludiště v barvě úrovně
                bg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                bg.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;

                // 1) dlaždice
                for (int x = 0; x < sirka; x++)
                    for (int y = 0; y < vyska; y++)
                        bg.DrawImage(ikonky[IndexStatickeDlazdice(plan[x, y])],
                            new Rectangle(ox + x * dlazdice, oy + y * dlazdice, dlazdice, dlazdice));

                // 2) příšery přes mapu
                foreach (var p in prisery)
                    bg.DrawImage(ikonky[PanikaAktivni ? 9 : 8],
                        new Rectangle(ox + p.x * dlazdice, oy + p.y * dlazdice, dlazdice, dlazdice));

                // 3) křeček navrch
                bg.DrawImage(ikonky[7],
                    new Rectangle(ox + krecek.x * dlazdice, oy + krecek.y * dlazdice, dlazdice, dlazdice));

                // 4) nahoře: číslo a název úrovně, životy, zbývající jídlo
                using (var f = new Font("Segoe UI", 12, FontStyle.Bold))
                    bg.DrawString(CisloLevelu + ". " + NazevLevelu +
                                  "    životy: " + Zivoty + "    jídlo: " + ZbyvaJidla,
                                  f, Brushes.White, 8, 4);
            }

            g.DrawImage(buffer, 0, 0);
        }
            void NactiIkonky(string cesta)
            {
                Bitmap bmp = new Bitmap(cesta);
                sx = bmp.Height;
                int pocet = bmp.Width / sx;
                ikonky = new Bitmap[pocet];
                for (int i = 0; i < pocet; i++)
                    ikonky[i] = bmp.Clone(new Rectangle(i * sx, 0, sx, sx),
                                          System.Drawing.Imaging.PixelFormat.DontCare);
            }
        }
    }