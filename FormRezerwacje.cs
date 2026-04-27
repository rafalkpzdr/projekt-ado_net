using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SystemHotelowy
{

    public class FormRezerwacje : Form
    {
        // ADO.NET / wiązania
        private BindingSource    bs;
        private BindingNavigator navigator;

        // UI
        private DataGridView dgv;
        private ComboBox     cboFilterStatus;
        private Button       btnDodaj, btnEdytuj, btnAnuluj2, btnUsun, btnUslugi, btnOdswiez, btnZamknij;
        private Label        lblCount;

        public FormRezerwacje()
        {
            InitializeComponent();
            this.Load += FormRezerwacje_Load;
        }

        private void FormRezerwacje_Load(object sender, EventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                DataManager.Instance.RefreshRezerwacje();
                bs.DataSource = DataManager.Instance.Rezerwacje;
                ApplyFilter();
                ConfigureColumns();
                UpdateCount();
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd ładowania rezerwacji:\n" + ex.Message);
            }
        }

        private void ApplyFilter()
        {
            string sel = cboFilterStatus?.SelectedItem?.ToString() ?? "";
            if (string.IsNullOrEmpty(sel) || sel.StartsWith("–"))
                bs.RemoveFilter();
            else
                bs.Filter = $"StatusRezerwacji = '{sel}'";
            UpdateCount();
        }

        private void ConfigureColumns()
        {
            dgv.DataSource = bs;

            // Ukrywamy kolumny z surowymi ID – zastąpione kolumnami obliczonymi
            if (dgv.Columns.Contains("RezerwacjaID"))
            {
                dgv.Columns["RezerwacjaID"].HeaderText = "ID";
                dgv.Columns["RezerwacjaID"].FillWeight = 5;
            }
            if (dgv.Columns.Contains("KlientID"))        { dgv.Columns["KlientID"].HeaderText = "Klient ID"; dgv.Columns["KlientID"].FillWeight = 7; }
            if (dgv.Columns.Contains("PokojeID"))        { dgv.Columns["PokojeID"].HeaderText = "Pokój ID"; dgv.Columns["PokojeID"].FillWeight = 7; }
            if (dgv.Columns.Contains("DataRozpoczecia")) { dgv.Columns["DataRozpoczecia"].HeaderText = "Data od"; dgv.Columns["DataRozpoczecia"].DefaultCellStyle.Format = "yyyy-MM-dd"; dgv.Columns["DataRozpoczecia"].FillWeight = 12; }
            if (dgv.Columns.Contains("DataZakonczenia")) { dgv.Columns["DataZakonczenia"].HeaderText = "Data do"; dgv.Columns["DataZakonczenia"].DefaultCellStyle.Format = "yyyy-MM-dd"; dgv.Columns["DataZakonczenia"].FillWeight = 12; }
            if (dgv.Columns.Contains("DataRezerwacji"))  { dgv.Columns["DataRezerwacji"].HeaderText = "Data rezerwacji"; dgv.Columns["DataRezerwacji"].DefaultCellStyle.Format = "yyyy-MM-dd HH:mm"; dgv.Columns["DataRezerwacji"].FillWeight = 13; }
            if (dgv.Columns.Contains("CenaCalkowita"))   { dgv.Columns["CenaCalkowita"].HeaderText = "Cena całk."; dgv.Columns["CenaCalkowita"].DefaultCellStyle.Format = "C2"; dgv.Columns["CenaCalkowita"].FillWeight = 12; }
            if (dgv.Columns.Contains("StatusRezerwacji")){ dgv.Columns["StatusRezerwacji"].HeaderText = "Status"; dgv.Columns["StatusRezerwacji"].FillWeight = 12; }
            if (dgv.Columns.Contains("Uwagi"))           { dgv.Columns["Uwagi"].FillWeight = 20; }
            if (dgv.Columns.Contains("RabatProcentowy"))
            {
                dgv.Columns["RabatProcentowy"].HeaderText = "Rabat";
                dgv.Columns["RabatProcentowy"].DefaultCellStyle.Format = "0\\%";
                dgv.Columns["RabatProcentowy"].DefaultCellStyle.NullValue = "–";
                dgv.Columns["RabatProcentowy"].FillWeight = 8;
                dgv.Columns["RabatProcentowy"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }

            dgv.RowPrePaint -= Dgv_RowPrePaint;
            dgv.RowPrePaint += Dgv_RowPrePaint;
        }

        private void Dgv_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;
            var row = dgv.Rows[e.RowIndex];
            if (row.DataBoundItem is DataRowView drv)
            {
                string status = drv["StatusRezerwacji"]?.ToString() ?? "";
                if (status == "Anulowana")
                    row.DefaultCellStyle.ForeColor = Color.Gray;
                else if (status == "Zakończona")
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(44, 130, 70);
                else
                    row.DefaultCellStyle.ForeColor = Color.Black;
            }
        }

        private void UpdateCount()
        {
            lblCount.Text = $"Rezerwacji: {bs?.Count ?? 0}";
        }

        #region CRUD

        private void BtnDodaj_Click(object sender, EventArgs e)
        {
            using (var dlg = new DialogRezerwacja(null))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var row = DataManager.Instance.Rezerwacje.NewRow();
                        dlg.FillRow(row);
                        DataManager.Instance.Rezerwacje.Rows.Add(row);
                        DataManager.Instance.SaveRezerwacje();
                        DataManager.Instance.RefreshRezerwacje();
                        bs.DataSource = DataManager.Instance.Rezerwacje;
                        ApplyFilter();
                        UIHelper.ShowSuccess("Rezerwacja dodana pomyślnie.");
                    }
                    catch (Exception ex)
                    {
                        UIHelper.ShowError("Błąd dodawania rezerwacji:\n\n" + ex.Message);
                    }
                }
            }
        }

        private void BtnEdytuj_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz rezerwację do edycji."); return; }
            var drv = (DataRowView)bs.Current;

            using (var dlg = new DialogRezerwacja(drv.Row))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        dlg.FillRow(drv.Row);
                        DataManager.Instance.SaveRezerwacje();
                        DataManager.Instance.RefreshRezerwacje();
                        bs.DataSource = DataManager.Instance.Rezerwacje;
                        ApplyFilter();
                        UIHelper.ShowSuccess("Rezerwacja zaktualizowana.");
                    }
                    catch (Exception ex)
                    {
                        UIHelper.ShowError("Błąd edycji:\n\n" + ex.Message);
                    }
                }
            }
        }

        private void BtnAnuluj2_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz rezerwację do anulowania."); return; }
            var drv = (DataRowView)bs.Current;

            string status = drv["StatusRezerwacji"].ToString();
            if (status == "Anulowana")  { UIHelper.ShowError("Rezerwacja jest już anulowana."); return; }
            if (status == "Zakończona") { UIHelper.ShowError("Nie można anulować zakończonej rezerwacji."); return; }

            if (!UIHelper.Confirm("Czy na pewno anulować tę rezerwację?\nZmiany zostaną zapisane w bazie.")) return;

            try
            {
                drv["StatusRezerwacji"] = "Anulowana";
                DataManager.Instance.SaveRezerwacje();
                DataManager.Instance.RefreshRezerwacje();
                bs.DataSource = DataManager.Instance.Rezerwacje;
                ApplyFilter();
                UIHelper.ShowSuccess("Rezerwacja anulowana.");
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd anulowania:\n" + ex.Message);
                DataManager.Instance.RefreshRezerwacje();
            }
        }

        private void BtnUsun_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz rezerwację do usunięcia."); return; }
            var drv = (DataRowView)bs.Current;

            if (!UIHelper.Confirm($"Usunąć rezerwację #{drv["RezerwacjaID"]}?\n\nUWAGA: Spowoduje to usunięcie wszystkich powiązanych usług (CASCADE DELETE).")) return;

            try
            {
                drv.Row.Delete();
                DataManager.Instance.SaveRezerwacje();
                DataManager.Instance.RefreshRezerwacje();
                bs.DataSource = DataManager.Instance.Rezerwacje;
                ApplyFilter();
                UIHelper.ShowSuccess("Rezerwacja usunięta.");
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd usuwania:\n" + ex.Message);
                DataManager.Instance.RefreshRezerwacje();
                bs.DataSource = DataManager.Instance.Rezerwacje;
            }
        }

        private void BtnUslugi_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz rezerwację, aby zobaczyć jej usługi."); return; }
            var drv = (DataRowView)bs.Current;
            int rezId = (int)drv["RezerwacjaID"];
            using (var dlg = new FormUslugiRezerwacji(rezId))
                dlg.ShowDialog(this);
            DataManager.Instance.RefreshRezerwacje();
        }

        private void BtnOdswiez_Click(object sender, EventArgs e) => LoadData();
        private void BtnZamknij_Click(object sender, EventArgs e) => this.Close();
        private void CboFilterStatus_Changed(object sender, EventArgs e) => ApplyFilter();
        private void Dgv_DoubleClick(object sender, EventArgs e) => BtnEdytuj_Click(sender, e);

        #endregion

        #region InitializeComponent

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text          = "Zarządzanie Rezerwacjami";
            this.ClientSize    = new Size(1200, 680);
            this.MinimumSize   = new Size(1000, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor     = Color.FromArgb(245, 247, 250);

            var panelHeader = new Panel { Dock = DockStyle.Top, Height = 55, BackColor = UIHelper.ColorWarning };
            panelHeader.Controls.Add(new Label
            {
                Text      = "📅  Zarządzanie Rezerwacjami",
                Font      = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.White,
                Location  = new Point(15, 12),
                AutoSize  = true
            });

            var panelToolbar = new Panel { Location = new Point(0, 55), Size = new Size(1210, 50), BackColor = Color.White };
            var lblFilter = new Label { Text = "Status:", Font = UIHelper.FontBold, Location = new Point(10, 15), AutoSize = true };
            cboFilterStatus = UIHelper.MakeComboBox(145);
            cboFilterStatus.Location = new Point(60, 12);
            cboFilterStatus.Items.AddRange(new object[] { "– Wszystkie –", "Potwierdzona", "Anulowana", "Zakończona" });
            cboFilterStatus.SelectedIndex = 0;
            cboFilterStatus.SelectedIndexChanged += CboFilterStatus_Changed;

            btnDodaj   = UIHelper.MakeButton("➕ Dodaj",       UIHelper.ColorSuccess, 110);
            btnEdytuj  = UIHelper.MakeButton("✏️ Edytuj",      UIHelper.ColorPrimary, 110);
            btnUslugi  = UIHelper.MakeButton("⭐ Usługi",      UIHelper.ColorPurple,  110);
            btnUsun    = UIHelper.MakeButton("🗑️ Usuń",        UIHelper.ColorDanger,  110);
            btnOdswiez = UIHelper.MakeButton("🔄 Odśwież",    UIHelper.ColorDark,    110);

            btnDodaj.Location   = new Point(225, 8);
            btnEdytuj.Location  = new Point(343, 8);
            btnUslugi.Location  = new Point(461, 8);
            btnUsun.Location    = new Point(578, 8);
            btnOdswiez.Location = new Point(696, 8);

            btnDodaj.Click   += BtnDodaj_Click;
            btnEdytuj.Click  += BtnEdytuj_Click;
            btnUslugi.Click  += BtnUslugi_Click;
            btnUsun.Click    += BtnUsun_Click;
            btnOdswiez.Click += BtnOdswiez_Click;

            panelToolbar.Controls.AddRange(new Control[] {
                lblFilter, cboFilterStatus,
                btnDodaj, btnEdytuj, btnAnuluj2, btnUslugi, btnUsun, btnOdswiez
            });


            bs = new BindingSource();

            var panelNav = new Panel { Location = new Point(0, 105), Height = 32, BackColor = Color.FromArgb(255, 242, 220) };
            panelNav.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            navigator = new BindingNavigator(bs) { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 242, 220) };
            panelNav.Controls.Add(navigator);

            dgv = new DataGridView
            {
                Location = new Point(0, 137),
                Size     = new Size(1200, 490),
                Anchor   = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            UIHelper.StyleGrid(dgv);
            dgv.DataSource   = bs;
            dgv.DoubleClick += Dgv_DoubleClick;

            var panelFooter = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.White };
            lblCount          = new Label { Text = "Rezerwacji: 0", Font = UIHelper.FontSmall, ForeColor = Color.Gray, Location = new Point(10, 10), AutoSize = true };
            btnZamknij        = UIHelper.MakeButton("❌ Zamknij", UIHelper.ColorDanger, 110, 28);
            btnZamknij.Location = new Point(1075, 4);
            btnZamknij.Click  += BtnZamknij_Click;
            panelFooter.Controls.AddRange(new Control[] { lblCount, btnZamknij });

            this.Controls.AddRange(new Control[] { panelHeader, panelToolbar, panelNav, dgv, panelFooter });
            this.ResumeLayout(false);
        }

        #endregion
    }

    public class DialogRezerwacja : Form
    {
        private ComboBox       cboKlient, cboPokoj, cboStatus;
        private DateTimePicker dtpOd, dtpDo;
        private TextBox        txtCena, txtUwagi;
        private Label          lblCenaInfo, lblDostepnoscInfo;
        private Button         btnOK, btnAnuluj, btnSprawdzDostepnosc;
        private DataRow        _editRow;

        public DialogRezerwacja(DataRow editRow)
        {
            _editRow = editRow;
            InitializeComponent();
            LoadCombos();
            if (editRow != null)
                LoadRow(editRow);
            else
            {
                dtpOd.Value = DateTime.Today;
                dtpDo.Value = DateTime.Today.AddDays(1);
                cboStatus.SelectedIndex = 0;
                RecalcPrice();
            }
        }

        private void LoadCombos()
        {
            //Klienci
            cboKlient.Items.Clear();
            foreach (DataRow r in DataManager.Instance.Klienci.Rows)
                cboKlient.Items.Add(new KlientItem((int)r["KlientID"], r["Imie"].ToString(), r["Nazwisko"].ToString()));

            cboPokoj.Items.Clear();

            // Zbierz ID statusów oznaczonych jako dostępne do rezerwacji
            var dostepneStatusy = new System.Collections.Generic.HashSet<int>();
            foreach (DataRow sr in DataManager.Instance.Statusy.Rows)
            {
                bool dostepny = sr["CzyDostepnyDoRezerwacji"] != DBNull.Value && (bool)sr["CzyDostepnyDoRezerwacji"];
                if (dostepny)
                    dostepneStatusy.Add((int)sr["StatusID"]);
            }

            int? edytowanyPokojeID = (_editRow != null) ? (int?)((int)_editRow["PokojeID"]) : null;

            foreach (DataRow r in DataManager.Instance.Pokoje.Rows)
            {
                int statusId = (int)r["StatusID"];
                int pokojeId = (int)r["PokojeID"];
                if (dostepneStatusy.Contains(statusId) || pokojeId == edytowanyPokojeID)
                {
                    string statusNazwa = GetStatusNazwa(statusId);
                    cboPokoj.Items.Add(new PokojeItem(pokojeId, r["NumerPokoju"].ToString(), r["RodzajPokoju"].ToString(), (decimal)r["CenaZaDobe"], statusNazwa));
                }
            }

            cboStatus.Items.AddRange(new object[] { "Potwierdzona", "Zakończona", "Anulowana" });

            if (cboPokoj.Items.Count == 0)
                lblDostepnoscInfo.Text = "⚠ Brak pokoi dostępnych do rezerwacji!";
            else
                lblDostepnoscInfo.Text = $"✔ Dostępnych pokoi: {cboPokoj.Items.Count}";
        }

        private string GetStatusNazwa(int statusId)
        {
            foreach (DataRow r in DataManager.Instance.Statusy.Rows)
                if ((int)r["StatusID"] == statusId) return r["NazwaStatusu"].ToString();
            return "?";
        }

        private void LoadRow(DataRow row)
        {
            this.Text = "Edytuj rezerwację";
            int kId = (int)row["KlientID"];
            int pId = (int)row["PokojeID"];
            foreach (KlientItem k in cboKlient.Items) if (k.Id == kId) { cboKlient.SelectedItem = k; break; }
            foreach (PokojeItem p in cboPokoj.Items)  if (p.Id == pId) { cboPokoj.SelectedItem  = p; break; }

            dtpOd.Value    = Convert.ToDateTime(row["DataRozpoczecia"]);
            dtpDo.Value    = Convert.ToDateTime(row["DataZakonczenia"]);
            txtCena.Text   = row["CenaCalkowita"].ToString();
            txtUwagi.Text  = row["Uwagi"].ToString();
            string status  = row["StatusRezerwacji"].ToString();
            for (int i = 0; i < cboStatus.Items.Count; i++)
                if (cboStatus.Items[i].ToString() == status) { cboStatus.SelectedIndex = i; break; }
        }

        public void FillRow(DataRow row)
        {
            row["KlientID"]        = ((KlientItem)cboKlient.SelectedItem).Id;
            row["PokojeID"]        = ((PokojeItem)cboPokoj.SelectedItem).Id;
            row["DataRozpoczecia"] = dtpOd.Value.Date;
            row["DataZakonczenia"] = dtpDo.Value.Date;
            string cenaStr = txtCena.Text.Trim().Replace(",", ".");
            row["CenaCalkowita"]   = decimal.Parse(cenaStr, System.Globalization.CultureInfo.InvariantCulture);
            row["StatusRezerwacji"]= cboStatus.SelectedItem?.ToString() ?? "Potwierdzona";
            row["Uwagi"]           = string.IsNullOrWhiteSpace(txtUwagi.Text) ? (object)DBNull.Value : txtUwagi.Text.Trim();
            if (_editRow == null)
                row["DataRezerwacji"] = DateTime.Now;

            // Reguła biznesowa: rabat 10% przy pobycie powyżej 10 dni
            if (row.Table.Columns.Contains("RabatProcentowy"))
            {
                int dni = (dtpDo.Value.Date - dtpOd.Value.Date).Days;
                row["RabatProcentowy"] = dni > DialogRezerwacja.RABAT_MIN_DNI
                    ? (object)(DialogRezerwacja.RABAT_PROCENT * 100m)
                    : DBNull.Value;
            }
        }

        // ── REGUŁA BIZNESOWA ──────────────────────────────────────────
        // Pobyt powyżej 10 dni → automatyczny rabat 10% od ceny bazowej.
        internal const int    RABAT_MIN_DNI   = 10;
        internal const decimal RABAT_PROCENT  = 0.10m;

        private void RecalcPrice()
        {
            try
            {
                if (cboPokoj.SelectedItem is PokojeItem p && dtpOd.Value < dtpDo.Value)
                {
                    int     dni      = (dtpDo.Value - dtpOd.Value).Days;
                    decimal bazowa   = p.Cena * dni;

                    bool    rabat    = dni > RABAT_MIN_DNI;
                    decimal total    = rabat ? bazowa * (1 - RABAT_PROCENT) : bazowa;

                    txtCena.Text = total.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

                    if (rabat)
                        lblCenaInfo.Text = $"({dni} dni × {p.Cena:C2} = {bazowa:C2} → -10% = {total:C2}) 🎉";
                    else
                        lblCenaInfo.Text = $"({dni} dni × {p.Cena:C2} = {total:C2})";
                }
            }
            catch { }
        }

        private void BtnSprawdzDostepnosc_Click(object sender, EventArgs e)
        {
            if (cboPokoj.SelectedItem == null) { UIHelper.ShowError("Wybierz pokój."); return; }
            if (dtpDo.Value.Date <= dtpOd.Value.Date) { UIHelper.ShowError("Data zakończenia musi być późniejsza niż data rozpoczęcia."); return; }

            var pokoj = (PokojeItem)cboPokoj.SelectedItem;
            int wyklucz = (_editRow != null) ? (int)_editRow["RezerwacjaID"] : -1;

            try
            {
                bool zajety = false;
                using (var con = new System.Data.SqlClient.SqlConnection(DatabaseConfig.ConnectionString))
                {
                    con.Open();
                    string sql = @"
                        SELECT COUNT(*) FROM Rezerwacje
                        WHERE PokojeID = @pid
                          AND StatusRezerwacji != 'Anulowana'
                          AND RezerwacjaID != @wyklucz
                          AND DataRozpoczecia < @dataDo
                          AND DataZakonczenia > @dataOd";
                    using (var cmd = new System.Data.SqlClient.SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@pid",    pokoj.Id);
                        cmd.Parameters.AddWithValue("@wyklucz", wyklucz);
                        cmd.Parameters.AddWithValue("@dataOd", dtpOd.Value.Date);
                        cmd.Parameters.AddWithValue("@dataDo", dtpDo.Value.Date);
                        zajety = (int)cmd.ExecuteScalar() > 0;
                    }
                }

                if (zajety)
                {
                    lblDostepnoscInfo.Text      = $"⛔ ZAJĘTY w podanym terminie!";
                    lblDostepnoscInfo.ForeColor = UIHelper.ColorDanger;
                    UIHelper.ShowError($"Pokój {pokoj} jest już zarezerwowany\nw terminie {dtpOd.Value:d} – {dtpDo.Value:d}.\n\nWybierz inny pokój lub zmień daty.");
                }
                else
                {
                    lblDostepnoscInfo.Text      = $"✔ Pokój DOSTĘPNY w wybranym terminie.";
                    lblDostepnoscInfo.ForeColor = UIHelper.ColorSuccess;
                }
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd sprawdzania dostępności:\n" + ex.Message);
            }
        }

        private bool Validate2()
        {
            if (cboKlient.SelectedItem == null) { UIHelper.ShowError("Wybierz klienta."); return false; }
            if (cboPokoj.SelectedItem == null)
            {
                UIHelper.ShowError("Brak dostępnych pokoi lub nie wybrano pokoju.\n\nUpewnij się, że pokoje mają status umożliwiający rezerwację.");
                return false;
            }
            if (dtpDo.Value.Date <= dtpOd.Value.Date) { UIHelper.ShowError("Data zakończenia musi być późniejsza niż data rozpoczęcia."); return false; }
            if (cboStatus.SelectedItem == null) { UIHelper.ShowError("Wybierz status rezerwacji."); return false; }
            string cenaStr = txtCena.Text.Trim().Replace(",", ".");
            if (!decimal.TryParse(cenaStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal c) || c < 0)
            { UIHelper.ShowError("Podaj poprawną cenę (>= 0)."); return false; }
            return true;
        }

        private void BtnOK_Click(object sender, EventArgs e)
        {
            if (!Validate2()) return;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text            = "Nowa rezerwacja";
            this.ClientSize      = new Size(480, 510);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox     = false;
            this.MinimizeBox     = false;
            this.StartPosition   = FormStartPosition.CenterParent;
            this.BackColor       = Color.White;

            int lx = 15, cx = 155, y = 15, dy = 48;

            AddLabel("Klient *", lx, y);
            cboKlient = UIHelper.MakeComboBox(295);
            cboKlient.Location = new Point(cx, y);
            this.Controls.Add(cboKlient);
            y += dy;

            AddLabel("Pokój *", lx, y);
            cboPokoj = UIHelper.MakeComboBox(295);
            cboPokoj.Location              = new Point(cx, y);
            cboPokoj.SelectedIndexChanged += (s, e) => RecalcPrice();
            this.Controls.Add(cboPokoj);
            y += dy;

            // Informacja o dostępności pokoi
            lblDostepnoscInfo = new Label
            {
                Text      = "",
                Font      = UIHelper.FontSmall,
                ForeColor = UIHelper.ColorSuccess,
                Location  = new Point(cx, y),
                Size      = new Size(295, 18),
                AutoEllipsis = true
            };
            this.Controls.Add(lblDostepnoscInfo);
            y += 22;

            AddLabel("Data od *", lx, y);
            dtpOd              = UIHelper.MakeDatePicker(295);
            dtpOd.Location     = new Point(cx, y);
            dtpOd.ValueChanged += (s, e) => RecalcPrice();
            this.Controls.Add(dtpOd);
            y += dy;

            AddLabel("Data do *", lx, y);
            dtpDo              = UIHelper.MakeDatePicker(295);
            dtpDo.Location     = new Point(cx, y);
            dtpDo.ValueChanged += (s, e) => RecalcPrice();
            this.Controls.Add(dtpDo);
            y += dy;

            // Przycisk sprawdzenia dostępności
            btnSprawdzDostepnosc          = UIHelper.MakeButton("🔍 Sprawdź dostępność", UIHelper.ColorPrimary, 200, 30);
            btnSprawdzDostepnosc.Location = new Point(cx, y);
            btnSprawdzDostepnosc.Click   += BtnSprawdzDostepnosc_Click;
            this.Controls.Add(btnSprawdzDostepnosc);
            y += 38;

            AddLabel("Cena całk. *", lx, y);
            txtCena      = UIHelper.MakeTextBox(140);
            txtCena.Location = new Point(cx, y);
            lblCenaInfo  = new Label { Font = UIHelper.FontSmall, ForeColor = Color.Gray, Location = new Point(cx + 148, y + 6), Size = new Size(150, 20), AutoEllipsis = true };
            this.Controls.Add(txtCena);
            this.Controls.Add(lblCenaInfo);
            y += dy;

            AddLabel("Status *", lx, y);
            cboStatus          = UIHelper.MakeComboBox(295);
            cboStatus.Location = new Point(cx, y);
            this.Controls.Add(cboStatus);
            y += dy;

            AddLabel("Uwagi", lx, y);
            txtUwagi = new TextBox { Multiline = true, Font = UIHelper.FontNormal, Location = new Point(cx, y), Size = new Size(295, 50), BorderStyle = BorderStyle.FixedSingle };
            this.Controls.Add(txtUwagi);
            y += 60;

            btnOK          = UIHelper.MakeButton("✔ Zapisz", UIHelper.ColorSuccess, 120);
            btnOK.Location = new Point(155, y);
            btnOK.Click   += BtnOK_Click;

            btnAnuluj              = UIHelper.MakeButton("✘ Anuluj", UIHelper.ColorDanger, 120);
            btnAnuluj.Location     = new Point(283, y);
            btnAnuluj.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { btnOK, btnAnuluj });
            this.AcceptButton = btnOK;
            this.CancelButton = btnAnuluj;
            this.ResumeLayout(false);
        }

        private void AddLabel(string text, int x, int y)
        {
            this.Controls.Add(new Label { Text = text, Font = UIHelper.FontBold, Location = new Point(x, y + 4), AutoSize = true });
        }
    }

    public class KlientItem
    {
        public int    Id       { get; }
        private string _display;
        public KlientItem(int id, string imie, string nazwisko) { Id = id; _display = $"[{id}] {imie} {nazwisko}"; }
        public override string ToString() => _display;
    }

    public class PokojeItem
    {
        public int     Id     { get; }
        public decimal Cena   { get; }
        private string _display;
        public PokojeItem(int id, string nr, string rodzaj, decimal cena, string status = "")
        {
            Id = id;
            Cena = cena;
            // Pokaż status pokoju w comboboxie aby użytkownik wiedział co wybiera
            string statusInfo = string.IsNullOrEmpty(status) ? "" : $" [{status}]";
            _display = $"[{nr}] {rodzaj}{statusInfo} – {cena:C2}/dobę";
        }
        public override string ToString() => _display;
    }

    public class FormUslugiRezerwacji : Form
    {
        private int          _rezId;
        private DataGridView dgv;
        private Button       btnDodaj, btnUsun, btnZamknij;
        private Label        lblInfo;
        private BindingSource bs;

        public FormUslugiRezerwacji(int rezId)
        {
            _rezId = rezId;
            InitializeComponent();
            this.Load += (s, e) => LoadData();
        }

        private void LoadData()
        {
            bs.DataSource = null;
            DataManager.Instance.RefreshRezerwacje();
            var view = new DataView(DataManager.Instance.RezerwacjeUslugi);
            view.RowFilter = $"RezerwacjaID = {_rezId}";
            bs.DataSource  = view;
            dgv.DataSource = bs;
            ConfigureGrid();
            UpdateInfo();
        }

        private void ConfigureGrid()
        {
            if (dgv.Columns.Contains("RezerwacjaUslugaID")) { dgv.Columns["RezerwacjaUslugaID"].HeaderText = "ID"; dgv.Columns["RezerwacjaUslugaID"].FillWeight = 8; }
            if (dgv.Columns.Contains("RezerwacjaID"))  { dgv.Columns["RezerwacjaID"].Visible = false; }
            if (dgv.Columns.Contains("UslugaID"))      { dgv.Columns["UslugaID"].HeaderText = "Usługa ID"; dgv.Columns["UslugaID"].FillWeight = 10; }
            if (dgv.Columns.Contains("Ilosc"))         { dgv.Columns["Ilosc"].HeaderText = "Ilość"; dgv.Columns["Ilosc"].FillWeight = 10; }
            if (dgv.Columns.Contains("DataDodania"))   { dgv.Columns["DataDodania"].HeaderText = "Data dodania"; dgv.Columns["DataDodania"].DefaultCellStyle.Format = "yyyy-MM-dd HH:mm"; dgv.Columns["DataDodania"].FillWeight = 20; }
        }

        private void UpdateInfo()
        {
            lblInfo.Text = $"Usług w rezerwacji #{_rezId}: {bs?.Count ?? 0}";
        }

        private void BtnDodaj_Click(object sender, EventArgs e)
        {
            using (var dlg = new DialogDodajUsluge(_rezId))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var row = DataManager.Instance.RezerwacjeUslugi.NewRow();
                        dlg.FillRow(row);
                        DataManager.Instance.RezerwacjeUslugi.Rows.Add(row);
                        DataManager.Instance.SaveRezerwacjeUslugi();
                        LoadData();
                        UIHelper.ShowSuccess("Usługa dodana do rezerwacji.");
                    }
                    catch (Exception ex) { UIHelper.ShowError("Błąd dodawania usługi:\n" + ex.Message); }
                }
            }
        }

        private void BtnUsun_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz usługę do usunięcia."); return; }
            if (!UIHelper.Confirm("Usunąć wybraną usługę z rezerwacji?")) return;

            try
            {
                var drv = bs.Current as DataRowView;
                if (drv != null)
                {
                    int id = (int)drv["RezerwacjaUslugaID"];
                    using (var con = new System.Data.SqlClient.SqlConnection(DatabaseConfig.ConnectionString))
                    {
                        con.Open();
                        var cmd = new System.Data.SqlClient.SqlCommand(
                            $"DELETE FROM RezerwacjeUslugi WHERE RezerwacjaUslugaID = {id}", con);
                        cmd.ExecuteNonQuery();
                    }
                    DataManager.Instance.RefreshRezerwacje();
                    LoadData();
                    UIHelper.ShowSuccess("Usługa usunięta.");
                }
            }
            catch (Exception ex) { UIHelper.ShowError("Błąd usuwania:\n" + ex.Message); }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text          = $"Usługi rezerwacji #{_rezId}";
            this.ClientSize    = new Size(650, 450);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor     = Color.White;

            var panelHeader = new Panel { Dock = DockStyle.Top, Height = 45, BackColor = UIHelper.ColorPurple };
            panelHeader.Controls.Add(new Label
            {
                Text      = $"⭐  Usługi dodatkowe – Rezerwacja #{_rezId}",
                Font      = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.White,
                Location  = new Point(10, 10),
                AutoSize  = true
            });

            var panelToolbar = new Panel { Location = new Point(0, 45), Size = new Size(660, 44), BackColor = Color.FromArgb(248, 248, 248) };
            btnDodaj          = UIHelper.MakeButton("➕ Dodaj usługę", UIHelper.ColorSuccess, 140);
            btnDodaj.Location = new Point(10, 6);
            btnUsun           = UIHelper.MakeButton("🗑️ Usuń", UIHelper.ColorDanger, 110);
            btnUsun.Location  = new Point(158, 6);
            btnDodaj.Click   += BtnDodaj_Click;
            btnUsun.Click    += BtnUsun_Click;
            panelToolbar.Controls.AddRange(new Control[] { btnDodaj, btnUsun });

            bs  = new BindingSource();
            dgv = new DataGridView { Location = new Point(0, 89), Size = new Size(650, 310) };
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            UIHelper.StyleGrid(dgv);
            dgv.DataSource = bs;

            var panelFooter = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.White };
            lblInfo           = new Label { Text = "", Font = UIHelper.FontSmall, ForeColor = Color.Gray, Location = new Point(10, 10), AutoSize = true };
            btnZamknij        = UIHelper.MakeButton("❌ Zamknij", UIHelper.ColorDanger, 110, 28);
            btnZamknij.Location = new Point(525, 4);
            btnZamknij.Click  += (s, e) => this.Close();
            panelFooter.Controls.AddRange(new Control[] { lblInfo, btnZamknij });

            this.Controls.AddRange(new Control[] { panelHeader, panelToolbar, dgv, panelFooter });
            this.ResumeLayout(false);
        }
    }

    public class DialogDodajUsluge : Form
    {
        private int          _rezId;
        private ComboBox     cboUsluga;
        private NumericUpDown nudIlosc;
        private Button       btnOK, btnAnuluj;

        public DialogDodajUsluge(int rezId)
        {
            _rezId = rezId;
            InitializeComponent();
            LoadUslugi();
        }

        private void LoadUslugi()
        {
            cboUsluga.Items.Clear();
            foreach (DataRow r in DataManager.Instance.Uslugi.Rows)
            {
                bool aktywna = r["CzyAktywna"] != DBNull.Value && (bool)r["CzyAktywna"];
                if (aktywna)
                    cboUsluga.Items.Add(new UslugaItem((int)r["UslugaID"], r["NazwaUslugi"].ToString(), (decimal)r["CenaUslugi"]));
            }
            if (cboUsluga.Items.Count > 0) cboUsluga.SelectedIndex = 0;
        }

        public void FillRow(DataRow row)
        {
            row["RezerwacjaID"] = _rezId;
            row["UslugaID"]     = ((UslugaItem)cboUsluga.SelectedItem).Id;
            row["Ilosc"]        = (int)nudIlosc.Value;
            row["DataDodania"]  = DateTime.Now;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text            = "Dodaj usługę";
            this.ClientSize      = new Size(360, 180);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox     = false;
            this.StartPosition   = FormStartPosition.CenterParent;
            this.BackColor       = Color.White;

            this.Controls.Add(new Label { Text = "Usługa *", Font = UIHelper.FontBold, Location = new Point(15, 20), AutoSize = true });
            cboUsluga          = UIHelper.MakeComboBox(220);
            cboUsluga.Location = new Point(100, 17);
            this.Controls.Add(cboUsluga);

            this.Controls.Add(new Label { Text = "Ilość *", Font = UIHelper.FontBold, Location = new Point(15, 65), AutoSize = true });
            nudIlosc = new NumericUpDown { Minimum = 1, Maximum = 99, Value = 1, Font = UIHelper.FontNormal, Location = new Point(100, 62), Width = 80 };
            this.Controls.Add(nudIlosc);

            btnOK          = UIHelper.MakeButton("✔ Dodaj", UIHelper.ColorSuccess, 110);
            btnOK.Location = new Point(100, 115);
            btnOK.Click   += (s, e) =>
            {
                if (cboUsluga.SelectedItem == null) { UIHelper.ShowError("Wybierz usługę."); return; }
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            btnAnuluj              = UIHelper.MakeButton("✘ Anuluj", UIHelper.ColorDanger, 110);
            btnAnuluj.Location     = new Point(218, 115);
            btnAnuluj.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { btnOK, btnAnuluj });
            this.AcceptButton = btnOK;
            this.CancelButton = btnAnuluj;
            this.ResumeLayout(false);
        }
    }

    public class UslugaItem
    {
        public int    Id { get; }
        private string _display;
        public UslugaItem(int id, string nazwa, decimal cena) { Id = id; _display = $"[{id}] {nazwa} – {cena:C2}"; }
        public override string ToString() => _display;
    }
}
