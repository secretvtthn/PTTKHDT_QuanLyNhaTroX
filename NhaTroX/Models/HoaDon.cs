using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 9 – Bảng 2.18: phiếu báo tiền phòng hàng tháng kèm chuỗi VietQR và trạng thái công nợ.</summary>
    public class HoaDon
    {
        public const string CHUA_TT = "Chưa thanh toán";
        public const string CHO_DOI_SOAT = "Chờ đối soát";
        public const string MOT_PHAN = "Thanh toán một phần";
        public const string DA_TT = "Đã thanh toán";

        public const string LOAI_THANG = "Hóa đơn tháng";
        public const string LOAI_KY_CUOI = "Kỳ cuối (thanh lý)";

        public string MaHoaDon { get; set; }
        public string MaHopDong { get; set; }
        public string MaPhong { get; set; }
        public string KyHoaDon { get; set; }
        public string LoaiHD { get; set; }
        public DateTime NgayLap { get; set; }
        public DateTime HanThanhToan { get; set; }
        public long TienPhong { get; set; }
        public long TienDien { get; set; }
        public long TienNuoc { get; set; }
        public long TienDichVu { get; set; }
        public long PhuPhi { get; set; }
        public long TongTien { get; set; }
        public string NoiDungCK { get; set; }
        public string MaVietQR { get; set; }
        public string TrangThaiTT { get; set; }
        public string KhieuNai { get; set; }
        public string AnhBienLai { get; set; }
        public string MaChiSo { get; set; }

        public long TienDienNuoc { get { return TienDien + TienNuoc; } }

        public long TinhTongTien()
        {
            TongTien = TienPhong + TienDien + TienNuoc + TienDichVu + PhuPhi;
            return TongTien;
        }
    }

    /// <summary>Dòng chi tiết hóa đơn – hiện thực quan hệ HoaDon (0..*) – (1..*) DichVu ở Bảng 2.18.</summary>
    public class ChiTietHoaDon
    {
        public string MaHoaDon { get; set; }
        public int STT { get; set; }
        public string MaDV { get; set; }
        public string NoiDung { get; set; }
        public double SoLuong { get; set; }
        public string DonViTinh { get; set; }
        public long DonGia { get; set; }
        public long ThanhTien { get; set; }
    }
}
