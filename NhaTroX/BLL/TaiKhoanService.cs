using System;
using System.Collections.Generic;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    public static class TaiKhoanService
    {
        /// <summary>Đăng nhập: trả về true nếu thành công; laChuTro cho biết vai trò.</summary>
        public static bool DangNhap(string tenDangNhap, string matKhau, out bool laChuTro, out string ma)
        {
            laChuTro = false;
            ma = null;
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return false;
            string bam = TienIch.BamMatKhau(matKhau);
            var chu = Db.MotDong<ChuTro>("SELECT * FROM ChuTro WHERE TenDangNhap=@p0", tenDangNhap.Trim());
            if (chu != null)
            {
                if (chu.MatKhauHash != bam) return false;
                laChuTro = true;
                ma = chu.MaChuTro;
                return true;
            }
            var kh = Db.MotDong<KhachThue>("SELECT * FROM KhachThue WHERE TenDangNhap=@p0", tenDangNhap.Trim());
            if (kh == null || kh.MatKhauHash != bam) return false;
            ma = kh.MaKhachThue;
            return true;
        }

        public static void DoiMatKhau(bool laChuTro, string ma, string matKhauCu, string matKhauMoi)
        {
            string bang = laChuTro ? "ChuTro" : "KhachThue";
            string khoa = laChuTro ? "MaChuTro" : "MaKhachThue";
            string hienTai = Convert.ToString(Db.GiaTri("SELECT MatKhauHash FROM " + bang + " WHERE " + khoa + "=@p0", ma));
            if (hienTai != TienIch.BamMatKhau(matKhauCu)) throw new LoiNghiepVu("Mật khẩu cũ không đúng.");
            if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 6) throw new LoiNghiepVu("Mật khẩu mới phải có ít nhất 6 ký tự.");
            Db.ThucThi("UPDATE " + bang + " SET MatKhauHash=@p1 WHERE " + khoa + "=@p0", ma, TienIch.BamMatKhau(matKhauMoi));
        }

        public static ChuTro LayChuTro()
        {
            return Db.MotDong<ChuTro>("SELECT * FROM ChuTro LIMIT 1");
        }

        /// <summary>Cập nhật thông tin chủ trọ và tài khoản ngân hàng nhận tiền (dùng để sinh VietQR).</summary>
        public static void CapNhatChuTro(ChuTro c)
        {
            if (string.IsNullOrWhiteSpace(c.HoTen)) throw new LoiNghiepVu("Họ tên chủ trọ không được trống.");
            if (!TienIch.LaChuoiSo(c.MaBIN, 6)) throw new LoiNghiepVu("Mã BIN ngân hàng gồm 6 chữ số (tra trên danh sách ngân hàng VietQR của NAPAS).");
            if (string.IsNullOrWhiteSpace(c.SoTK) || c.SoTK.Length > 19) throw new LoiNghiepVu("Số tài khoản không hợp lệ.");
            Db.ThucThi("UPDATE ChuTro SET HoTen=@p1, SDT=@p2, SoTK=@p3, NganHang=@p4, MaBIN=@p5 WHERE MaChuTro=@p0",
                c.MaChuTro, c.HoTen.Trim(), c.SDT, c.SoTK.Trim(), c.NganHang, c.MaBIN);
        }
    }

    public static class ThongBaoService
    {
        public static void Gui(string maKhach, string noiDung)
        {
            if (string.IsNullOrEmpty(maKhach)) return;
            Db.Them(new ThongBao { MaKhachThue = maKhach, NgayTao = DongHo.Nay, NoiDung = noiDung, DaDoc = false });
        }

        public static List<ThongBao> CuaKhach(string maKhach)
        {
            return Db.DanhSach<ThongBao>("SELECT * FROM ThongBao WHERE MaKhachThue=@p0 ORDER BY NgayTao DESC, Id DESC", maKhach);
        }

        public static long SoChuaDoc(string maKhach)
        {
            return Db.DemSo("SELECT COUNT(*) FROM ThongBao WHERE MaKhachThue=@p0 AND DaDoc=0", maKhach);
        }

        public static void DanhDauDaDoc(string maKhach)
        {
            Db.ThucThi("UPDATE ThongBao SET DaDoc=1 WHERE MaKhachThue=@p0", maKhach);
        }
    }
}
