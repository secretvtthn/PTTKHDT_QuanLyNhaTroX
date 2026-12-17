namespace NhaTroX.Models
{
    /// <summary>Lớp 4 – Bảng 2.18: chủ cơ sở Nhà trọ X, kèm tài khoản ngân hàng dùng để sinh mã VietQR.</summary>
    public class ChuTro
    {
        public string MaChuTro { get; set; }
        public string HoTen { get; set; }
        public string SDT { get; set; }
        public string SoTK { get; set; }
        public string NganHang { get; set; }
        /// <summary>Mã BIN ngân hàng theo chuẩn VietQR (6 chữ số).</summary>
        public string MaBIN { get; set; }
        public string TenDangNhap { get; set; }
        public string MatKhauHash { get; set; }
    }
}
