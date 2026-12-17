using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 3 – Bảng 2.18: thông tin định danh, liên hệ và tài khoản tra cứu của khách thuê.</summary>
    public class KhachThue
    {
        public string MaKhachThue { get; set; }
        public string HoTen { get; set; }
        public string CCCD { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string GioiTinh { get; set; }
        public string SDT { get; set; }
        public string QueQuan { get; set; }
        public string TenDangNhap { get; set; }
        public string MatKhauHash { get; set; }
    }
}
