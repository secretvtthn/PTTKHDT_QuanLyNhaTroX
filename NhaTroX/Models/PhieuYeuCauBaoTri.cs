using System;

namespace NhaTroX.Models
{
    /// <summary>Lớp 11 – Bảng 2.18: phiếu báo hỏng kèm hình ảnh, tiến độ và chi phí sửa chữa.</summary>
    public class PhieuYeuCauBaoTri
    {
        public const string CHO_TIEP_NHAN = "Chờ tiếp nhận";
        public const string DANG_XU_LY = "Đang xử lý";
        public const string HOAN_THANH = "Đã hoàn thành";

        public const string BINH_THUONG = "Bình thường";
        public const string KHAN_CAP = "Khẩn cấp";

        public const string CHU_TRO_CHIU = "Chủ trọ chịu";
        public const string KHACH_CHIU = "Khách thuê chịu";

        public string MaPhieuBT { get; set; }
        public string MaPhong { get; set; }
        public string MaKhachThue { get; set; }
        public DateTime NgayGui { get; set; }
        public string TieuDe { get; set; }
        public string MoTaSuCo { get; set; }
        public string MucDo { get; set; }
        public string HinhAnh { get; set; }
        public string LichHen { get; set; }
        public string NguoiSua { get; set; }
        public long ChiPhiSua { get; set; }
        public string DoiTuongChiuPhi { get; set; }
        public string TrangThaiXL { get; set; }
        public DateTime? NgayHoanThanh { get; set; }
        /// <summary>Hóa đơn đã cộng khoản phụ phí (khi khách thuê chịu phí).</summary>
        public string MaHoaDonPhuPhi { get; set; }
    }
}
