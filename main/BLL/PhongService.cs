using System.Collections.Generic;
using System.Data;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    /// <summary>UC01 – QuanLyDanhMucPhong (Bảng 2.8), gồm UC con TraCuuThongTinPhong. Kèm quản lý loại phòng và dịch vụ.</summary>
    public static class PhongService
    {
        /// <summary>TraCuuThongTinPhong: danh sách phòng kèm loại phòng, trạng thái, khách đang ở.</summary>
        public static DataTable TraCuuPhong(string tuKhoa = null, string trangThai = null)
        {
            string sql = @"SELECT p.MaPhong AS [Mã phòng], p.TenPhong AS [Tên phòng], p.Tang AS [Tầng], l.TenLoai AS [Loại phòng],
                                  l.DienTich AS [Diện tích (m²)], p.GiaThueHienTai AS [Giá thuê], p.TrangThai AS [Trạng thái],
                                  (SELECT k.HoTen FROM HopDongThue h JOIN KhachThue k ON k.MaKhachThue=h.MaKhachThue
                                    WHERE h.MaPhong=p.MaPhong AND h.TrangThaiHD=@p2) AS [Khách đang thuê],
                                  p.GhiChu AS [Ghi chú]
                           FROM PhongTro p JOIN LoaiPhong l ON l.MaLoaiPhong=p.MaLoaiPhong
                           WHERE (@p0 IS NULL OR p.MaPhong LIKE '%'||@p0||'%' OR p.TenPhong LIKE '%'||@p0||'%')
                             AND (@p1 IS NULL OR p.TrangThai=@p1)
                           ORDER BY p.Tang, p.MaPhong";
            return Db.Bang(sql, string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim(),
                           string.IsNullOrEmpty(trangThai) ? null : trangThai, HopDongThue.HIEU_LUC);
        }

        public static PhongTro LayPhong(string maPhong)
        {
            return Db.MotDong<PhongTro>("SELECT * FROM PhongTro WHERE MaPhong=@p0", maPhong);
        }

        public static List<PhongTro> PhongTheoTrangThai(params string[] trangThai)
        {
            var ds = new List<PhongTro>();
            foreach (var p in Db.DanhSach<PhongTro>("SELECT * FROM PhongTro ORDER BY Tang, MaPhong"))
                if (System.Array.IndexOf(trangThai, p.TrangThai) >= 0) ds.Add(p);
            return ds;
        }

        public static List<LoaiPhong> DanhSachLoaiPhong()
        {
            return Db.DanhSach<LoaiPhong>("SELECT * FROM LoaiPhong ORDER BY MaLoaiPhong");
        }

        /// <summary>Bước 5–6 của UC01: kiểm tra hợp lệ rồi lưu. Lỗi theo dòng phụ A5.1.</summary>
        public static void LuuPhong(PhongTro p, bool themMoi)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.MaPhong) || string.IsNullOrWhiteSpace(p.TenPhong)
                || string.IsNullOrWhiteSpace(p.MaLoaiPhong) || p.GiaThueHienTai <= 0 || p.Tang < 0)
                throw new LoiNghiepVu("Mã phòng đã tồn tại hoặc dữ liệu chưa hợp lệ.\nVui lòng nhập đủ Mã phòng, Tên phòng, Loại phòng và Giá thuê > 0.");
            p.MaPhong = p.MaPhong.Trim().ToUpperInvariant();
            p.TenPhong = p.TenPhong.Trim();

            var cu = LayPhong(p.MaPhong);
            if (themMoi)
            {
                if (cu != null) throw new LoiNghiepVu("Mã phòng đã tồn tại hoặc dữ liệu chưa hợp lệ.\nMã phòng " + p.MaPhong + " đã có trong danh mục.");
                if (p.TrangThai != PhongTro.DANG_BAO_TRI) p.TrangThai = PhongTro.TRONG;
                Db.Them(p);
            }
            else
            {
                if (cu == null) throw new LoiNghiepVu("Không tìm thấy phòng " + p.MaPhong + ".");
                // Trạng thái "Đang thuê"/"Đã đặt cọc" do hợp đồng, phiếu cọc quyết định; chỉ được chuyển tay giữa Trống <-> Đang bảo trì
                if (cu.TrangThai == PhongTro.DANG_THUE || cu.TrangThai == PhongTro.DA_DAT_COC) p.TrangThai = cu.TrangThai;
                else if (p.TrangThai != PhongTro.DANG_BAO_TRI) p.TrangThai = PhongTro.TRONG;
                Db.CapNhat(p, "MaPhong");
            }
        }

        /// <summary>Dòng phụ A3.1: không xóa phòng đang có khách thuê.</summary>
        public static void XoaPhong(string maPhong)
        {
            var p = LayPhong(maPhong);
            if (p == null) return;
            if (p.TrangThai == PhongTro.DANG_THUE) throw new LoiNghiepVu("Không thể xóa phòng đang có khách thuê.");
            if (p.TrangThai == PhongTro.DA_DAT_COC) throw new LoiNghiepVu("Phòng đang có phiếu đặt cọc giữ chỗ, hãy hủy phiếu cọc trước.");
            if (Db.DemSo("SELECT COUNT(*) FROM HopDongThue WHERE MaPhong=@p0", maPhong) > 0
                || Db.DemSo("SELECT COUNT(*) FROM PhieuDatCoc WHERE MaPhong=@p0", maPhong) > 0)
                throw new LoiNghiepVu("Phòng đã có lịch sử hợp đồng/đặt cọc nên không xóa được (để giữ chứng từ).\nCó thể chuyển phòng sang \"Đang bảo trì\" nếu tạm ngưng cho thuê.");
            Db.ThucThi("DELETE FROM PhongTro WHERE MaPhong=@p0", maPhong);
        }

        public static void LuuLoaiPhong(LoaiPhong l, bool themMoi)
        {
            if (l == null || string.IsNullOrWhiteSpace(l.MaLoaiPhong) || string.IsNullOrWhiteSpace(l.TenLoai) || l.DonGiaCoBan <= 0)
                throw new LoiNghiepVu("Vui lòng nhập Mã loại, Tên loại và Đơn giá cơ bản > 0.");
            l.MaLoaiPhong = l.MaLoaiPhong.Trim().ToUpperInvariant();
            bool daCo = Db.DemSo("SELECT COUNT(*) FROM LoaiPhong WHERE MaLoaiPhong=@p0", l.MaLoaiPhong) > 0;
            if (themMoi)
            {
                if (daCo) throw new LoiNghiepVu("Mã loại phòng đã tồn tại.");
                Db.Them(l);
            }
            else Db.CapNhat(l, "MaLoaiPhong");
        }

        public static void XoaLoaiPhong(string ma)
        {
            if (Db.DemSo("SELECT COUNT(*) FROM PhongTro WHERE MaLoaiPhong=@p0", ma) > 0)
                throw new LoiNghiepVu("Loại phòng đang được dùng cho phòng trọ, không xóa được.");
            Db.ThucThi("DELETE FROM LoaiPhong WHERE MaLoaiPhong=@p0", ma);
        }

        public static List<DichVu> DanhSachDichVu()
        {
            return Db.DanhSach<DichVu>("SELECT * FROM DichVu ORDER BY TinhTheoChiSo DESC, MaDV");
        }

        public static DichVu LayDichVu(string ma)
        {
            return Db.MotDong<DichVu>("SELECT * FROM DichVu WHERE MaDV=@p0", ma);
        }

        /// <summary>capNhatGiaDV(): giá mới áp dụng cho hợp đồng ký sau; hợp đồng cũ giữ giá đã thỏa thuận.</summary>
        public static void CapNhatGiaDichVu(string maDV, long donGia)
        {
            if (donGia < 0) throw new LoiNghiepVu("Đơn giá không hợp lệ.");
            Db.ThucThi("UPDATE DichVu SET DonGia=@p1 WHERE MaDV=@p0", maDV, donGia);
        }
    }
}
