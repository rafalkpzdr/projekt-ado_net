using System;
using System.Drawing;
using System.Windows.Forms;

namespace SystemHotelowy
{

    public static class UIHelper
    {

        public static Color ColorPrimary = Color.FromArgb(41, 128, 185);   // niebieski
        public static Color ColorSuccess = Color.FromArgb(39, 174, 96);    // zielony
        public static Color ColorDanger  = Color.FromArgb(192, 57, 43);    // czerwony
        public static Color ColorWarning = Color.FromArgb(211, 84, 0);     // pomaranczowy
        public static Color ColorPurple  = Color.FromArgb(142, 68, 173);   // fioletowy
        public static Color ColorDark    = Color.FromArgb(44, 62, 80);     // ciemny
        public static Color ColorLight   = Color.FromArgb(236, 240, 241);  // jasnoszary
        public static Color ColorWhite   = Color.White;


        public static Font FontTitle    = new Font("Segoe UI", 20f, FontStyle.Bold);
        public static Font FontSubtitle = new Font("Segoe UI", 11f, FontStyle.Bold);
        public static Font FontNormal   = new Font("Segoe UI", 9.5f);
        public static Font FontBold     = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static Font FontSmall    = new Font("Segoe UI", 8.5f);

        public static Button MakeButton(string text, Color backColor, int width = 130, int height = 36)
        {
            return new Button
            {
                Text = text,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = FontBold,
                Size = new Size(width, height),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }

        public static Button MakeMenuButton(string text, Color backColor)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Size = new Size(380, 52),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 },
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(15, 0, 0, 0)
            };
            // Efekt hover
            btn.MouseEnter += (s, e) => btn.BackColor = ControlPaint.Dark(backColor, 0.1f);
            btn.MouseLeave += (s, e) => btn.BackColor = backColor;
            return btn;
        }

        public static void StyleGrid(DataGridView dgv)
        {
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ColorDark;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = FontBold;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = ColorDark;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 0, 0, 0);
            dgv.ColumnHeadersHeight = 36;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.DefaultCellStyle.Font = FontNormal;
            dgv.DefaultCellStyle.SelectionBackColor = ColorPrimary;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250);
            dgv.RowTemplate.Height = 30;
            dgv.EnableHeadersVisualStyles = false;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = Color.FromArgb(220, 220, 220);
        }

        public static void StyleGridEditable(DataGridView dgv)
        {
            StyleGrid(dgv);
            dgv.ReadOnly = false;
            dgv.AllowUserToAddRows = true;
            dgv.AllowUserToDeleteRows = true;
            dgv.EditMode = DataGridViewEditMode.EditOnEnter;
        }

        public static TextBox MakeTextBox(int width = 280, bool multiline = false, int height = 28)
        {
            return new TextBox
            {
                Font = FontNormal,
                Width = width,
                Height = multiline ? 60 : height,
                Multiline = multiline,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        public static ComboBox MakeComboBox(int width = 280)
        {
            return new ComboBox
            {
                Font = FontNormal,
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
        }

        public static DateTimePicker MakeDatePicker(int width = 280)
        {
            return new DateTimePicker
            {
                Font = FontNormal,
                Width = width,
                Format = DateTimePickerFormat.Short
            };
        }

        public static void ShowSuccess(string message, string title = "Sukces")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void ShowError(string message, string title = "Błąd")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static bool Confirm(string message, string title = "Potwierdzenie")
        {
            return MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
