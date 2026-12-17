using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    public class BaoCaoTongHop
    {
        public string TuKy, DenKy;
        public long SoHoaDon;
        public long DoanhThuDuKien;    // tổng tiền các hóa đơn có kỳ trong khoảng
        public long ThucThu;           // đã thu của các hóa đơn đó
        public long CongNoChuaThu;
        public long ChiPhiBaoTri;      // phiếu bảo trì chủ trọ chịu, hoàn thành trong khoảng
        public long TienCocBiMat;      // khách vi phạm hạn báo trước, thanh lý trong khoảng
        public long LoiNhuanRong;
        public int TongSoPhong, SoPhongDangThue;
        public double TyLeLapDay;
        public DataTable TheoThang;
        public DataTable CongNoTonDong;
    }

    /// <summary>UC10 – ThongKeDoanhThuCongNo (Bảng 2.17).</summary>
    public static class ThongKeService
    {
        /// <summary>Khoảng kỳ theo bộ lọc: Tháng / Quý / Năm.</summary>
        public static void KhoangKy(string loai, int nam, int so, out string tuKy, out string denKy)
        {
            if (loai == "Năm") { tuKy = nam + "-01"; denKy = nam + "-12"; return; }
            if (loai == "Quý")
            {
                int thangDau = (so - 1) * 3 + 1;
                tuKy = nam + "-" + thangDau.ToString("00");
                denKy = nam + "-" + (thangDau + 2).ToString("00");
                return;
            }
            tuKy = denKy = nam + "-" + so.ToString("00");
        }

        /// <summary>Bước 4: tổng hợp số liệu. Trả về null nếu kỳ chưa có dữ liệu (A4.1).</summary>
        public static BaoCaoTongHop TongHop(string tuKy, string denKy)
        {
            var bc = new BaoCaoTongHop { TuKy = tuKy, DenKy = denKy };
            DateTime tu = TienIch.DauKy(tuKy), den = TienIch.CuoiKy(denKy).AddDays(1);

            bc.SoHoaDon = Db.DemSo("SELECT COUNT(*) FROM HoaDon WHERE KyHoaDon BETWEEN @p0 AND @p1", tuKy, denKy);
            bc.DoanhThuDuKien = Db.DemSo("SELECT IFNULL(SUM(TongTien),0) FROM HoaDon WHERE KyHoaDon BETWEEN @p0 AND @p1", tuKy, denKy);
            bc.ThucThu = Db.DemSo(@"SELECT IFNULL(SUM(t.SoTienThu),0) FROM PhieuThanhToan t JOIN HoaDon h ON h.MaHoaDon=t.MaHoaDon
                                    WHERE h.KyHoaDon BETWEEN @p0 AND @p1", tuKy, denKy);
            bc.CongNoChuaThu = bc.DoanhThuDuKien - bc.ThucThu;
            bc.ChiPhiBaoTri = Db.DemSo(@"SELECT IFNULL(SUM(ChiPhiSua),0) FROM PhieuYeuCauBaoTri
                                         WHERE TrangThaiXL=@p0 AND DoiTuongChiuPhi=@p1 AND NgayHoanThanh>=@p2 AND NgayHoanThanh<@p3",
                                       PhieuYeuCauBaoTri.HOAN_THANH, PhieuYeuCauBaoTri.CHU_TRO_CHIU, tu, den);
            bc.TienCocBiMat = Db.DemSo("SELECT IFNULL(SUM(TienCoc),0) FROM BienBanThanhLy WHERE ViPhamBaoTruoc=1 AND NgayThanhLy>=@p0 AND NgayThanhLy<@p1", tu, den);
            bc.LoiNhuanRong = bc.ThucThu + bc.TienCocBiMat - bc.ChiPhiBaoTri;

            bc.TongSoPhong = (int)Db.DemSo("SELECT COUNT(*) FROM PhongTro");
            bc.SoPhongDangThue = (int)Db.DemSo("SELECT COUNT(*) FROM PhongTro WHERE TrangThai=@p0", PhongTro.DANG_THUE);
            bc.TyLeLapDay = bc.TongSoPhong == 0 ? 0 : 100.0 * bc.SoPhongDangThue / bc.TongSoPhong;

            bc.TheoThang = Db.Bang(@"SELECT h.KyHoaDon AS [Kỳ], COUNT(*) AS [Số hóa đơn], SUM(h.TongTien) AS [Doanh thu dự kiến],
                                            SUM(IFNULL((SELECT SUM(SoTienThu) FROM PhieuThanhToan t WHERE t.MaHoaDon=h.MaHoaDon),0)) AS [Thực thu],
                                            SUM(h.TienDien) AS [Tiền điện], SUM(h.TienNuoc) AS [Tiền nước]
                                     FROM HoaDon h WHERE h.KyHoaDon BETWEEN @p0 AND @p1 GROUP BY h.KyHoaDon ORDER BY h.KyHoaDon", tuKy, denKy);
            bc.CongNoTonDong = Db.Bang(@"SELECT h.MaHoaDon AS [Mã hóa đơn], h.KyHoaDon AS [Kỳ], h.MaPhong AS [Phòng], k.HoTen AS [Khách thuê], k.SDT AS [SĐT],
                                                h.TongTien - IFNULL((SELECT SUM(SoTienThu) FROM PhieuThanhToan t WHERE t.MaHoaDon=h.MaHoaDon),0) AS [Còn nợ],
                                                h.HanThanhToan AS [Hạn TT], h.TrangThaiTT AS [Trạng thái]
                                         FROM HoaDon h JOIN HopDongThue d ON d.MaHopDong=h.MaHopDong JOIN KhachThue k ON k.MaKhachThue=d.MaKhachThue
                                         WHERE h.TrangThaiTT<>@p0 AND h.KyHoaDon<=@p1 ORDER BY h.KyHoaDon, h.MaPhong", HoaDon.DA_TT, denKy);

            if (bc.SoHoaDon == 0 && bc.ChiPhiBaoTri == 0 && bc.TienCocBiMat == 0) return null;
            return bc;
        }

        public static void XuatCsv(BaoCaoTongHop bc, string duongDan)
        {
            var sb = new StringBuilder();
            sb.AppendLine("BAO CAO DOANH THU VA CONG NO - NHA TRO X");
            sb.AppendLine("Tu ky," + bc.TuKy + ",Den ky," + bc.DenKy);
            sb.AppendLine("Doanh thu du kien," + bc.DoanhThuDuKien);
            sb.AppendLine("Thuc thu," + bc.ThucThu);
            sb.AppendLine("Cong no chua thu," + bc.CongNoChuaThu);
            sb.AppendLine("Chi phi bao tri (chu tro chiu)," + bc.ChiPhiBaoTri);
            sb.AppendLine("Tien coc bi mat (vi pham)," + bc.TienCocBiMat);
            sb.AppendLine("Loi nhuan rong," + bc.LoiNhuanRong);
            sb.AppendLine("Ty le lap day hien tai (%)," + bc.TyLeLapDay.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine();
            GhiBang(sb, bc.TheoThang);
            sb.AppendLine();
            sb.AppendLine("CONG NO TON DONG");
            GhiBang(sb, bc.CongNoTonDong);
            // BOM để Excel đọc đúng tiếng Việt
            File.WriteAllText(duongDan, sb.ToString(), new UTF8Encoding(true));
        }

        private static void GhiBang(StringBuilder sb, DataTable dt)
        {
            var cot = new string[dt.Columns.Count];
            for (int i = 0; i < cot.Length; i++) cot[i] = dt.Columns[i].ColumnName;
            sb.AppendLine(string.Join(",", cot));
            foreach (DataRow r in dt.Rows)
            {
                var gt = new string[cot.Length];
                for (int i = 0; i < cot.Length; i++)
                {
                    string s = Convert.ToString(r[i], CultureInfo.InvariantCulture) ?? "";
                    gt[i] = s.Contains(",") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
                }
                sb.AppendLine(string.Join(",", gt));
            }
        }
    }
}
