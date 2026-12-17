using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    public class GoiYKhop
    {
        public string MaGD { get; set; }
        public DateTime NgayGD { get; set; }
        public long SoTien { get; set; }
        public string NoiDung { get; set; }
        public string MaHoaDon { get; set; }
        public long ConNo { get; set; }
        public string KetLuan { get; set; }
    }

    public class KetQuaGachNo
    {
        public PhieuThanhToan Phieu;
        public string TrangThaiMoi;
        public long ConNo;
        public long TienThua;
    }

    /// <summary>UC05 – ThanhToanHoaDonQR (Bảng 2.12) và UC06 – DoiSoatVaGachNo (Bảng 2.13).</summary>
    public static class ThanhToanService
    {
        public static long DaThu(string maHoaDon)
        {
            return Db.DemSo("SELECT IFNULL(SUM(SoTienThu),0) FROM PhieuThanhToan WHERE MaHoaDon=@p0", maHoaDon);
        }

        public static long ConNo(string maHoaDon)
        {
            var h = HoaDonService.LayHoaDon(maHoaDon);
            return h == null ? 0 : Math.Max(0, h.TongTien - DaThu(maHoaDon));
        }

        // ---------------- UC05: phía khách thuê ----------------

        /// <summary>Bước 5–6: khách bấm "Xác nhận đã chuyển khoản" (có thể kèm ảnh biên lai) → "Chờ đối soát".</summary>
        public static void KhachXacNhanDaChuyenKhoan(string maHoaDon, string maKhach, string duongDanAnhBienLai)
        {
            var h = HoaDonCuaKhach(maHoaDon, maKhach);
            if (h.TrangThaiTT == HoaDon.DA_TT) throw new LoiNghiepVu("Hóa đơn đã thanh toán.");
            string tep = null;
            if (!string.IsNullOrEmpty(duongDanAnhBienLai)) tep = LuuTepDinhKem(duongDanAnhBienLai, "BL_" + maHoaDon);
            Db.ThucThi("UPDATE HoaDon SET TrangThaiTT=@p1, AnhBienLai=IFNULL(@p2, AnhBienLai) WHERE MaHoaDon=@p0",
                       maHoaDon, HoaDon.CHO_DOI_SOAT, tep);
        }

        /// <summary>Dòng phụ A4.1: khách gửi khiếu nại số liệu trước khi thanh toán.</summary>
        public static void KhachKhieuNai(string maHoaDon, string maKhach, string noiDung)
        {
            HoaDonCuaKhach(maHoaDon, maKhach);
            if (string.IsNullOrWhiteSpace(noiDung)) throw new LoiNghiepVu("Vui lòng nhập nội dung khiếu nại.");
            Db.ThucThi("UPDATE HoaDon SET KhieuNai=@p1 WHERE MaHoaDon=@p0",
                       maHoaDon, TienIch.Ngay(DongHo.Nay) + ": " + noiDung.Trim());
        }

        public static void XoaKhieuNai(string maHoaDon)
        {
            Db.ThucThi("UPDATE HoaDon SET KhieuNai=NULL WHERE MaHoaDon=@p0", maHoaDon);
        }

        private static HoaDon HoaDonCuaKhach(string maHoaDon, string maKhach)
        {
            var h = HoaDonService.LayHoaDon(maHoaDon);
            if (h == null) throw new LoiNghiepVu("Không tìm thấy hóa đơn.");
            var hd = HopDongService.LayHopDong(h.MaHopDong);
            if (hd.MaKhachThue != maKhach) throw new LoiNghiepVu("Hóa đơn không thuộc tài khoản này.");
            return h;
        }

        internal static string LuuTepDinhKem(string nguon, string tienTo)
        {
            if (!File.Exists(nguon)) throw new LoiNghiepVu("Không tìm thấy tệp: " + nguon);
            string ext = Path.GetExtension(nguon).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png") throw new LoiNghiepVu("Ảnh phải có định dạng .jpg hoặc .png.");
            string ten = tienTo + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ext;
            File.Copy(nguon, Path.Combine(Db.ThuMucTep, ten), true);
            return ten;
        }

        // ---------------- UC06: đối soát ----------------

        /// <summary>
        /// Nhập file sao kê ngân hàng dạng CSV (UTF-8): MaGD,NgayGD,SoTien,NoiDung — dòng đầu là tiêu đề.
        /// Giao dịch trùng mã sẽ bỏ qua. Trả về số giao dịch mới.
        /// </summary>
        public static int NhapSaoKe(string duongDanCsv)
        {
            int dem = 0;
            var dong = File.ReadAllLines(duongDanCsv, Encoding.UTF8);
            using (var gd = Db.BatDauGiaoDich())
            {
                for (int i = 1; i < dong.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(dong[i])) continue;
                    var c = TachCsv(dong[i]);
                    if (c.Count < 4) throw new LoiNghiepVu("Dòng " + (i + 1) + " của file sao kê không đủ 4 cột.");
                    if (Db.DemSo("SELECT COUNT(*) FROM GiaoDichNganHang WHERE MaGD=@p0", c[0].Trim()) > 0) continue;
                    DateTime ngay;
                    if (!DateTime.TryParseExact(c[1].Trim(), new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "dd/MM/yyyy HH:mm", "dd/MM/yyyy" },
                                                CultureInfo.InvariantCulture, DateTimeStyles.None, out ngay))
                        throw new LoiNghiepVu("Dòng " + (i + 1) + ": ngày giao dịch không đúng định dạng.");
                    long tien;
                    if (!long.TryParse(c[2].Trim().Replace(".", "").Replace(",", ""), out tien) || tien <= 0)
                        throw new LoiNghiepVu("Dòng " + (i + 1) + ": số tiền không hợp lệ.");
                    Db.Them(new GiaoDichNganHang { MaGD = c[0].Trim(), NgayGD = ngay, SoTien = tien, NoiDung = c[3].Trim() });
                    dem++;
                }
                gd.XacNhan();
            }
            return dem;
        }

        private static List<string> TachCsv(string s)
        {
            var kq = new List<string>();
            var sb = new StringBuilder();
            bool trongNgoac = false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '"')
                {
                    if (trongNgoac && i + 1 < s.Length && s[i + 1] == '"') { sb.Append('"'); i++; }
                    else trongNgoac = !trongNgoac;
                }
                else if (ch == ',' && !trongNgoac) { kq.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            kq.Add(sb.ToString());
            return kq;
        }

        public static DataTable GiaoDichChuaKhop()
        {
            return Db.Bang("SELECT MaGD AS [Mã GD], NgayGD AS [Ngày GD], SoTien AS [Số tiền], NoiDung AS [Nội dung] FROM GiaoDichNganHang WHERE MaHoaDonKhop IS NULL ORDER BY NgayGD");
        }

        /// <summary>Bước 3: đối chiếu giao dịch ngân hàng theo nội dung VietQR (chứa mã phòng + kỳ).</summary>
        public static List<GoiYKhop> DoiChieuSaoKe()
        {
            var ds = new List<GoiYKhop>();
            var hoaDonMo = Db.DanhSach<HoaDon>("SELECT * FROM HoaDon WHERE TrangThaiTT<>@p0", HoaDon.DA_TT);
            foreach (var g in Db.DanhSach<GiaoDichNganHang>("SELECT * FROM GiaoDichNganHang WHERE MaHoaDonKhop IS NULL ORDER BY NgayGD"))
            {
                var y = new GoiYKhop { MaGD = g.MaGD, NgayGD = g.NgayGD, SoTien = g.SoTien, NoiDung = g.NoiDung };
                string nd = TienIch.ChuanHoaNoiDung(g.NoiDung);
                foreach (var h in hoaDonMo)
                {
                    if (nd.Contains(TienIch.ChuanHoaNoiDung(h.NoiDungCK)))
                    {
                        y.MaHoaDon = h.MaHoaDon;
                        y.ConNo = ConNo(h.MaHoaDon);
                        break;
                    }
                }
                if (y.MaHoaDon == null) y.KetLuan = "Không tìm thấy hóa đơn khớp nội dung";
                else if (y.SoTien == y.ConNo) y.KetLuan = "Khớp đủ số tiền";
                else if (y.SoTien < y.ConNo) y.KetLuan = "Chuyển thiếu " + TienIch.Tien(y.ConNo - y.SoTien);
                else y.KetLuan = "Chuyển dư " + TienIch.Tien(y.SoTien - y.ConNo);
                ds.Add(y);
            }
            return ds;
        }

        /// <summary>Bước 4–5 (và A4.1): ghi phiếu thanh toán, cập nhật trạng thái, gửi xác nhận/nhắc nợ cho khách.</summary>
        public static KetQuaGachNo XacNhanGachNo(string maHoaDon, long soTien, string phuongThuc, string maGD, string ghiChu)
        {
            var h = HoaDonService.LayHoaDon(maHoaDon);
            if (h == null) throw new LoiNghiepVu("Không tìm thấy hóa đơn.");
            if (h.TrangThaiTT == HoaDon.DA_TT) throw new LoiNghiepVu("Hóa đơn " + maHoaDon + " đã thanh toán đủ.");
            if (soTien <= 0) throw new LoiNghiepVu("Số tiền thực nhận phải lớn hơn 0.");
            if (!string.IsNullOrEmpty(maGD))
            {
                var g = Db.MotDong<GiaoDichNganHang>("SELECT * FROM GiaoDichNganHang WHERE MaGD=@p0", maGD);
                if (g != null && g.MaHoaDonKhop != null) throw new LoiNghiepVu("Giao dịch " + maGD + " đã được dùng để gạch nợ hóa đơn " + g.MaHoaDonKhop + ".");
            }

            var kq = new KetQuaGachNo();
            using (var gd = Db.BatDauGiaoDich())
            {
                kq.Phieu = GhiPhieu(h, soTien, phuongThuc, maGD, ghiChu);
                if (!string.IsNullOrEmpty(maGD))
                    Db.ThucThi("UPDATE GiaoDichNganHang SET MaHoaDonKhop=@p1 WHERE MaGD=@p0", maGD, maHoaDon);
                long daThu = DaThu(maHoaDon);
                kq.ConNo = Math.Max(0, h.TongTien - daThu);
                kq.TienThua = Math.Max(0, daThu - h.TongTien);
                kq.TrangThaiMoi = CapNhatTrangThai(h);

                var hd = HopDongService.LayHopDong(h.MaHopDong);
                if (kq.TrangThaiMoi == HoaDon.DA_TT)
                    ThongBaoService.Gui(hd.MaKhachThue, "Đã nhận " + TienIch.Tien(soTien) + " (" + phuongThuc + ") cho hóa đơn " + maHoaDon
                        + ". Hóa đơn đã thanh toán đủ. Biên nhận số " + kq.Phieu.MaTT + ".");
                else
                    ThongBaoService.Gui(hd.MaKhachThue, "NHẮC NỢ: đã nhận " + TienIch.Tien(soTien) + " cho hóa đơn " + maHoaDon
                        + ", còn thiếu " + TienIch.Tien(kq.ConNo) + ". Vui lòng thanh toán bổ sung với nội dung " + h.NoiDungCK + ".");
                gd.XacNhan();
            }
            return kq;
        }

        /// <summary>Ghi 1 phiếu thanh toán (dùng trong giao dịch đang mở; cũng dùng khi khấu trừ cọc lúc thanh lý).</summary>
        internal static PhieuThanhToan GhiPhieu(HoaDon h, long soTien, string phuongThuc, string maGD, string ghiChu)
        {
            var p = new PhieuThanhToan
            {
                MaTT = Db.MaMoi("PhieuThanhToan", "MaTT", "TT", 5),
                MaHoaDon = h.MaHoaDon,
                NgayTT = DongHo.Nay,
                SoTienThu = soTien,
                PhuongThuc = phuongThuc,
                MaGDNganHang = string.IsNullOrEmpty(maGD) ? null : maGD,
                GhiChu = ghiChu
            };
            Db.Them(p);
            return p;
        }

        internal static string CapNhatTrangThai(HoaDon h)
        {
            long daThu = DaThu(h.MaHoaDon);
            string tt = daThu >= h.TongTien ? HoaDon.DA_TT : (daThu > 0 ? HoaDon.MOT_PHAN : HoaDon.CHUA_TT);
            Db.ThucThi("UPDATE HoaDon SET TrangThaiTT=@p1 WHERE MaHoaDon=@p0", h.MaHoaDon, tt);
            if (tt != HoaDon.DA_TT && daThu > 0)
            {
                // QR cho phần còn thiếu
                string qr = HoaDonService.TaoMaVietQR(h.TongTien - daThu, h.NoiDungCK);
                if (qr != null) Db.ThucThi("UPDATE HoaDon SET MaVietQR=@p1 WHERE MaHoaDon=@p0", h.MaHoaDon, qr);
            }
            return tt;
        }

        public static DataTable PhieuThanhToanCuaHoaDon(string maHoaDon)
        {
            return Db.Bang("SELECT MaTT AS [Mã phiếu], NgayTT AS [Ngày], SoTienThu AS [Số tiền], PhuongThuc AS [Hình thức], MaGDNganHang AS [Mã GD ngân hàng], GhiChu AS [Ghi chú] FROM PhieuThanhToan WHERE MaHoaDon=@p0 ORDER BY NgayTT", maHoaDon);
        }

        /// <summary>xuatBienNhan(): biên nhận thanh toán điện tử.</summary>
        public static string BienNhan(string maTT)
        {
            var p = Db.MotDong<PhieuThanhToan>("SELECT * FROM PhieuThanhToan WHERE MaTT=@p0", maTT);
            if (p == null) return "";
            var h = HoaDonService.LayHoaDon(p.MaHoaDon);
            var hd = HopDongService.LayHopDong(h.MaHopDong);
            var kh = HopDongService.LayKhach(hd.MaKhachThue);
            var sb = new StringBuilder();
            sb.AppendLine("NHÀ TRỌ X – BIÊN NHẬN THANH TOÁN");
            sb.AppendLine("Số biên nhận: " + p.MaTT + "    Ngày: " + p.NgayTT.ToString("dd/MM/yyyy HH:mm"));
            sb.AppendLine("Khách thuê: " + kh.HoTen + "    Phòng: " + h.MaPhong);
            sb.AppendLine("Thanh toán cho hóa đơn: " + h.MaHoaDon + " (kỳ " + h.KyHoaDon + ")");
            sb.AppendLine("Số tiền: " + TienIch.Tien(p.SoTienThu) + "    Hình thức: " + p.PhuongThuc);
            if (!string.IsNullOrEmpty(p.MaGDNganHang)) sb.AppendLine("Mã giao dịch ngân hàng: " + p.MaGDNganHang);
            sb.AppendLine("Tổng hóa đơn: " + TienIch.Tien(h.TongTien) + "    Đã thu: " + TienIch.Tien(DaThu(h.MaHoaDon))
                          + "    Còn nợ: " + TienIch.Tien(ConNo(h.MaHoaDon)));
            sb.AppendLine("Trạng thái hóa đơn: " + h.TrangThaiTT);
            return sb.ToString();
        }
    }
}
