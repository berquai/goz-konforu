// Göz Konforu — sistem tepsisinde duran, hafif bir parlaklık ve renk filtresi aracı.
// Windows 8/10/11, 64 bit. Windows'un kendi Magnification API'sini kullanır:
// ekranın üstüne pencere koymaz, renkleri doğrudan ekran kartında dönüştürür.
// Derlemek için: derle.bat dosyasına çift tıklayın (ek yazılım gerekmez).

using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Göz Konforu")]
[assembly: AssemblyProduct("Göz Konforu")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyCompany("Berkay Çelik")]
[assembly: AssemblyCopyright("© 2026 Berkay Çelik")]

namespace GozKonforu
{
    [StructLayout(LayoutKind.Sequential)]
    struct MAGCOLOREFFECT
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 25)]
        public float[] transform;
    }

    static class Native
    {
        [DllImport("Magnification.dll", SetLastError = true)]
        public static extern bool MagInitialize();

        [DllImport("Magnification.dll", SetLastError = true)]
        public static extern bool MagUninitialize();

        [DllImport("Magnification.dll", SetLastError = true)]
        public static extern bool MagSetFullscreenColorEffect(ref MAGCOLOREFFECT effect);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
    }

    enum Filtre { Normal, Kagit, Sepya, KoyuMod, TersCevir, GriTon }

    // 5x5 renk matrisleri. Satır vektörü kuralı: [R G B A 1] x M
    // (satır = giriş kanalı, sütun = çıkış kanalı, 5. satır = sabit ekleme)
    static class Matris
    {
        public static float[,] Birim()
        {
            var m = new float[5, 5];
            for (int i = 0; i < 5; i++) m[i, i] = 1f;
            return m;
        }

        public static float[,] Carp(float[,] a, float[,] b)
        {
            var r = new float[5, 5];
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 5; j++)
                {
                    float t = 0f;
                    for (int k = 0; k < 5; k++) t += a[i, k] * b[k, j];
                    r[i, j] = t;
                }
            return r;
        }

        public static float[,] Diz(float[] v)
        {
            var m = new float[5, 5];
            for (int i = 0; i < 25; i++) m[i / 5, i % 5] = v[i];
            return m;
        }

        public static float[,] Kosegen(float r, float g, float b)
        {
            var m = Birim();
            m[0, 0] = r; m[1, 1] = g; m[2, 2] = b;
            return m;
        }

        // Ölçekle ve sabit ekle: çıkış = giriş * s + o
        public static float[,] Afin(float s, float o)
        {
            var m = Kosegen(s, s, s);
            m[4, 0] = o; m[4, 1] = o; m[4, 2] = o;
            return m;
        }

        public static float[,] FiltreMatrisi(Filtre f)
        {
            switch (f)
            {
                case Filtre.Kagit:
                    // Beyazlar krem kâğıt tonuna (#FFF2D6) iner, mavi ışık azalır.
                    return Kosegen(1.00f, 0.95f, 0.84f);

                case Filtre.Sepya:
                    // Klasik sepya, beyaz #FFE3B0 civarına gelecek şekilde ölçeklenmiş (patlama yok).
                    return Carp(Diz(new float[] {
                        0.393f, 0.349f, 0.272f, 0f, 0f,
                        0.769f, 0.686f, 0.534f, 0f, 0f,
                        0.189f, 0.168f, 0.131f, 0f, 0f,
                        0f,     0f,     0f,     1f, 0f,
                        0f,     0f,     0f,     0f, 1f }),
                        Kosegen(0.74f, 0.74f, 0.74f));

                case Filtre.KoyuMod:
                    // "Akıllı ters çevirme": parlaklığı ters çevirir ama renk tonlarını korur.
                    // Ardından zemin tam siyah değil koyu gri, yazı tam beyaz değil kırık beyaz olur.
                    return Carp(Diz(new float[] {
                         0.3333333f, -0.6666667f, -0.6666667f, 0f, 0f,
                        -0.6666667f,  0.3333333f, -0.6666667f, 0f, 0f,
                        -0.6666667f, -0.6666667f,  0.3333333f, 0f, 0f,
                         0f,          0f,          0f,         1f, 0f,
                         1f,          1f,          1f,         0f, 1f }),
                        Afin(0.88f, 0.07f));

                case Filtre.TersCevir:
                    return Diz(new float[] {
                        -1f,  0f,  0f, 0f, 0f,
                         0f, -1f,  0f, 0f, 0f,
                         0f,  0f, -1f, 0f, 0f,
                         0f,  0f,  0f, 1f, 0f,
                         1f,  1f,  1f, 0f, 1f });

                case Filtre.GriTon:
                    return Diz(new float[] {
                        0.299f, 0.299f, 0.299f, 0f, 0f,
                        0.587f, 0.587f, 0.587f, 0f, 0f,
                        0.114f, 0.114f, 0.114f, 0f, 0f,
                        0f,     0f,     0f,     1f, 0f,
                        0f,     0f,     0f,     0f, 1f });

                default:
                    return Birim();
            }
        }
    }

    class TepsiUygulamasi : ApplicationContext
    {
        const string UygulamaAdi = "GozKonforu";
        const string AyarAnahtari = @"Software\GozKonforu";
        const string BaslangicAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static readonly int[] Seviyeler = { 100, 80, 60, 40, 20 };

        readonly NotifyIcon simge;
        readonly ContextMenuStrip menu;
        ToolStripMenuItem baslangicOgesi;
        ToolStripMenuItem hatirlaticiOgesi;
        readonly System.Windows.Forms.Timer molaZamanlayici;
        const int MolaDakika = 20;
        const int MolaSaniye = 20;
        bool hatirlatici = false;
        bool molaSesi = true;
        ToolStripMenuItem sesOgesi;
        readonly System.Windows.Forms.Timer bitisZamanlayici;
        SoundPlayer zil;

        int parlaklik = 100;
        Filtre filtre = Filtre.Normal;
        bool ilkCalisma;

        public TepsiUygulamasi()
        {
            AyarlariYukle();
            if (ilkCalisma) BaslangicaEkle(true);

            menu = MenuOlustur();
            simge = new NotifyIcon();
            simge.ContextMenuStrip = menu;
            simge.MouseUp += SimgeTiklandi;
            simge.Visible = true;

            molaZamanlayici = new System.Windows.Forms.Timer();
            molaZamanlayici.Interval = MolaDakika * 60 * 1000;
            molaZamanlayici.Tick += MolaZamani;

            bitisZamanlayici = new System.Windows.Forms.Timer();
            bitisZamanlayici.Interval = MolaSaniye * 1000;
            bitisZamanlayici.Tick += MolaBitti;

            Uygula();
            HatirlaticiyiAyarla();

            SystemEvents.SessionSwitch += OturumDegisti;
            SystemEvents.DisplaySettingsChanged += EkranDegisti;
            SystemEvents.PowerModeChanged += GucDegisti;
        }

        // ---------- Menü ----------

        ContextMenuStrip MenuOlustur()
        {
            var m = new ContextMenuStrip();
            m.ShowImageMargin = false;
            m.ShowCheckMargin = true;

            m.Items.Add(Baslik("PARLAKLIK"));
            foreach (int s in Seviyeler)
            {
                var oge = new ToolStripMenuItem("%" + s);
                oge.Tag = s;
                oge.Click += delegate(object sndr, EventArgs e)
                {
                    parlaklik = (int)((ToolStripMenuItem)sndr).Tag;
                    Uygula();
                };
                m.Items.Add(oge);
            }

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Baslik("RENK FİLTRESİ"));
            FiltreOgesi(m, "Normal", Filtre.Normal);
            FiltreOgesi(m, "Kâğıt", Filtre.Kagit);
            FiltreOgesi(m, "Sepya", Filtre.Sepya);
            FiltreOgesi(m, "Koyu mod", Filtre.KoyuMod);
            FiltreOgesi(m, "Renkleri ters çevir", Filtre.TersCevir);
            FiltreOgesi(m, "Gri tonlama", Filtre.GriTon);

            m.Items.Add(new ToolStripSeparator());
            var sifirla = new ToolStripMenuItem("Sıfırla (Normal, %100)");
            sifirla.Click += delegate { parlaklik = 100; filtre = Filtre.Normal; Uygula(); };
            m.Items.Add(sifirla);

            hatirlaticiOgesi = new ToolStripMenuItem("Göz molası hatırlatıcısı (20-20-20)");
            hatirlaticiOgesi.Click += delegate
            {
                hatirlatici = !hatirlatici;
                HatirlaticiyiAyarla();
                AyarlariKaydet();
                if (hatirlatici)
                    simge.ShowBalloonTip(4000, "Göz molası açık",
                        "Her " + MolaDakika + " dakikada bir hatırlatacağım.", ToolTipIcon.Info);
            };
            m.Items.Add(hatirlaticiOgesi);

            sesOgesi = new ToolStripMenuItem("     Mola bitince ses çal");
            sesOgesi.Click += delegate
            {
                molaSesi = !molaSesi;
                if (!molaSesi) bitisZamanlayici.Stop();
                AyarlariKaydet();
                if (molaSesi) ZilCal(); // Sesi tanıyın diye bir kez çalar.
            };
            m.Items.Add(sesOgesi);

            baslangicOgesi = new ToolStripMenuItem("Windows ile başlat");
            baslangicOgesi.Click += delegate { BaslangicaEkle(!BaslangictaMi()); MenuyuGuncelle(); };
            m.Items.Add(baslangicOgesi);

            var hakkinda = new ToolStripMenuItem("Hakkında");
            hakkinda.Click += delegate { HakkindaGoster(); };
            m.Items.Add(hakkinda);

            var cikis = new ToolStripMenuItem("Çıkış");
            cikis.Click += delegate { Kapat(); };
            m.Items.Add(cikis);

            m.Opening += delegate { MenuyuGuncelle(); };
            return m;
        }

        static bool hakkindaAcik = false;

        static void HakkindaGoster()
        {
            if (hakkindaAcik) return; // Aynı pencere iki kez açılmasın.
            hakkindaAcik = true;
            try
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                MessageBox.Show(
                    "Göz Konforu " + v.Major + "." + v.Minor + "\n\n" +
                    "Bu uygulama Berkay Çelik tarafından geliştirilmiş ücretsiz bir yazılımdır.\n\n" +
                    "İletişim: berkcel@gmail.com",
                    "Hakkında", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally { hakkindaAcik = false; }
        }

        static ToolStripMenuItem Baslik(string metin)
        {
            var b = new ToolStripMenuItem(metin);
            b.Enabled = false;
            b.Font = new Font(SystemFonts.MenuFont, FontStyle.Bold);
            return b;
        }

        void FiltreOgesi(ContextMenuStrip m, string ad, Filtre f)
        {
            var oge = new ToolStripMenuItem(ad);
            oge.Tag = f;
            oge.Click += delegate(object sndr, EventArgs e)
            {
                filtre = (Filtre)((ToolStripMenuItem)sndr).Tag;
                Uygula();
            };
            m.Items.Add(oge);
        }

        void MenuyuGuncelle()
        {
            foreach (ToolStripItem i in menu.Items)
            {
                var oge = i as ToolStripMenuItem;
                if (oge == null || oge.Tag == null) continue;
                if (oge.Tag is int) oge.Checked = ((int)oge.Tag == parlaklik);
                else if (oge.Tag is Filtre) oge.Checked = ((Filtre)oge.Tag == filtre);
            }
            baslangicOgesi.Checked = BaslangictaMi();
            hatirlaticiOgesi.Checked = hatirlatici;
            sesOgesi.Checked = molaSesi;
            sesOgesi.Enabled = hatirlatici;
        }

        // ---------- 20-20-20 hatırlatıcısı ----------

        void HatirlaticiyiAyarla()
        {
            // Durdurup yeniden başlatmak sayacı sıfırlar.
            molaZamanlayici.Stop();
            bitisZamanlayici.Stop();
            if (hatirlatici) molaZamanlayici.Start();
        }

        void MolaZamani(object sender, EventArgs e)
        {
            simge.ShowBalloonTip(8000, "Göz molası 👀",
                "20 saniye boyunca en az 6 metre uzağa bak. Pencereden dışarısı idealdir." +
                (molaSesi ? "\nSüre bitince kısa bir sesle haber vereceğim." : ""),
                ToolTipIcon.None);
            if (molaSesi) { bitisZamanlayici.Stop(); bitisZamanlayici.Start(); }
        }

        void MolaBitti(object sender, EventArgs e)
        {
            bitisZamanlayici.Stop();
            if (molaSesi && hatirlatici) ZilCal();
        }

        void ZilCal()
        {
            try
            {
                if (zil == null) zil = new SoundPlayer(ZilSesiUret());
                zil.Play(); // Arka planda çalar, programı bekletmez.
            }
            catch { SystemSounds.Asterisk.Play(); }
        }

        // Dosya gerektirmeyen, bellekte üretilen yumuşak iki notalı çan sesi (La5 → Re6).
        static MemoryStream ZilSesiUret()
        {
            const int ornek = 44100;
            double[] notalar = { 880.0, 1174.66 };
            const double notaSuresi = 0.45;
            int notaOrnek = (int)(ornek * notaSuresi);
            int toplam = notaOrnek * notalar.Length;
            short[] veri = new short[toplam];

            for (int n = 0; n < notalar.Length; n++)
            {
                double f = notalar[n];
                for (int i = 0; i < notaOrnek; i++)
                {
                    double t = (double)i / ornek;
                    double giris = Math.Min(1.0, t / 0.01);   // tık sesini önleyen yumuşak başlangıç
                    double sonum = Math.Exp(-t * 6.0);        // çan gibi sönümlenme
                    double dalga = Math.Sin(2 * Math.PI * f * t)
                                 + 0.25 * Math.Sin(2 * Math.PI * f * 2 * t); // hafif tını
                    veri[n * notaOrnek + i] = (short)(dalga / 1.25 * giris * sonum * 0.30 * short.MaxValue);
                }
            }

            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            int veriBayt = toplam * 2;
            w.Write(new char[] { 'R', 'I', 'F', 'F' }); w.Write(36 + veriBayt);
            w.Write(new char[] { 'W', 'A', 'V', 'E' });
            w.Write(new char[] { 'f', 'm', 't', ' ' }); w.Write(16);
            w.Write((short)1); w.Write((short)1);          // PCM, mono
            w.Write(ornek); w.Write(ornek * 2);             // örnek hızı, bayt/sn
            w.Write((short)2); w.Write((short)16);          // blok hizası, bit
            w.Write(new char[] { 'd', 'a', 't', 'a' }); w.Write(veriBayt);
            foreach (short v in veri) w.Write(v);
            w.Flush();
            ms.Position = 0;
            return ms;
        }

        void SimgeTiklandi(object sender, MouseEventArgs e)
        {
            // Sol tık da aynı menüyü açsın.
            if (e.Button != MouseButtons.Left) return;
            MethodInfo goster = typeof(NotifyIcon).GetMethod("ShowContextMenu",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (goster != null) goster.Invoke(simge, null);
        }

        // ---------- Uygulama ----------

        void Uygula()
        {
            float b = parlaklik / 100f;
            float[,] m = Matris.Carp(Matris.FiltreMatrisi(filtre), Matris.Kosegen(b, b, b));
            EfektYaz(m);
            SimgeyiGuncelle();
            AyarlariKaydet();
        }

        static void EfektYaz(float[,] m)
        {
            var e = new MAGCOLOREFFECT();
            e.transform = new float[25];
            for (int i = 0; i < 25; i++) e.transform[i] = m[i / 5, i % 5];
            Native.MagSetFullscreenColorEffect(ref e);
        }

        public static void EfektiKaldir()
        {
            EfektYaz(Matris.Birim());
        }

        static string FiltreAdi(Filtre f)
        {
            switch (f)
            {
                case Filtre.Kagit: return "Kâğıt";
                case Filtre.Sepya: return "Sepya";
                case Filtre.KoyuMod: return "Koyu mod";
                case Filtre.TersCevir: return "Ters renk";
                case Filtre.GriTon: return "Gri tonlama";
                default: return "Normal";
            }
        }

        static Color FiltreRengi(Filtre f)
        {
            switch (f)
            {
                case Filtre.Kagit: return Color.FromArgb(245, 228, 196);
                case Filtre.Sepya: return Color.FromArgb(196, 132, 70);
                case Filtre.KoyuMod: return Color.FromArgb(92, 107, 192);
                case Filtre.TersCevir: return Color.FromArgb(171, 71, 188);
                case Filtre.GriTon: return Color.FromArgb(158, 158, 158);
                default: return Color.FromArgb(255, 202, 40);
            }
        }

        // Simge: dolu dilim = parlaklık, renk = filtre.
        void SimgeyiGuncelle()
        {
            const int s = 32;
            Icon yeni;
            using (var bmp = new Bitmap(s, s))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var zemin = new SolidBrush(Color.FromArgb(70, 70, 70)))
                    g.FillEllipse(zemin, 2, 2, s - 4, s - 4);
                using (var dolgu = new SolidBrush(FiltreRengi(filtre)))
                    g.FillPie(dolgu, 2, 2, s - 4, s - 4, -90f, 360f * parlaklik / 100f);
                using (var kalem = new Pen(Color.White, 2.5f))
                    g.DrawEllipse(kalem, 2, 2, s - 4, s - 4);

                IntPtr h = bmp.GetHicon();
                using (var gecici = Icon.FromHandle(h)) yeni = (Icon)gecici.Clone();
                Native.DestroyIcon(h);
            }

            Icon eski = simge.Icon;
            simge.Icon = yeni;
            if (eski != null) eski.Dispose();
            simge.Text = "Göz Konforu — %" + parlaklik + " · " + FiltreAdi(filtre);
        }

        // ---------- Ayarlar ----------

        void AyarlariYukle()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AyarAnahtari))
            {
                if (k == null) { ilkCalisma = true; return; }
                try
                {
                    int p = Convert.ToInt32(k.GetValue("Parlaklik", 100));
                    if (Array.IndexOf(Seviyeler, p) >= 0) parlaklik = p;
                    filtre = (Filtre)Enum.Parse(typeof(Filtre), (string)k.GetValue("Filtre", "Normal"));
                    hatirlatici = Convert.ToInt32(k.GetValue("Hatirlatici", 0)) == 1;
                    molaSesi = Convert.ToInt32(k.GetValue("MolaSesi", 1)) == 1;
                }
                catch { parlaklik = 100; filtre = Filtre.Normal; }
            }
        }

        void AyarlariKaydet()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AyarAnahtari))
                {
                    k.SetValue("Parlaklik", parlaklik, RegistryValueKind.DWord);
                    k.SetValue("Filtre", filtre.ToString());
                    k.SetValue("Hatirlatici", hatirlatici ? 1 : 0, RegistryValueKind.DWord);
                    k.SetValue("MolaSesi", molaSesi ? 1 : 0, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        static bool BaslangictaMi()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(BaslangicAnahtari))
                return k != null && k.GetValue(UygulamaAdi) != null;
        }

        static void BaslangicaEkle(bool ekle)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(BaslangicAnahtari))
                {
                    if (ekle) k.SetValue(UygulamaAdi, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(UygulamaAdi, false);
                }
            }
            catch { }
        }

        // ---------- Sistem olayları: kilit açılınca / uykudan dönünce efekti tazele ----------

        void OturumDegisti(object s, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
            {
                molaZamanlayici.Stop(); // Bilgisayar başında değilken hatırlatma yok.
                bitisZamanlayici.Stop();
            }
            else if (e.Reason == SessionSwitchReason.SessionUnlock ||
                e.Reason == SessionSwitchReason.ConsoleConnect ||
                e.Reason == SessionSwitchReason.RemoteConnect)
            {
                Uygula();
                HatirlaticiyiAyarla(); // Geri dönünce 20 dakika baştan başlar.
            }
        }

        void EkranDegisti(object s, EventArgs e) { Uygula(); }

        void GucDegisti(object s, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend) { molaZamanlayici.Stop(); bitisZamanlayici.Stop(); }
            else if (e.Mode == PowerModes.Resume) { Uygula(); HatirlaticiyiAyarla(); }
        }

        void Kapat()
        {
            SystemEvents.SessionSwitch -= OturumDegisti;
            SystemEvents.DisplaySettingsChanged -= EkranDegisti;
            SystemEvents.PowerModeChanged -= GucDegisti;
            molaZamanlayici.Stop();
            molaZamanlayici.Dispose();
            bitisZamanlayici.Stop();
            bitisZamanlayici.Dispose();
            if (zil != null) zil.Dispose();
            EfektiKaldir();
            simge.Visible = false;
            simge.Dispose();
            ExitThread();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool yeni;
            using (var kilit = new Mutex(true, @"Local\GozKonforu_TekKopya", out yeni))
            {
                if (!yeni) return; // Zaten çalışıyor.

                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                if (!Native.MagInitialize())
                {
                    MessageBox.Show("Windows ekran filtresi başlatılamadı.\n" +
                        "Programın 64 bit derlendiğinden emin olun (derle.bat bunu yapar).",
                        "Göz Konforu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                try { Application.Run(new TepsiUygulamasi()); }
                finally
                {
                    TepsiUygulamasi.EfektiKaldir();
                    Native.MagUninitialize();
                }
            }
        }
    }
}
