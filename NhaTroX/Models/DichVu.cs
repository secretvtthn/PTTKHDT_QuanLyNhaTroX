namespace NhaTroX.Models
{
    /// <summary>Lớp 8 – Bảng 2.18: danh mục dịch vụ (điện, nước, Wifi, rác, giữ xe...).</summary>
    public class DichVu
    {
        public const string DIEN = "DIEN";
        public const string NUOC = "NUOC";

        public string MaDV { get; set; }
        public string TenDV { get; set; }
        public string DonViTinh { get; set; }
        public long DonGia { get; set; }
        /// <summary>true = tính theo chỉ số đồng hồ (điện, nước); false = phí cố định hàng tháng.</summary>
        public bool TinhTheoChiSo { get; set; }
        public override string ToString() { return TenDV; }
    }

    /// <summary>Đăng ký dịch vụ cố định của một hợp đồng (bảng trung gian, thêm ở bước thiết kế).</summary>
    public class DangKyDichVu
    {
        public string MaHopDong { get; set; }
        public string MaDV { get; set; }
        public int SoLuong { get; set; }
        public long DonGia { get; set; }
    }
}
