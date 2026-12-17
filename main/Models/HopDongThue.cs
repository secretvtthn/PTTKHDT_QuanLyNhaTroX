using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 6 – Bảng 2.18: thực thể trung tâm ràng buộc KhachThue và PhongTro.</summary>
    public class HopDongThue
    {
        public const string HIEU_LUC = "Đang hiệu lực";
        public const string DA_THANH_LY = "Đã thanh lý";

        public string MaHopDong { get; set; }
        public string MaPhong { get; set; }
        public string MaKhachThue { get; set; }
        public string MaPhieuCoc { get; set; }
        public DateTime NgayLap { get; set; }
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public long GiaThueThoaThuan { get; set; }
        public long TienCoc { get; set; }
        /// <summary>Đơn giá điện, nước thỏa thuận trong hợp đồng (Bảng 2.2 bước 3: "nhân với đơn giá quy định trong hợp đồng").</summary>
        public long DonGiaDien { get; set; }
        public long DonGiaNuoc { get; set; }
        /// <summary>Chỉ số bàn giao đầu kỳ (Bảng 2.9 bước 4).</summary>
        public int ChiSoDienDau { get; set; }
        public int ChiSoNuocDau { get; set; }
        public string TrangThaiHD { get; set; }
    }
}
