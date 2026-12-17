using System;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;

namespace NhaTroX.GUI
{
    /// <summary>Màn hình chính của Chủ nhà trọ: mỗi tab ứng với một Use-Case hệ thống ở Bảng 2.7.</summary>
    internal class FormChuTro : Form
    {
        private readonly string _ma;
        public readonly TabControl Tabs = new TabControl { Dock = DockStyle.Fill };
        public UcChiSo TabChiSo;

        public FormChuTro(string maChuTro)
        {
            _ma = maChuTro;
            var chu = TaiKhoanService.LayChuTro();
            Text = "Nhà trọ X – Chủ nhà trọ: " + chu.HoTen;
            Font = Ui.CHU;
            Size = new Size(1280, 760);
            MinimumSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;

            TabChiSo = new UcChiSo();
            Them("Phòng trọ (UC01)", new UcPhong());
            Them("Đặt cọc, hợp đồng (UC02)", new UcHopDong());
            Them("Chỉ số điện nước (UC03)", TabChiSo);
            Them("Hóa đơn tháng (UC04)", new UcHoaDon(this));
            Them("Đối soát, gạch nợ (UC06)", new UcDoiSoat());
            Them("Bảo trì (UC08)", new UcBaoTri());
            Them("Thanh lý hợp đồng (UC09)", new UcThanhLy());
            Them("Thống kê (UC10)", new UcThongKe());
            Them("Danh mục, cài đặt", new UcDanhMuc());

            // Tải lại dữ liệu mỗi khi chuyển tab để số liệu các tab luôn khớp nhau
            Tabs.SelectedIndexChanged += (s, e) => TaiLaiTabHienTai();
            Load += (s, e) => TaiLaiTabHienTai();

            var tren = Ui.ThanhCongCu(
                Ui.Nhan("Đăng nhập: " + chu.HoTen + " (Chủ nhà trọ)", true),
                Ui.Nut("Đổi mật khẩu", (s, e) => DoiMatKhau.Hien(this, true, _ma)),
                Ui.Nut("Đăng xuất", (s, e) => { PhienLamViec.DangXuat = true; Close(); }));
            var duoi = new StatusStrip();
            duoi.Items.Add(new ToolStripStatusLabel("Dữ liệu trong CSDL là dữ liệu GIẢ LẬP phục vụ demo, không phải số liệu khảo sát. File CSDL: " + DAL.Db.DuongDanDb));

            Controls.Add(Tabs);
            Controls.Add(tren);
            Controls.Add(duoi);
        }

        private void Them(string tieuDe, UserControl uc)
        {
            var tp = new TabPage(tieuDe) { Padding = new Padding(4) };
            uc.Dock = DockStyle.Fill;
            tp.Controls.Add(uc);
            Tabs.TabPages.Add(tp);
        }

        public void TaiLaiTabHienTai()
        {
            if (Tabs.SelectedTab == null || Tabs.SelectedTab.Controls.Count == 0) return;
            var t = Tabs.SelectedTab.Controls[0] as ICoTaiLai;
            if (t != null) Ui.Chay(t.TaiLai);
        }

        /// <summary>Chuyển sang tab chốt chỉ số cho kỳ chỉ định (UC04 dòng phụ A2.1).</summary>
        public void MoTabChiSo(string ky)
        {
            TabChiSo.DatKy(ky);
            foreach (TabPage tp in Tabs.TabPages)
                if (tp.Controls.Count > 0 && tp.Controls[0] == TabChiSo) { Tabs.SelectedTab = tp; break; }
        }
    }

    internal interface ICoTaiLai
    {
        void TaiLai();
    }
}
