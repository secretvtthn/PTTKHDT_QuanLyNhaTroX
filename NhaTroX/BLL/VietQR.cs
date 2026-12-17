using System.Globalization;
using System.Text;

namespace NhaTroX.BLL
{
    /// <summary>
    /// Sinh chuỗi dữ liệu mã QR theo chuẩn VietQR (dựa trên EMVCo Merchant-Presented QR, NAPAS).
    /// Chuỗi này được vẽ thành ảnh QR; ứng dụng ngân hàng quét sẽ điền sẵn số tài khoản, số tiền và nội dung.
    /// Ứng dụng chỉ TẠO chuỗi tại máy, không gọi dịch vụ bên ngoài.
    /// </summary>
    public static class VietQR
    {
        private static string Truong(string id, string giaTri)
        {
            return id + giaTri.Length.ToString("00", CultureInfo.InvariantCulture) + giaTri;
        }

        public static string TaoChuoi(string maBIN, string soTaiKhoan, long soTien, string noiDung)
        {
            string nd = TienIch.BoDau(noiDung ?? "");
            if (nd.Length > 25) nd = nd.Substring(0, 25);

            string nguoiNhan = Truong("00", maBIN) + Truong("01", soTaiKhoan);
            string tk = Truong("00", "A000000727") + Truong("01", nguoiNhan) + Truong("02", "QRIBFTTA");

            var sb = new StringBuilder();
            sb.Append(Truong("00", "01"));                 // phiên bản
            sb.Append(Truong("01", soTien > 0 ? "12" : "11")); // 12 = mã động (có số tiền)
            sb.Append(Truong("38", tk));
            sb.Append(Truong("53", "704"));                // VND
            if (soTien > 0) sb.Append(Truong("54", soTien.ToString(CultureInfo.InvariantCulture)));
            sb.Append(Truong("58", "VN"));
            if (nd.Length > 0) sb.Append(Truong("62", Truong("08", nd)));
            sb.Append("6304");
            sb.Append(Crc16(sb.ToString()).ToString("X4"));
            return sb.ToString();
        }

        /// <summary>CRC-16/CCITT-FALSE (đa thức 0x1021, giá trị đầu 0xFFFF) theo chuẩn EMVCo.</summary>
        public static int Crc16(string s)
        {
            int crc = 0xFFFF;
            foreach (byte b in Encoding.UTF8.GetBytes(s))
            {
                crc ^= b << 8;
                for (int i = 0; i < 8; i++)
                    crc = ((crc & 0x8000) != 0) ? ((crc << 1) ^ 0x1021) & 0xFFFF : (crc << 1) & 0xFFFF;
            }
            return crc;
        }
    }
}
