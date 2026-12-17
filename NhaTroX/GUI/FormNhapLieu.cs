using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NhaTroX.GUI
{
    /// <summary>Hộp thoại nhập liệu dựng theo danh sách trường; dùng cho các biểu mẫu ngắn.</summary>
    internal class FormNhapLieu : Form
    {
        private readonly TableLayoutPanel _bang;
        private readonly FlowLayoutPanel _nut;
        private readonly Dictionary<string, Control> _o = new Dictionary<string, Control>();
        public Func<FormNhapLieu, bool> KiemTra;   // trả về false để giữ hộp thoại mở

        public FormNhapLieu(string tieuDe, int rong = 460)
        {
            Text = tieuDe;
            Font = Ui.CHU;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            _bang = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Width = rong };
            _bang.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            _bang.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, rong - 170));

            var ok = new Button { Text = "Lưu", DialogResult = DialogResult.None, AutoSize = true };
            var huy = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, AutoSize = true };
            ok.Click += (s, e) =>
            {
                if (KiemTra == null || KiemTra(this)) { DialogResult = DialogResult.OK; Close(); }
            };
            AcceptButton = ok;
            CancelButton = huy;
            _nut = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, MinimumSize = new Size(rong, 0) };
            _nut.Controls.Add(huy);
            _nut.Controls.Add(ok);

            Controls.Add(Ui.XepDoc(_bang, _nut));
        }

        /// <summary>Thêm một nút vào hàng nút cuối hộp thoại.</summary>
        public void ThemNut(Button b) { _nut.Controls.Add(b); }

        public string TenNutLuu
        {
            set { ((Button)AcceptButton).Text = value; }
        }

        private void Them(string ma, string nhan, Control o)
        {
            o.Dock = DockStyle.Fill;
            o.Margin = new Padding(3, 4, 3, 4);
            _bang.Controls.Add(new Label { Text = nhan, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
            _bang.Controls.Add(o);
            _o[ma] = o;
        }

        public TextBox ThemChu(string ma, string nhan, string giaTri = "", bool nhieuDong = false, bool chiDoc = false)
        {
            var t = new TextBox { Text = giaTri ?? "", Multiline = nhieuDong, ReadOnly = chiDoc };
            if (nhieuDong) { t.Height = 70; t.ScrollBars = ScrollBars.Vertical; }
            Them(ma, nhan, t);
            return t;
        }

        public NumericUpDown ThemSo(string ma, string nhan, decimal giaTri = 0, decimal max = 1000000000, decimal min = 0)
        {
            var n = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, giaTri)), ThousandsSeparator = true, Increment = 1 };
            Them(ma, nhan, n);
            return n;
        }

        public DateTimePicker ThemNgay(string ma, string nhan, DateTime giaTri)
        {
            var d = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = giaTri };
            Them(ma, nhan, d);
            return d;
        }

        public ComboBox ThemChon(string ma, string nhan, object[] muc, object chon = null)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            c.Items.AddRange(muc);
            if (chon != null && c.Items.Contains(chon)) c.SelectedItem = chon;
            else if (c.Items.Count > 0) c.SelectedIndex = 0;
            Them(ma, nhan, c);
            return c;
        }

        public CheckBox ThemTich(string ma, string nhan, string chuTich, bool giaTri = false)
        {
            var c = new CheckBox { Text = chuTich, Checked = giaTri, AutoSize = true };
            Them(ma, nhan, c);
            return c;
        }

        public void ThemGhiChu(string noiDung)
        {
            var l = new Label { Text = noiDung, AutoSize = true, MaximumSize = new Size(_bang.Width - 10, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 6, 3, 3) };
            _bang.Controls.Add(l);
            _bang.SetColumnSpan(l, 2);
        }

        public string Chu(string ma) { return ((TextBox)_o[ma]).Text.Trim(); }
        public long So(string ma) { return (long)((NumericUpDown)_o[ma]).Value; }
        public DateTime Ngay(string ma) { return ((DateTimePicker)_o[ma]).Value.Date; }
        public object Chon(string ma) { return ((ComboBox)_o[ma]).SelectedItem; }
        public bool Tich(string ma) { return ((CheckBox)_o[ma]).Checked; }
        public Control O(string ma) { return _o[ma]; }
    }

    /// <summary>Cửa sổ hiển thị văn bản (hợp đồng, phiếu báo, biên nhận, biên bản) – có In và Lưu .txt.</summary>
    internal class FormVanBan : Form
    {
        private readonly TextBox _txt;
        private string[] _dongIn;
        private int _dongDangIn;

        public FormVanBan(string tieuDe, string noiDung, Image anhBenPhai = null)
        {
            Text = tieuDe;
            Font = Ui.CHU;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(anhBenPhai == null ? 760 : 1000, 560);
            _txt = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = Ui.CHU_DEU, Text = noiDung.Replace("\r\n", "\n").Replace("\n", "\r\n"), Dock = DockStyle.Fill };
            var nut = Ui.ThanhCongCu(
                Ui.Nut("In...", (s, e) => In()),
                Ui.Nut("Lưu ra file .txt", (s, e) => Luu()),
                Ui.Nut("Đóng", (s, e) => Close()));
            nut.Dock = DockStyle.Bottom;
            if (anhBenPhai != null)
            {
                var pic = new PictureBox { Dock = DockStyle.Right, Width = 260, Image = anhBenPhai, SizeMode = PictureBoxSizeMode.Zoom };
                Controls.Add(_txt);
                Controls.Add(pic);
            }
            else Controls.Add(_txt);
            Controls.Add(nut);
        }

        private void Luu()
        {
            using (var d = new SaveFileDialog { Filter = "Văn bản (*.txt)|*.txt", FileName = Text.Replace(" ", "_").Replace("/", "-") + ".txt" })
                if (d.ShowDialog() == DialogResult.OK)
                    System.IO.File.WriteAllText(d.FileName, _txt.Text, new System.Text.UTF8Encoding(true));
        }

        private void In()
        {
            _dongIn = _txt.Lines;
            _dongDangIn = 0;
            using (var doc = new System.Drawing.Printing.PrintDocument())
            using (var xem = new PrintPreviewDialog { Document = doc, Width = 900, Height = 700 })
            {
                doc.DocumentName = Text;
                doc.BeginPrint += (s, e) => _dongDangIn = 0;
                doc.PrintPage += (s, e) =>
                {
                    float y = e.MarginBounds.Top;
                    float cao = Ui.CHU_DEU.GetHeight(e.Graphics);
                    while (_dongDangIn < _dongIn.Length && y + cao < e.MarginBounds.Bottom)
                    {
                        e.Graphics.DrawString(_dongIn[_dongDangIn++], Ui.CHU_DEU, Brushes.Black, e.MarginBounds.Left, y);
                        y += cao;
                    }
                    e.HasMorePages = _dongDangIn < _dongIn.Length;
                };
                xem.ShowDialog(this);
            }
        }

        public static void Hien(IWin32Window cha, string tieuDe, string noiDung, Image anh = null)
        {
            using (var f = new FormVanBan(tieuDe, noiDung, anh)) f.ShowDialog(cha);
        }
    }
}
