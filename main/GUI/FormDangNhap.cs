using System;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;

namespace NhaTroX.GUI
{
    internal class FormDangNhap : Form
    {
        public bool LaChuTro { get; private set; }
        public string MaNguoiDung { get; private set; }

        private readonly TextBox _ten = new TextBox { Width = 220 };
        private readonly TextBox _mk = new TextBox { Width = 220, UseSystemPasswordChar = true };

        public FormDangNhap()
        {
            Text = "Nhà trọ X – Đăng nhập";
            Font = Ui.CHU;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(16);

            var bang = new TableLayoutPanel { ColumnCount = 2, AutoSize = true };
            bang.Controls.Add(Ui.Nhan("HỆ THỐNG QUẢN LÝ NHÀ TRỌ X", true));
            bang.SetColumnSpan(bang.Controls[0], 2);
            bang.Controls.Add(Ui.Nhan("Tên đăng nhập"));
            bang.Controls.Add(_ten);
            bang.Controls.Add(Ui.Nhan("Mật khẩu"));
            bang.Controls.Add(_mk);

            var nut = new Button { Text = "Đăng nhập", AutoSize = true };
            nut.Click += (s, e) => DangNhap();
            AcceptButton = nut;
            bang.Controls.Add(new Label());
            bang.Controls.Add(nut);

            var ghiChu = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 12, 3, 3),
                Text = "Tài khoản demo (dữ liệu giả lập):\n" +
                       "• Chủ nhà trọ: chutro / 123456\n" +
                       "• Khách thuê: 0900000001 … 0900000010 / 123456\n" +
                       "  (số cuối là thứ tự khách; khách 08 đã trả phòng)"
            };
            bang.Controls.Add(ghiChu);
            bang.SetColumnSpan(ghiChu, 2);
            Controls.Add(bang);
        }

        private void DangNhap()
        {
            bool chu;
            string ma;
            if (!TaiKhoanService.DangNhap(_ten.Text, _mk.Text, out chu, out ma))
            {
                MessageBox.Show("Sai tên đăng nhập hoặc mật khẩu.", "Đăng nhập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _mk.SelectAll();
                _mk.Focus();
                return;
            }
            LaChuTro = chu;
            MaNguoiDung = ma;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>Đổi mật khẩu (dùng chung cho chủ trọ và khách thuê).</summary>
    internal static class DoiMatKhau
    {
        public static void Hien(IWin32Window cha, bool laChuTro, string ma)
        {
            using (var f = new FormNhapLieu("Đổi mật khẩu", 380))
            {
                ((TextBox)f.ThemChu("cu", "Mật khẩu cũ")).UseSystemPasswordChar = true;
                ((TextBox)f.ThemChu("moi", "Mật khẩu mới (≥ 6 ký tự)")).UseSystemPasswordChar = true;
                ((TextBox)f.ThemChu("lai", "Nhập lại mật khẩu mới")).UseSystemPasswordChar = true;
                f.KiemTra = x =>
                {
                    if (x.Chu("moi") != x.Chu("lai")) { Ui.Bao("Mật khẩu nhập lại không khớp."); return false; }
                    return Ui.Chay(() => TaiKhoanService.DoiMatKhau(laChuTro, ma, x.Chu("cu"), x.Chu("moi")));
                };
                if (f.ShowDialog(cha) == DialogResult.OK) Ui.Bao("Đã đổi mật khẩu.");
            }
        }
    }
}
