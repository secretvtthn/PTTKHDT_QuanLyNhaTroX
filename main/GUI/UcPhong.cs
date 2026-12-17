using System;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>UC01 – QuanLyDanhMucPhong (Bảng 2.8).</summary>
    internal class UcPhong : UserControl, ICoTaiLai
    {
        private readonly DataGridView _luoi = Ui.Luoi();
        private readonly TextBox _tim = new TextBox { Width = 160, Margin = new Padding(3, 5, 3, 3) };
        private readonly ComboBox _trangThai = Ui.HopChon(140, "(Tất cả)", PhongTro.TRONG, PhongTro.DA_DAT_COC, PhongTro.DANG_THUE, PhongTro.DANG_BAO_TRI);
        private readonly Label _tongHop = Ui.Nhan("");

        public UcPhong()
        {
            var cc = Ui.ThanhCongCu(
                Ui.Nhan("Tìm mã/tên:"), _tim, Ui.Nhan("Trạng thái:"), _trangThai,
                Ui.Nut("Tra cứu", (s, e) => Ui.Chay(TaiLai)),
                Ui.Nut("Thêm phòng mới", (s, e) => Sua(null)),
                Ui.Nut("Cập nhật phòng", (s, e) => Sua(Ui.MaDangChon(_luoi))),
                Ui.Nut("Xóa phòng", (s, e) => Xoa()),
                _tongHop);
            _trangThai.SelectedIndexChanged += (s, e) => Ui.Chay(TaiLai);
            _luoi.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Sua(Ui.MaDangChon(_luoi)); };
            Controls.Add(Ui.KhungLuoi(cc, _luoi));
        }

        public void TaiLai()
        {
            string tt = _trangThai.SelectedIndex <= 0 ? null : (string)_trangThai.SelectedItem;
            var dt = PhongService.TraCuuPhong(_tim.Text, tt);
            _luoi.DataSource = dt;
            int dangThue = 0;
            foreach (System.Data.DataRow r in dt.Rows) if (Convert.ToString(r["Trạng thái"]) == PhongTro.DANG_THUE) dangThue++;
            _tongHop.Text = "  " + dt.Rows.Count + " phòng, " + dangThue + " đang thuê";
        }

        private void Sua(string maPhong)
        {
            PhongTro p = maPhong == null ? new PhongTro { Tang = 1, TrangThai = PhongTro.TRONG } : PhongService.LayPhong(maPhong);
            if (p == null) return;
            bool moi = maPhong == null;
            var loai = PhongService.DanhSachLoaiPhong().ToArray();
            LoaiPhong loaiChon = Array.Find(loai, l => l.MaLoaiPhong == p.MaLoaiPhong);

            using (var f = new FormNhapLieu(moi ? "Thêm phòng mới" : "Cập nhật phòng " + p.MaPhong))
            {
                var ma = f.ThemChu("ma", "Mã phòng", p.MaPhong);
                ma.ReadOnly = !moi;
                f.ThemChu("ten", "Tên phòng", p.TenPhong);
                f.ThemSo("tang", "Tầng", p.Tang, 50);
                var cbLoai = f.ThemChon("loai", "Loại phòng", loai, loaiChon);
                var gia = f.ThemSo("gia", "Giá thuê cơ bản (đ/tháng)", p.GiaThueHienTai > 0 ? p.GiaThueHienTai : (loai.Length > 0 ? loai[0].DonGiaCoBan : 0), 100000000);
                gia.Increment = 100000;
                if (moi) cbLoai.SelectedIndexChanged += (s, e) => { var l = cbLoai.SelectedItem as LoaiPhong; if (l != null) gia.Value = l.DonGiaCoBan; };
                bool khoaTrangThai = p.TrangThai == PhongTro.DANG_THUE || p.TrangThai == PhongTro.DA_DAT_COC;
                f.ThemChon("tt", "Trạng thái", khoaTrangThai ? new object[] { p.TrangThai } : new object[] { PhongTro.TRONG, PhongTro.DANG_BAO_TRI }, p.TrangThai);
                f.ThemChu("ghichu", "Ghi chú", p.GhiChu, true);
                if (khoaTrangThai) f.ThemGhiChu("Trạng thái \"" + p.TrangThai + "\" do hợp đồng/phiếu cọc quyết định nên không sửa tay.");
                f.KiemTra = x =>
                {
                    var l = x.Chon("loai") as LoaiPhong;
                    var np = new PhongTro
                    {
                        MaPhong = x.Chu("ma"), TenPhong = x.Chu("ten"), Tang = (int)x.So("tang"),
                        MaLoaiPhong = l == null ? null : l.MaLoaiPhong, GiaThueHienTai = x.So("gia"),
                        TrangThai = (string)x.Chon("tt"), GhiChu = x.Chu("ghichu")
                    };
                    return Ui.Chay(() => PhongService.LuuPhong(np, moi));
                };
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    Ui.Bao("Cập nhật danh mục phòng thành công.");
                    Ui.Chay(TaiLai);
                }
            }
        }

        private void Xoa()
        {
            string ma = Ui.MaDangChon(_luoi);
            if (ma == null || !Ui.Hoi("Xóa phòng " + ma + "?")) return;
            if (Ui.Chay(() => PhongService.XoaPhong(ma))) Ui.Chay(TaiLai);
        }
    }
}
