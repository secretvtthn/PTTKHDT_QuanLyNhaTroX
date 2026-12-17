using System;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>Danh mục loại phòng, dịch vụ và thông tin chủ trọ (tài khoản ngân hàng dùng cho VietQR).</summary>
    internal class UcDanhMuc : UserControl, ICoTaiLai
    {
        private readonly DataGridView _loai = Ui.Luoi();
        private readonly DataGridView _dv = Ui.Luoi();
        private readonly Label _chu = Ui.Nhan("");

        public UcDanhMuc()
        {
            var cc1 = Ui.ThanhCongCu(Ui.Nhan("Loại phòng:", true),
                Ui.Nut("Thêm", (s, e) => SuaLoai(null)),
                Ui.Nut("Sửa", (s, e) => SuaLoai(Ui.MaDangChon(_loai))),
                Ui.Nut("Xóa", (s, e) => XoaLoai()));
            var cc2 = Ui.ThanhCongCu(Ui.Nhan("Dịch vụ:", true),
                Ui.Nut("Sửa đơn giá", (s, e) => SuaGiaDV()),
                Ui.Nhan("(giá mới áp dụng cho hợp đồng ký sau; hợp đồng cũ giữ giá đã thỏa thuận)"));
            var cc3 = Ui.ThanhCongCu(Ui.Nhan("Chủ nhà trọ, tài khoản nhận tiền:", true), _chu,
                Ui.Nut("Sửa thông tin", (s, e) => SuaChuTro()),
                Ui.Nut("Khôi phục dữ liệu mẫu ban đầu", (s, e) => KhoiPhuc()));
            cc3.Dock = DockStyle.Bottom;

            var tren = Ui.ChiaNgang(Ui.KhungLuoi(cc1, _loai), Ui.KhungLuoi(cc2, _dv), 560);
            Controls.Add(tren);
            Controls.Add(cc3);
        }

        public void TaiLai()
        {
            _loai.DataSource = Db.Bang("SELECT MaLoaiPhong AS [Mã loại], TenLoai AS [Tên loại], DonGiaCoBan AS [Đơn giá cơ bản], DienTich AS [Diện tích (m²)], MoTa AS [Mô tả] FROM LoaiPhong ORDER BY MaLoaiPhong");
            _dv.DataSource = Db.Bang("SELECT MaDV AS [Mã DV], TenDV AS [Tên dịch vụ], DonViTinh AS [Đơn vị tính], DonGia AS [Đơn giá], CASE TinhTheoChiSo WHEN 1 THEN 'Theo chỉ số' ELSE 'Cố định/tháng' END AS [Cách tính] FROM DichVu ORDER BY TinhTheoChiSo DESC, MaDV");
            var c = TaiKhoanService.LayChuTro();
            _chu.Text = c.HoTen + " – " + c.NganHang + " (BIN " + c.MaBIN + ") – STK " + c.SoTK;
        }

        private void SuaLoai(string ma)
        {
            bool moi = ma == null;
            var l = moi ? new LoaiPhong() : Db.MotDong<LoaiPhong>("SELECT * FROM LoaiPhong WHERE MaLoaiPhong=@p0", ma);
            using (var f = new FormNhapLieu(moi ? "Thêm loại phòng" : "Sửa loại phòng " + ma))
            {
                f.ThemChu("ma", "Mã loại", l.MaLoaiPhong).ReadOnly = !moi;
                f.ThemChu("ten", "Tên loại", l.TenLoai);
                f.ThemSo("gia", "Đơn giá cơ bản (đ)", l.DonGiaCoBan, 100000000).Increment = 100000;
                f.ThemSo("dt", "Diện tích (m²)", (decimal)l.DienTich, 500);
                f.ThemChu("mota", "Mô tả", l.MoTa);
                f.KiemTra = x => Ui.Chay(() => PhongService.LuuLoaiPhong(new LoaiPhong
                {
                    MaLoaiPhong = x.Chu("ma"), TenLoai = x.Chu("ten"), DonGiaCoBan = x.So("gia"), DienTich = x.So("dt"), MoTa = x.Chu("mota")
                }, moi));
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }

        private void XoaLoai()
        {
            string ma = Ui.MaDangChon(_loai);
            if (ma != null && Ui.Hoi("Xóa loại phòng " + ma + "?") && Ui.Chay(() => PhongService.XoaLoaiPhong(ma))) Ui.Chay(TaiLai);
        }

        private void SuaGiaDV()
        {
            string ma = Ui.MaDangChon(_dv);
            var dv = ma == null ? null : PhongService.LayDichVu(ma);
            if (dv == null) return;
            using (var f = new FormNhapLieu("Đơn giá " + dv.TenDV, 380))
            {
                f.ThemSo("gia", "Đơn giá (đ/" + dv.DonViTinh + ")", dv.DonGia, 100000000).Increment = 500;
                f.KiemTra = x => Ui.Chay(() => PhongService.CapNhatGiaDichVu(ma, x.So("gia")));
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }

        private void SuaChuTro()
        {
            var c = TaiKhoanService.LayChuTro();
            using (var f = new FormNhapLieu("Thông tin chủ nhà trọ"))
            {
                f.ThemChu("ten", "Họ tên", c.HoTen);
                f.ThemChu("sdt", "SĐT", c.SDT);
                f.ThemChu("nh", "Ngân hàng", c.NganHang);
                f.ThemChu("bin", "Mã BIN ngân hàng (6 số)", c.MaBIN);
                f.ThemChu("stk", "Số tài khoản", c.SoTK);
                f.ThemGhiChu("Mã BIN do NAPAS cấp cho từng ngân hàng, dùng trong chuỗi VietQR. Dữ liệu mẫu dùng BIN của Vietcombank (970436) với số tài khoản giả 0000000000, " +
                             "nên mã QR trong demo KHÔNG chuyển tiền được. Đổi sang tài khoản thật thì bấm \"Tạo lại mã QR\" cho các hóa đơn chưa thanh toán.");
                f.KiemTra = x => Ui.Chay(() => TaiKhoanService.CapNhatChuTro(new ChuTro
                {
                    MaChuTro = c.MaChuTro, HoTen = x.Chu("ten"), SDT = x.Chu("sdt"), NganHang = x.Chu("nh"), MaBIN = x.Chu("bin"), SoTK = x.Chu("stk")
                }));
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }

        private void KhoiPhuc()
        {
            if (!Ui.Hoi("Xóa toàn bộ dữ liệu hiện tại và nạp lại dữ liệu giả lập ban đầu?\nỨng dụng sẽ đăng xuất sau khi khôi phục.")) return;
            if (Ui.Chay(Db.KhoiPhucDuLieuMau))
            {
                Ui.Bao("Đã khôi phục dữ liệu mẫu. Vui lòng đăng nhập lại.");
                PhienLamViec.DangXuat = true;
                FindForm().Close();
            }
        }
    }
}
