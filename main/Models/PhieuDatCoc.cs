using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 5 – Bảng 2.18: giao dịch đặt cọc giữ phòng trước khi ký hợp đồng.</summary>
    public class PhieuDatCoc
    {
        public const string DANG_GIU = "Đang giữ phòng";
        public const string DA_CHUYEN_HD = "Đã chuyển vào hợp đồng";
        public const string DA_HUY = "Đã hủy";
        public const string DA_QUYET_TOAN = "Đã quyết toán";
        public const string MAT_COC = "Mất cọc (vi phạm)";

        public string MaPhieuCoc { get; set; }
        public string MaPhong { get; set; }
        public string MaKhachThue { get; set; }
        public DateTime NgayDatCoc { get; set; }
        public long SoTienCoc { get; set; }
        public DateTime? NgayNhanPhong { get; set; }
        public string TrangThaiCoc { get; set; }
    }
}
