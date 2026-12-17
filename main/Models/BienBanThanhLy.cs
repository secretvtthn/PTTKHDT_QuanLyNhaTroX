using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 12 – Bảng 2.18: kết quả bàn giao phòng, khấu trừ và hoàn cọc khi tất toán hợp đồng.</summary>
    public class BienBanThanhLy
    {
        public string MaBienBan { get; set; }
        public string MaHopDong { get; set; }
        public DateTime NgayThanhLy { get; set; }
        public string LyDo { get; set; }
        public bool ViPhamBaoTruoc { get; set; }
        public int ChiSoDienCuoi { get; set; }
        public int ChiSoNuocCuoi { get; set; }
        public int SoNgayOLe { get; set; }
        public long ChiPhiKyCuoi { get; set; }
        public long CongNoTonDong { get; set; }
        public long ChiPhiKhauTru { get; set; }
        public long TienCoc { get; set; }
        public long SoTienHoanCoc { get; set; }
        public long SoTienThuThem { get; set; }
        public string HienTrangPhong { get; set; }
    }

    /// <summary>Thông báo gửi tới khách thuê (hóa đơn mới, gạch nợ, nhắc nợ, tiến độ bảo trì).</summary>
    public class ThongBao
    {
        public long Id { get; set; }
        public string MaKhachThue { get; set; }
        public DateTime NgayTao { get; set; }
        public string NoiDung { get; set; }
        public bool DaDoc { get; set; }
    }
}
