using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>UC04 – LapVaXuatHoaDonThang (Bảng 2.11) và tra cứu hóa đơn.</summary>
    internal class UcHoaDon : UserControl, ICoTaiLai
    {
        private readonly FormChuTro _cha;
        private readonly DateTimePicker _ky = Ui.ChonKy(DateTime.Today);
        private readonly DataGridView _duThao = Ui.Luoi();
        private readonly DataGridView _ds = Ui.Luoi();
        private readonly ComboBox _locTT = Ui.HopChon(150, "(Tất cả)", HoaDon.CHUA_TT, HoaDon.CHO_DOI_SOAT, HoaDon.MOT_PHAN, HoaDon.DA_TT);
        private readonly CheckBox _moiKy = new CheckBox { Text = "Mọi kỳ", Checked = true, AutoSize = true, Margin = new Padding(3, 7, 3, 3) };
        private readonly Label _ttDuThao = Ui.Nhan("");
        private List<HoaDonNhap> _nhap = new List<HoaDonNhap>();

        public UcHoaDon(FormChuTro cha)
        {
            _cha = cha;
            var cc1 = Ui.ThanhCongCu(
                Ui.Nhan("Kỳ hóa đơn:"), _ky,
                Ui.Nut("1. Lập dự thảo hóa đơn", (s, e) => LapDuThao()),
                Ui.Nut("2. Phát hành hóa đơn", (s, e) => PhatHanh()),
                _ttDuThao);
            var cc2 = Ui.ThanhCongCu(
                Ui.Nhan("Hóa đơn đã phát hành – trạng thái:"), _locTT, _moiKy,
                Ui.Nut("Xem chi tiết, mã QR", (s, e) => XemChiTiet()),
                Ui.Nut("Tạo lại mã QR", (s, e) => TaoLaiQR()),
                Ui.Nut("Xử lý khiếu nại", (s, e) => XuLyKhieuNai()));
            _ky.ValueChanged += (s, e) => { _nhap.Clear(); _duThao.DataSource = null; _ttDuThao.Text = ""; Ui.Chay(TaiLai); };
            _locTT.SelectedIndexChanged += (s, e) => Ui.Chay(TaiLai);
            _moiKy.CheckedChanged += (s, e) => Ui.Chay(TaiLai);
            _ds.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) XemChiTiet(); };
            Controls.Add(Ui.ChiaDoc(Ui.KhungLuoi(cc1, _duThao), Ui.KhungLuoi(cc2, _ds), 250));
        }

        private string Ky { get { return TienIch.Ky(_ky.Value); } }

        public void TaiLai()
        {
            _ds.DataSource = HoaDonService.TraCuuHoaDon(_moiKy.Checked ? null : Ky, _locTT.SelectedIndex <= 0 ? null : (string)_locTT.SelectedItem);
        }

        private void LapDuThao()
        {
            KetQuaLapNhap kq = null;
            if (!Ui.Chay(() => kq = HoaDonService.LapDuThao(Ky))) return;
            if (kq.PhongChuaChot.Count > 0)
            {
                // A2.1
                if (Ui.Hoi("Phòng " + string.Join(", ", kq.PhongChuaChot) + " chưa chốt điện nước kỳ " + Ky +
                           ".\nCần chốt đủ chỉ số trước khi lập hóa đơn. Chuyển sang màn hình Ghi nhận chỉ số điện nước?"))
                    _cha.MoTabChiSo(Ky);
                return;
            }
            _nhap = kq.DanhSach;
            var dt = new DataTable();
            foreach (var c in new[] { "Mã hóa đơn", "Phòng", "Khách thuê" }) dt.Columns.Add(c, typeof(string));
            foreach (var c in new[] { "Tiền phòng", "Tiền điện", "Tiền nước", "Dịch vụ", "Phụ phí", "Tổng tiền" }) dt.Columns.Add(c, typeof(long));
            dt.Columns.Add("Nội dung CK", typeof(string));
            dt.Columns.Add("Mã VietQR", typeof(string));
            foreach (var n in _nhap)
            {
                var h = n.HoaDon;
                dt.Rows.Add(h.MaHoaDon, h.MaPhong, n.TenKhach, h.TienPhong, h.TienDien, h.TienNuoc, h.TienDichVu, h.PhuPhi, h.TongTien,
                            h.NoiDungCK, h.MaVietQR == null ? "(lỗi – tạo lại sau)" : "Đã sinh");
            }
            _duThao.DataSource = dt;
            long tong = 0;
            foreach (var n in _nhap) tong += n.HoaDon.TongTien;
            _ttDuThao.Text = _nhap.Count == 0
                ? (kq.PhongDaCoHoaDon.Count > 0 ? "  Kỳ " + Ky + " đã phát hành hóa đơn cho tất cả phòng." : "  Không có hợp đồng nào cần lập hóa đơn kỳ này.")
                : "  Dự thảo " + _nhap.Count + " hóa đơn, tổng " + TienIch.Tien(tong) + ". Kiểm tra rồi bấm Phát hành.";
        }

        private void PhatHanh()
        {
            if (_nhap.Count == 0) { Ui.Bao("Chưa có dự thảo. Bấm \"Lập dự thảo hóa đơn\" trước."); return; }
            if (!Ui.Hoi("Phát hành " + _nhap.Count + " hóa đơn kỳ " + Ky + "? Khách thuê sẽ nhận thông báo kèm mã VietQR.")) return;
            int n = 0;
            if (Ui.Chay(() => n = HoaDonService.PhatHanh(_nhap)))
            {
                Ui.Bao("Đã phát hành " + n + " hóa đơn (trạng thái \"Chưa thanh toán\").");
                _nhap.Clear();
                _duThao.DataSource = null;
                _ttDuThao.Text = "";
                Ui.Chay(TaiLai);
            }
        }

        private void XemChiTiet()
        {
            string ma = Ui.MaDangChon(_ds);
            if (ma == null) return;
            var h = HoaDonService.LayHoaDon(ma);
            FormVanBan.Hien(this, "Hóa đơn " + ma, HoaDonService.BanInPhieuBao(ma), Ui.AnhQR(h.MaVietQR));
        }

        private void TaoLaiQR()
        {
            string ma = Ui.MaDangChon(_ds);
            if (ma != null && Ui.Chay(() => HoaDonService.TaoLaiQR(ma))) Ui.Bao("Đã tạo lại mã QR cho " + ma + ".");
        }

        /// <summary>Bảng 2.3 A2 / Bảng 2.12 A4.1: kiểm tra lại đồng hồ, sửa chỉ số và tính lại; hoặc giữ nguyên.</summary>
        private void XuLyKhieuNai()
        {
            string ma = Ui.MaDangChon(_ds);
            if (ma == null) return;
            var h = HoaDonService.LayHoaDon(ma);
            if (string.IsNullOrEmpty(h.KhieuNai)) { Ui.Bao("Hóa đơn này không có khiếu nại."); return; }
            var cs = DAL.Db.MotDong<ChiSoDienNuoc>("SELECT * FROM ChiSoDienNuoc WHERE MaChiSo=@p0", h.MaChiSo);
            using (var f = new FormNhapLieu("Xử lý khiếu nại hóa đơn " + ma, 480))
            {
                f.ThemChu("kn", "Nội dung khiếu nại", h.KhieuNai, true, true);
                if (cs != null)
                {
                    f.ThemChu("cu", "Chỉ số kỳ trước", "Điện " + cs.ChiSoDienCu + "  –  Nước " + cs.ChiSoNuocCu, false, true);
                    f.ThemSo("dien", "Điện mới (sau kiểm tra)", cs.ChiSoDienMoi, 99999999);
                    f.ThemSo("nuoc", "Nước mới (sau kiểm tra)", cs.ChiSoNuocMoi, 99999999);
                }
                f.ThemChon("cach", "Kết quả kiểm tra", new object[] { "Sửa chỉ số và tính lại hóa đơn", "Số liệu đúng – giữ nguyên, đóng khiếu nại" });
                f.TenNutLuu = "Xác nhận";
                f.KiemTra = x =>
                {
                    if (x.Chon("cach").ToString().StartsWith("Sửa"))
                        return Ui.Chay(() => { HoaDonService.SuaChiSoVaTinhLai(ma, (int)x.So("dien"), (int)x.So("nuoc")); ThanhToanService.XoaKhieuNai(ma); });
                    return Ui.Chay(() =>
                    {
                        ThanhToanService.XoaKhieuNai(ma);
                        var hd = HopDongService.LayHopDong(h.MaHopDong);
                        ThongBaoService.Gui(hd.MaKhachThue, "Khiếu nại hóa đơn " + ma + ": chủ trọ đã kiểm tra đồng hồ, số liệu đúng, hóa đơn giữ nguyên.");
                    });
                };
                if (f.ShowDialog(this) == DialogResult.OK) { Ui.Bao("Đã xử lý khiếu nại và báo cho khách thuê."); Ui.Chay(TaiLai); }
            }
        }
    }
}
