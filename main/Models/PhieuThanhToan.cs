using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 10 – Bảng 2.18: từng lần thanh toán thực tế cho một hóa đơn.</summary>
    public class PhieuThanhToan
    {
        public const string CK_QR = "Chuyển khoản QR";
        public const string TIEN_MAT = "Tiền mặt";
        public const string KHAU_TRU_COC = "Khấu trừ tiền cọc";

        public string MaTT { get; set; }
        public string MaHoaDon { get; set; }
        public DateTime NgayTT { get; set; }
        public long SoTienThu { get; set; }
        public string PhuongThuc { get; set; }
        public string MaGDNganHang { get; set; }
        public string GhiChu { get; set; }
    }

    /// <summary>Một dòng sao kê ngân hàng (thực thể nghiệp vụ "Sao kê ngân hàng", Bảng 2.6).</summary>
    public class GiaoDichNganHang
    {
        public string MaGD { get; set; }
        public DateTime NgayGD { get; set; }
        public long SoTien { get; set; }
        public string NoiDung { get; set; }
        public string MaHoaDonKhop { get; set; }
    }
}
