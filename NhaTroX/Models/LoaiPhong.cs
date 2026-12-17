namespace NhaTroX.Models
{
    /// <summary>Lớp 1 – Bảng 2.18: phân loại nhóm phòng (phòng đơn, phòng có gác, phòng máy lạnh...).</summary>
    public class LoaiPhong
    {
        public string MaLoaiPhong { get; set; }
        public string TenLoai { get; set; }
        public long DonGiaCoBan { get; set; }
        public double DienTich { get; set; }
        public string MoTa { get; set; }
        public override string ToString() { return TenLoai; }
    }
}
