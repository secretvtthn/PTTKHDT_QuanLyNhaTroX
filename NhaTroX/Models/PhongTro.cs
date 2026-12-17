namespace NhaTroX.Models
{
    /// <summary>Lớp 2 – Bảng 2.18: từng phòng trọ cụ thể và trạng thái hiện tại.</summary>
    public class PhongTro
    {
        public const string TRONG = "Phòng trống";
        public const string DA_DAT_COC = "Đã đặt cọc";
        public const string DANG_THUE = "Đang thuê";
        public const string DANG_BAO_TRI = "Đang bảo trì";

        public string MaPhong { get; set; }
        public string TenPhong { get; set; }
        public int Tang { get; set; }
        public string MaLoaiPhong { get; set; }
        public long GiaThueHienTai { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }

        public bool KiemTraPhongTrong() { return TrangThai == TRONG; }
    }
}
