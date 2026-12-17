using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>UC06 – DoiSoatVaGachNo (Bảng 2.13).</summary>
    internal class UcDoiSoat : UserControl, ICoTaiLai
    {
        private readonly DataGridView _hoaDon = Ui.Luoi();
        private readonly DataGridView _saoKe = Ui.Luoi();
        private List<GoiYKhop> _goiY = new List<GoiYKhop>();

        public UcDoiSoat()
        {
            var cc1 = Ui.ThanhCongCu(
                Ui.Nhan("Hóa đơn chờ đối soát / chưa thanh toán:", true),
                Ui.Nut("Xem biên lai khách gửi", (s, e) => XemBienLai()),
                Ui.Nut("Ghi nhận thu tiền (nhập số tiền thực nhận)", (s, e) => GhiNhanThu(null, 0)),
                Ui.Nut("Lịch sử thu, in biên nhận", (s, e) => LichSu()));
            var cc2 = Ui.ThanhCongCu(
                Ui.Nhan("Sao kê ngân hàng:", true),
                Ui.Nut("Nhập file sao kê (.csv)", (s, e) => NhapSaoKe()),
                Ui.Nut("Đối chiếu tự động theo nội dung VietQR", (s, e) => Ui.Chay(DoiChieu)),
                Ui.Nut("Xác nhận gạch nợ giao dịch đang chọn", (s, e) => GachNoTuSaoKe()));
            var huongDan = Ui.GhiChuDuoi("Quy trình: nhập file sao kê → đối chiếu (so nội dung chuyển khoản với nội dung VietQR của từng hóa đơn) → chọn dòng khớp → xác nhận gạch nợ. " +
                       "Tiền mặt: chọn hóa đơn ở bảng trên → Ghi nhận thu tiền. File mẫu (giả lập): SaoKe_GiaLap_12-2026.csv trong thư mục chạy.");
            var duoi = Ui.KhungLuoi(cc2, _saoKe);
            duoi.Controls.Add(huongDan);
            Controls.Add(Ui.ChiaDoc(Ui.KhungLuoi(cc1, _hoaDon), duoi, 300));
        }

        public void TaiLai()
        {
            _hoaDon.DataSource = HoaDonService.HoaDonCanDoiSoat();
            DoiChieu();
        }

        private void DoiChieu()
        {
            _goiY = ThanhToanService.DoiChieuSaoKe();
            _saoKe.DataSource = Ui.BangTuDanhSach(_goiY, "MaGD=Mã GD", "NgayGD=Ngày GD", "SoTien=Số tiền", "NoiDung=Nội dung chuyển khoản",
                                                  "MaHoaDon=Hóa đơn khớp", "ConNo=Còn nợ của HĐ", "KetLuan=Kết luận");
        }

        private void NhapSaoKe()
        {
            using (var d = new OpenFileDialog { Filter = "Sao kê CSV (*.csv)|*.csv", InitialDirectory = Db.ThuMucChay, Title = "Chọn file sao kê (cột: MaGD,NgayGD,SoTien,NoiDung)" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                int n = 0;
                if (Ui.Chay(() => n = ThanhToanService.NhapSaoKe(d.FileName)))
                {
                    Ui.Bao("Đã nhập " + n + " giao dịch mới (giao dịch trùng mã được bỏ qua).");
                    Ui.Chay(DoiChieu);
                }
            }
        }

        private void GachNoTuSaoKe()
        {
            if (_saoKe.CurrentRow == null || _saoKe.CurrentRow.Index >= _goiY.Count) return;
            var g = _goiY[_saoKe.CurrentRow.Index];
            if (g.MaHoaDon == null) { Ui.Bao("Giao dịch này không khớp hóa đơn nào; kiểm tra thủ công rồi ghi nhận ở bảng hóa đơn nếu cần."); return; }
            GhiNhanThu(g, g.SoTien);
        }

        /// <summary>Bước 4 + A4.1: nhập số tiền thực nhận; thiếu thì "Thanh toán một phần" và gửi nhắc nợ.</summary>
        private void GhiNhanThu(GoiYKhop g, long soTien)
        {
            string ma = g != null ? g.MaHoaDon : Ui.MaDangChon(_hoaDon);
            if (ma == null) return;
            var h = HoaDonService.LayHoaDon(ma);
            long conNo = ThanhToanService.ConNo(ma);
            using (var f = new FormNhapLieu("Xác nhận gạch nợ " + ma, 460))
            {
                f.ThemChu("hd", "Hóa đơn", ma + " – phòng " + h.MaPhong + " – kỳ " + h.KyHoaDon, false, true);
                f.ThemChu("tong", "Tổng / còn nợ", TienIch.Tien(h.TongTien) + "  /  " + TienIch.Tien(conNo), false, true);
                f.ThemChon("ht", "Hình thức", g != null ? new object[] { PhieuThanhToan.CK_QR } : new object[] { PhieuThanhToan.TIEN_MAT, PhieuThanhToan.CK_QR });
                f.ThemChu("gd", "Mã giao dịch ngân hàng", g != null ? g.MaGD : "", false, g != null);
                var so = f.ThemSo("tien", "Số tiền thực nhận (đ)", g != null ? soTien : conNo, 1000000000);
                so.Increment = 1000;
                f.ThemChu("ghichu", "Ghi chú");
                f.TenNutLuu = "Xác nhận gạch nợ";
                KetQuaGachNo kq = null;
                f.KiemTra = x => Ui.Chay(() => kq = ThanhToanService.XacNhanGachNo(ma, x.So("tien"), (string)x.Chon("ht"), x.Chu("gd"), x.Chu("ghichu")));
                if (f.ShowDialog(this) != DialogResult.OK) return;
                string tb = "Hóa đơn " + ma + " → " + kq.TrangThaiMoi + ".";
                if (kq.ConNo > 0) tb += "\nCòn nợ " + TienIch.Tien(kq.ConNo) + " – đã gửi thông báo nhắc nợ cho khách thuê.";
                if (kq.TienThua > 0) tb += "\nKhách chuyển dư " + TienIch.Tien(kq.TienThua) + ", cần hoàn lại hoặc trừ vào kỳ sau.";
                Ui.Bao(tb);
                FormVanBan.Hien(this, "Biên nhận " + kq.Phieu.MaTT, ThanhToanService.BienNhan(kq.Phieu.MaTT));
                Ui.Chay(TaiLai);
            }
        }

        private void XemBienLai()
        {
            string ma = Ui.MaDangChon(_hoaDon);
            if (ma == null) return;
            var h = HoaDonService.LayHoaDon(ma);
            if (string.IsNullOrEmpty(h.AnhBienLai)) { Ui.Bao("Khách chưa gửi ảnh biên lai cho hóa đơn này."); return; }
            Ui.HienAnh("Biên lai " + ma, Ui.MoAnh(h.AnhBienLai));
        }

        private void LichSu()
        {
            string ma = Ui.MaDangChon(_hoaDon);
            if (ma == null) return;
            using (var f = new Form { Text = "Các lần thu của hóa đơn " + ma, Size = new System.Drawing.Size(800, 320), StartPosition = FormStartPosition.CenterParent, Font = Ui.CHU })
            {
                var g = Ui.Luoi();
                g.DataSource = ThanhToanService.PhieuThanhToanCuaHoaDon(ma);
                var cc = Ui.ThanhCongCu(Ui.Nut("In biên nhận dòng chọn", (s, e) =>
                {
                    string mt = Ui.MaDangChon(g);
                    if (mt != null) FormVanBan.Hien(f, "Biên nhận " + mt, ThanhToanService.BienNhan(mt));
                }));
                f.Controls.Add(Ui.KhungLuoi(cc, g));
                f.ShowDialog(this);
            }
        }
    }
}
