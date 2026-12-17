using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 7 – Bảng 2.18: lịch sử chốt đồng hồ điện, nước từng kỳ của mỗi phòng.</summary>
    public class ChiSoDienNuoc
    {
        public string MaChiSo { get; set; }
        public string MaPhong { get; set; }
        public string MaHopDong { get; set; }
        /// <summary>Kỳ ghi sổ dạng yyyy-MM.</summary>
        public string KyGhiSo { get; set; }
        public DateTime NgayChot { get; set; }
        public int ChiSoDienCu { get; set; }
        public int ChiSoDienMoi { get; set; }
        public int ChiSoNuocCu { get; set; }
        public int ChiSoNuocMoi { get; set; }

        public int SanLuongDien { get { return ChiSoDienMoi - ChiSoDienCu; } }
        public int SanLuongNuoc { get { return ChiSoNuocMoi - ChiSoNuocCu; } }
    }
}
