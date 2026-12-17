using System;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>UC08 – XuLyYeuCauBaoTri (Bảng 2.15).</summary>
    internal class UcBaoTri : UserControl, ICoTaiLai
    {
        private readonly DataGridView _luoi = Ui.Luoi();

        public UcBaoTri()
        {
            var cc = Ui.ThanhCongCu(
                Ui.Nut("Xem mô tả, ảnh", (s, e) => Xem()),
                Ui.Nut("Tiếp nhận (ghi lịch hẹn)", (s, e) => TiepNhan()),
                Ui.Nut("Hoàn tất bảo trì (nhập chi phí)", (s, e) => HoanTat()),
                Ui.Nhan("  Danh sách sắp theo: chờ tiếp nhận → đang xử lý → đã xong; khẩn cấp lên trước."));
            _luoi.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Xem(); };
            Controls.Add(Ui.KhungLuoi(cc, _luoi));
        }

        public void TaiLai() { _luoi.DataSource = BaoTriService.DanhSach(); }

        public static void HienPhieu(IWin32Window cha, string ma)
        {
            var p = BaoTriService.LayPhieu(ma);
            if (p == null) return;
            string nd = "Phiếu " + p.MaPhieuBT + " – phòng " + p.MaPhong + "\r\nNgày gửi: " + p.NgayGui.ToString("dd/MM/yyyy HH:mm") +
                        "\r\nMức độ: " + p.MucDo + "\r\nTrạng thái: " + p.TrangThaiXL +
                        "\r\n\r\nSự cố: " + p.TieuDe + "\r\nMô tả: " + p.MoTaSuCo +
                        "\r\n\r\nLịch hẹn: " + p.LichHen + "\r\nNgười sửa: " + p.NguoiSua +
                        "\r\nChi phí: " + TienIch.Tien(p.ChiPhiSua) + "   Bên chịu phí: " + p.DoiTuongChiuPhi +
                        (p.MaHoaDonPhuPhi != null ? "\r\nĐã cộng vào hóa đơn: " + p.MaHoaDonPhuPhi : "");
            FormVanBan.Hien(cha, "Phiếu yêu cầu bảo trì " + p.MaPhieuBT, nd, Ui.MoAnh(p.HinhAnh));
        }

        private void Xem()
        {
            string ma = Ui.MaDangChon(_luoi);
            if (ma != null) HienPhieu(this, ma);
        }

        private void TiepNhan()
        {
            string ma = Ui.MaDangChon(_luoi);
            if (ma == null) return;
            using (var f = new FormNhapLieu("Tiếp nhận phiếu " + ma, 420))
            {
                f.ThemChu("lich", "Lịch hẹn sửa chữa", "Sáng " + DateTime.Today.AddDays(1).ToString("dd/MM"));
                f.TenNutLuu = "Chuyển sang \"Đang xử lý\"";
                f.KiemTra = x => Ui.Chay(() => BaoTriService.TiepNhan(ma, x.Chu("lich")));
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }

        private void HoanTat()
        {
            string ma = Ui.MaDangChon(_luoi);
            if (ma == null) return;
            using (var f = new FormNhapLieu("Hoàn tất bảo trì " + ma, 440))
            {
                f.ThemChon("nguoi", "Người sửa", new object[] { "Chủ trọ tự sửa", "Thợ sửa chữa bên ngoài" });
                var cp = f.ThemSo("cp", "Chi phí sửa chữa (đ)", 0, 100000000);
                cp.Increment = 10000;
                f.ThemChon("chiu", "Đối tượng chịu phí", new object[] { PhieuYeuCauBaoTri.CHU_TRO_CHIU, PhieuYeuCauBaoTri.KHACH_CHIU });
                f.ThemGhiChu("Khách thuê chịu (lỗi sử dụng chủ quan): khoản phí tự cộng vào hóa đơn tiền phòng kỳ kế tiếp (A4.1).");
                f.TenNutLuu = "Hoàn tất bảo trì";
                f.KiemTra = x => Ui.Chay(() => BaoTriService.HoanTat(ma, x.So("cp"), (string)x.Chon("chiu"), (string)x.Chon("nguoi")));
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }
    }
}
