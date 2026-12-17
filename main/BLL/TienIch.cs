using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace NhaTroX.BLL
{
    /// <summary>Lỗi nghiệp vụ: thông điệp hiển thị thẳng cho người dùng.</summary>
    public class LoiNghiepVu : Exception
    {
        public LoiNghiepVu(string thongDiep) : base(thongDiep) { }
    }

    /// <summary>Đồng hồ của hệ thống. Bình thường là giờ máy; khi nạp dữ liệu giả lập thì được đặt về ngày trong quá khứ.</summary>
    public static class DongHo
    {
        private static DateTime? _codinh;
        public static DateTime Nay { get { return _codinh ?? DateTime.Now; } }
        public static void DatCoDinh(DateTime? t) { _codinh = t; }
    }

    public static class TienIch
    {
        public static string Tien(long soTien)
        {
            return soTien.ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", ".") + " đ";
        }

        public static string So(long so)
        {
            return so.ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", ".");
        }

        public static string Ngay(DateTime d) { return d.ToString("dd/MM/yyyy"); }

        public static string BamMatKhau(string matKhau)
        {
            using (var sha = SHA256.Create())
            {
                byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes("NhaTroX:" + (matKhau ?? "")));
                var sb = new StringBuilder();
                foreach (byte x in b) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>Kỳ dạng yyyy-MM.</summary>
        public static string Ky(DateTime d) { return d.ToString("yyyy-MM", CultureInfo.InvariantCulture); }

        public static DateTime DauKy(string ky)
        {
            return DateTime.ParseExact(ky + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static DateTime CuoiKy(string ky) { return DauKy(ky).AddMonths(1).AddDays(-1); }

        public static string KyTruoc(string ky) { return Ky(DauKy(ky).AddMonths(-1)); }

        public static string KySo(string ky) { return ky.Replace("-", ""); }   // 2026-11 -> 202611

        public static string BoDau(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            string tach = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in tach)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
        }

        /// <summary>Chuẩn hóa nội dung chuyển khoản để so khớp: bỏ dấu, viết hoa, bỏ mọi ký tự không phải chữ/số.</summary>
        public static string ChuanHoaNoiDung(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (char c in BoDau(s).ToUpperInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        public static bool LaChuoiSo(string s, int doDai)
        {
            if (s == null || s.Length != doDai) return false;
            foreach (char c in s) if (c < '0' || c > '9') return false;
            return true;
        }

        public static bool SdtHopLe(string sdt) { return LaChuoiSo(sdt, 10) && sdt[0] == '0'; }

        public static bool CccdHopLe(string cccd) { return LaChuoiSo(cccd, 12); }
    }
}
