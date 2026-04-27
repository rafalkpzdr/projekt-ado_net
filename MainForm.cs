using System;
using System.Drawing;
using System.Windows.Forms;

namespace SystemHotelowy
{

    public class MainForm : Form
    {
        private Panel  panelHeader, panelDashboard, panelNav;
        private Label  lblTitle, lblSubtitle, lblStatus, lblClock;
        private Label  lblStatKlienci, lblStatPokoje, lblStatRez, lblStatUslugi, lblStatPrzychod;
        private Button btnKlienci, btnPokoje, btnRezerwacje, btnUslugi, btnOdswiez, btnWyjscie;
        private Timer  timerClock;

        public MainForm()
        {
            InitializeComponent();
            this.Load += MainForm_Load;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            try
            {
                if (DataManager.Instance.TestConnection())
                {
                    lblStatus.Text      = "● Połączono z bazą danych";
                    lblStatus.ForeColor = UIHelper.ColorSuccess;
                    RefreshDashboard();
                }
                else
                {
                    lblStatus.Text      = "● Brak połączenia z bazą!";
                    lblStatus.ForeColor = UIHelper.ColorDanger;
                    UIHelper.ShowError(
                        "Nie można połączyć się z bazą danych!\n\n" +
                        "Sprawdź plik DatabaseConfig.cs i zmień ConnectionString.\n" +
                        "Upewnij się że SQL Server jest uruchomiony.",
                        "Błąd połączenia");
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text      = "● BŁĄD: " + ex.Message;
                lblStatus.ForeColor = UIHelper.ColorDanger;
            }
        }

        private void RefreshDashboard()
        {
            try
            {
                var (k, p, r, u, prz) = DataManager.Instance.GetStats();
                lblStatKlienci.Text  = k.ToString();
                lblStatPokoje.Text   = p.ToString();
                lblStatRez.Text      = r.ToString();
                lblStatUslugi.Text   = u.ToString();
                lblStatPrzychod.Text = prz.ToString("C0");
            }
            catch { }
        }

        #region Zdarzenia przycisków

        private void BtnKlienci_Click(object sender, EventArgs e)
        {
            new FormKlienci().ShowDialog(this);
            RefreshDashboard();
        }

        private void BtnPokoje_Click(object sender, EventArgs e)
        {
            new FormPokoje().ShowDialog(this);
            RefreshDashboard();
        }

        private void BtnRezerwacje_Click(object sender, EventArgs e)
        {
            new FormRezerwacje().ShowDialog(this);
            RefreshDashboard();
        }

        private void BtnUslugi_Click(object sender, EventArgs e)
        {
            new FormUslugi().ShowDialog(this);
            RefreshDashboard();
        }

        private void BtnOdswiez_Click(object sender, EventArgs e)
        {
            try
            {
                DataManager.Instance.LoadAll();
                RefreshDashboard();
                lblStatus.Text      = "● Dane odświeżone o " + DateTime.Now.ToString("HH:mm:ss");
                lblStatus.ForeColor = UIHelper.ColorSuccess;
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd odświeżania:\n" + ex.Message);
            }
        }

        private void BtnWyjscie_Click(object sender, EventArgs e)
        {
            if (UIHelper.Confirm("Czy na pewno chcesz zamknąć aplikację?", "Wyjście"))
                Application.Exit();
        }

        private void TimerClock_Tick(object sender, EventArgs e)
        {
            lblClock.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy  |  HH:mm:ss");
        }

        #endregion

        #region InitializeComponent

        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.Text            = "System Hotelowy";
            this.ClientSize      = new Size(900, 620);
            this.MinimumSize     = new Size(900, 620);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox     = false;
            this.StartPosition   = FormStartPosition.CenterScreen;
            this.BackColor       = Color.FromArgb(245, 247, 250);
            this.Font            = UIHelper.FontNormal;

            panelHeader = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = UIHelper.ColorDark };

            lblTitle = new Label
            {
                Text      = "SYSTEM HOTELOWY",
                Font      = UIHelper.FontTitle,
                ForeColor = Color.White,
                Location  = new Point(25, 15),
                AutoSize  = true
            };

            lblSubtitle = new Label
            {
                Text      = "Panel zarządzania hotelem",
                Font      = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(180, 200, 220),
                Location  = new Point(27, 57),
                AutoSize  = true
            };

            lblClock = new Label
            {
                Font      = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(160, 185, 210),
                Location  = new Point(470, 15),
                Size      = new Size(400, 22),
                TextAlign = ContentAlignment.MiddleRight
            };

            lblStatus = new Label
            {
                Text      = "● Inicjalizacja...",
                Font      = UIHelper.FontNormal,
                ForeColor = Color.Gray,
                Location  = new Point(470, 40),
                Size      = new Size(400, 20),
                TextAlign = ContentAlignment.MiddleRight
            };

            panelHeader.Controls.AddRange(new Control[] { lblTitle, lblSubtitle, lblClock, lblStatus });

            panelDashboard = new Panel
            {
                Location  = new Point(20, 105),
                Size      = new Size(860, 140),
                BackColor = Color.Transparent
            };

            AddStatCard(panelDashboard, 0,   "KLIENCI",          "👥", UIHelper.ColorPrimary,                   out lblStatKlienci);
            AddStatCard(panelDashboard, 170, "POKOJE",           "🏨", UIHelper.ColorSuccess,                   out lblStatPokoje);
            AddStatCard(panelDashboard, 340, "AKTYWNE REZ.",     "📅", UIHelper.ColorWarning,                   out lblStatRez);
            AddStatCard(panelDashboard, 510, "USŁUGI AKTYWNE",   "⭐", UIHelper.ColorPurple,                    out lblStatUslugi);
            AddStatCard(panelDashboard, 680, "PRZYCHÓD (mies.)", "💰", Color.FromArgb(22, 160, 133),            out lblStatPrzychod);

            panelNav = new Panel
            {
                Location  = new Point(20, 265),
                Size      = new Size(860, 320),
                BackColor = Color.Transparent
            };

            btnKlienci    = UIHelper.MakeMenuButton("👥  Zarządzanie Klientami",   UIHelper.ColorPrimary);
            btnPokoje     = UIHelper.MakeMenuButton("🏨  Zarządzanie Pokojami",    Color.FromArgb(39, 174, 96));
            btnRezerwacje = UIHelper.MakeMenuButton("📅  Rezerwacje",               Color.FromArgb(211, 84, 0));
            btnUslugi     = UIHelper.MakeMenuButton("⭐  Usługi Dodatkowe",         UIHelper.ColorPurple);

            btnKlienci.Location    = new Point(0,   0);
            btnPokoje.Location     = new Point(440, 0);
            btnRezerwacje.Location = new Point(0,   70);
            btnUslugi.Location     = new Point(440, 70);

            btnKlienci.Size    = new Size(420, 56);
            btnPokoje.Size     = new Size(420, 56);
            btnRezerwacje.Size = new Size(420, 56);
            btnUslugi.Size     = new Size(420, 56);

            btnOdswiez = UIHelper.MakeButton("🔄  Odśwież dane", UIHelper.ColorDark,   195, 40);
            btnWyjscie = UIHelper.MakeButton("❌  Zamknij",       UIHelper.ColorDanger, 195, 40);
            btnOdswiez.Location = new Point(0,   155);
            btnWyjscie.Location = new Point(225, 155);
            btnOdswiez.Font = UIHelper.FontNormal;
            btnWyjscie.Font = UIHelper.FontNormal;

            panelNav.Controls.AddRange(new Control[] {
                btnKlienci, btnPokoje, btnRezerwacje, btnUslugi, btnOdswiez, btnWyjscie
            });

            var lblFooter = new Label
            {
                Text      = "ADO.NET | Windows Forms | MS SQL Server  •  Rok akademicki 2025/2026",
                Font      = UIHelper.FontSmall,
                ForeColor = Color.Gray,
                Dock      = DockStyle.Bottom,
                Height    = 22,
                TextAlign = ContentAlignment.MiddleCenter
            };

            timerClock = new Timer { Interval = 1000, Enabled = true };
            timerClock.Tick += TimerClock_Tick;
            TimerClock_Tick(null, null);

            btnKlienci.Click    += BtnKlienci_Click;
            btnPokoje.Click     += BtnPokoje_Click;
            btnRezerwacje.Click += BtnRezerwacje_Click;
            btnUslugi.Click     += BtnUslugi_Click;
            btnOdswiez.Click    += BtnOdswiez_Click;
            btnWyjscie.Click    += BtnWyjscie_Click;

            this.Controls.AddRange(new Control[] {
                panelHeader, panelDashboard, panelNav, lblFooter
            });

            this.ResumeLayout(false);
        }

        private void AddStatCard(Panel parent, int x, string title, string icon, Color color, out Label valueLabel)
        {
            var card = new Panel { Location = new Point(x, 0), Size = new Size(155, 130), BackColor = Color.White };
            var bar  = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = color };

            var lblIcon = new Label { Text = icon, Font = new Font("Segoe UI", 22f), Location = new Point(10, 15), AutoSize = true };

            var lbl = new Label
            {
                Text      = "–",
                Font      = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = color,
                Location  = new Point(60, 15),
                Size      = new Size(90, 40),
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblTitle = new Label
            {
                Text      = title,
                Font      = UIHelper.FontSmall,
                ForeColor = Color.Gray,
                Location  = new Point(10, 85),
                Size      = new Size(135, 35),
                TextAlign = ContentAlignment.MiddleCenter
            };

            card.Controls.AddRange(new Control[] { bar, lblIcon, lbl, lblTitle });
            parent.Controls.Add(card);
            valueLabel = lbl;
        }

        #endregion
    }
}
