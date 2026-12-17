using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    public class HoaDonNhap
    {
        public HoaDon HoaDon;
        public List<ChiTietHoaDon> ChiTiet = new List<ChiTietHoaDon>();
        public List<string> MaPhieuBaoTriPhuPhi = new List<string>();
        public string MaKhachThue;
        public string TenKhach;
    }

    public class KetQuaLapNhap
    {
        public List<HoaDonNhap> DanhSach = new List<HoaDonNhap>();
        public List<string> PhongChuaChot = new List<string>();   // A2.1
        public List<string> PhongDaCoHoaDon = new List<string>();
    }

    /// <summary>UC04 – LapVaXuatHoaDonThang (Bảng 2.11), gồm UC con TaoMaVietQR; và TraCuuHoaDon.</summary>
    public static class HoaDonService
    {
        public static string MaHoaDonThang(string ky, string maPhong) { return "HD" + TienIch.KySo(ky) + "-" + maPhong; }

        /// <summary>Nội dung chuyển khoản chuẩn hóa theo ví dụ ở Bảng 2.11: "NTX P101 HD202611".</summary>
        public static string NoiDungCK(string ky, string maPhong) { return "NTX " + maPhong + " HD" + TienIch.KySo(ky); }

        /// <summary>Hạn thanh toán: ngày 05 của tháng kế tiếp (Bảng 2.3: thu tiền từ ngày 01 đến 05).</summary>
        public static DateTime HanThanhToan(string ky) { return TienIch.DauKy(ky).AddMonths(1).AddDays(4); }

        /// <summary>TaoMaVietQR (UC con, «include»).</summary>
        public static string TaoMaVietQR(long soTien, string noiDung)
        {
            var chu = TaiKhoanService.LayChuTro();
            if (chu == null || string.IsNullOrEmpty(chu.MaBIN) || string.IsNullOrEmpty(chu.SoTK)) return null;
            return VietQR.TaoChuoi(chu.MaBIN, chu.SoTK, soTien, noiDung);
        }

        private static void ThemDong(HoaDonNhap n, string maDV, string noiDung, double sl, string dvt, long donGia, long thanhTien)
        {
            n.ChiTiet.Add(new ChiTietHoaDon
            {
                MaHoaDon = n.HoaDon.MaHoaDon, STT = n.ChiTiet.Count + 1, MaDV = maDV, NoiDung = noiDung,
                SoLuong = sl, DonViTinh = dvt, DonGia = donGia, ThanhTien = thanhTien
            });
        }

        /// <summary>Phiếu bảo trì do khách thuê chịu phí, đã hoàn thành và chưa cộng vào hóa đơn nào (Bảng 2.15 A4.1).</summary>
        public static List<PhieuYeuCauBaoTri> PhuPhiBaoTriChoCong(HopDongThue hd)
        {
            return Db.DanhSach<PhieuYeuCauBaoTri>(
                @"SELECT * FROM PhieuYeuCauBaoTri WHERE MaPhong=@p0 AND MaKhachThue=@p1 AND TrangThaiXL=@p2
                  AND DoiTuongChiuPhi=@p3 AND ChiPhiSua>0 AND MaHoaDonPhuPhi IS NULL ORDER BY NgayHoanThanh",
                hd.MaPhong, hd.MaKhachThue, PhieuYeuCauBaoTri.HOAN_THANH, PhieuYeuCauBaoTri.KHACH_CHIU);
        }

        /// <summary>Tính một hóa đơn tháng từ hợp đồng + chỉ số đã chốt (bước 2–4).</summary>
        public static HoaDonNhap TinhHoaDonThang(HopDongThue hd, ChiSoDienNuoc cs, string ky)
        {
            var n = new HoaDonNhap();
            var kh = HopDongService.LayKhach(hd.MaKhachThue);
            n.MaKhachThue = hd.MaKhachThue;
            n.TenKhach = kh != null ? kh.HoTen : "";
            var h = new HoaDon
            {
                MaHoaDon = MaHoaDonThang(ky, hd.MaPhong),
                MaHopDong = hd.MaHopDong,
                MaPhong = hd.MaPhong,
                KyHoaDon = ky,
                LoaiHD = HoaDon.LOAI_THANG,
                NgayLap = DongHo.Nay,
                HanThanhToan = HanThanhToan(ky),
                NoiDungCK = NoiDungCK(ky, hd.MaPhong),
                TrangThaiTT = HoaDon.CHUA_TT,
                MaChiSo = cs.MaChiSo
            };
            n.HoaDon = h;

            h.TienPhong = hd.GiaThueThoaThuan;
            ThemDong(n, null, "Tiền phòng tháng " + TienIch.DauKy(ky).ToString("MM/yyyy"), 1, "tháng", hd.GiaThueThoaThuan, h.TienPhong);

            h.TienDien = cs.SanLuongDien * hd.DonGiaDien;
            ThemDong(n, DichVu.DIEN, "Điện (" + cs.ChiSoDienCu + " → " + cs.ChiSoDienMoi + ")", cs.SanLuongDien, "kWh", hd.DonGiaDien, h.TienDien);

            h.TienNuoc = cs.SanLuongNuoc * hd.DonGiaNuoc;
            ThemDong(n, DichVu.NUOC, "Nước (" + cs.ChiSoNuocCu + " → " + cs.ChiSoNuocMoi + ")", cs.SanLuongNuoc, "m³", hd.DonGiaNuoc, h.TienNuoc);

            foreach (var dk in HopDongService.DichVuCuaHopDong(hd.MaHopDong))
            {
                var dv = PhongService.LayDichVu(dk.MaDV);
                long tt = dk.SoLuong * dk.DonGia;
                h.TienDichVu += tt;
                ThemDong(n, dk.MaDV, dv.TenDV, dk.SoLuong, dv.DonViTinh, dk.DonGia, tt);
            }

            foreach (var bt in PhuPhiBaoTriChoCong(hd))
            {
                h.PhuPhi += bt.ChiPhiSua;
                ThemDong(n, null, "Phụ phí sửa chữa (" + bt.MaPhieuBT + "): " + bt.TieuDe, 1, "lần", bt.ChiPhiSua, bt.ChiPhiSua);
                n.MaPhieuBaoTriPhuPhi.Add(bt.MaPhieuBT);
            }

            h.TinhTongTien();
            h.MaVietQR = TaoMaVietQR(h.TongTien, h.NoiDungCK);
            return n;
        }

        /// <summary>Bước 1–4: lập danh sách dự thảo hóa đơn của kỳ. Có phòng chưa chốt thì trả về danh sách phòng đó (A2.1).</summary>
        public static KetQuaLapNhap LapDuThao(string ky)
        {
            var kq = new KetQuaLapNhap();
            foreach (var hd in ChiSoService.HopDongCanChot(ky))
            {
                if (Db.DemSo("SELECT COUNT(*) FROM HoaDon WHERE MaHopDong=@p0 AND KyHoaDon=@p1 AND LoaiHD=@p2", hd.MaHopDong, ky, HoaDon.LOAI_THANG) > 0)
                {
                    kq.PhongDaCoHoaDon.Add(hd.MaPhong);
                    continue;
                }
                var cs = ChiSoService.LayChiSo(hd.MaHopDong, ky);
                if (cs == null) { kq.PhongChuaChot.Add(hd.MaPhong); continue; }
                kq.DanhSach.Add(TinhHoaDonThang(hd, cs, ky));
            }
            if (kq.PhongChuaChot.Count > 0) kq.DanhSach.Clear();   // A2.1: chốt đủ rồi mới lập
            return kq;
        }

        /// <summary>Lưu một hóa đơn kèm chi tiết (dùng trong giao dịch đang mở).</summary>
        internal static void LuuHoaDon(HoaDonNhap n)
        {
            Db.Them(n.HoaDon);
            foreach (var ct in n.ChiTiet) Db.Them(ct);
            foreach (var ma in n.MaPhieuBaoTriPhuPhi)
                Db.ThucThi("UPDATE PhieuYeuCauBaoTri SET MaHoaDonPhuPhi=@p1 WHERE MaPhieuBT=@p0", ma, n.HoaDon.MaHoaDon);
        }

        /// <summary>Bước 5–6: phát hành – lưu với trạng thái "Chưa thanh toán" và gửi thông báo cho khách thuê.</summary>
        public static int PhatHanh(List<HoaDonNhap> ds)
        {
            int dem = 0;
            using (var gd = Db.BatDauGiaoDich())
            {
                foreach (var n in ds)
                {
                    if (Db.DemSo("SELECT COUNT(*) FROM HoaDon WHERE MaHoaDon=@p0", n.HoaDon.MaHoaDon) > 0) continue;
                    LuuHoaDon(n);
                    ThongBaoService.Gui(n.MaKhachThue, "Hóa đơn " + n.HoaDon.MaHoaDon + " kỳ " + n.HoaDon.KyHoaDon + ": "
                        + TienIch.Tien(n.HoaDon.TongTien) + ", hạn thanh toán " + TienIch.Ngay(n.HoaDon.HanThanhToan)
                        + ". Mở mục Hóa đơn và thanh toán để xem mã VietQR.");
                    dem++;
                }
                gd.XacNhan();
            }
            return dem;
        }

        /// <summary>A4.1: tạo lại mã QR khi lần trước lỗi hoặc sau khi chủ trọ đổi tài khoản nhận tiền.</summary>
        public static void TaoLaiQR(string maHoaDon)
        {
            var h = LayHoaDon(maHoaDon);
            if (h == null) return;
            long conNo = ThanhToanService.ConNo(maHoaDon);
            string qr = TaoMaVietQR(conNo > 0 ? conNo : h.TongTien, h.NoiDungCK);
            if (qr == null) throw new LoiNghiepVu("Chưa có thông tin tài khoản ngân hàng của chủ trọ (mục Danh mục, cài đặt).");
            Db.ThucThi("UPDATE HoaDon SET MaVietQR=@p1 WHERE MaHoaDon=@p0", maHoaDon, qr);
        }

        /// <summary>
        /// Bảng 2.3 A2 / Bảng 2.12 A4.1: khách khiếu nại số liệu → chủ trọ kiểm tra đồng hồ, sửa chỉ số và tính lại hóa đơn.
        /// Chỉ áp dụng khi hóa đơn chưa có khoản thu nào.
        /// </summary>
        public static void SuaChiSoVaTinhLai(string maHoaDon, int dienMoi, int nuocMoi)
        {
            var h = LayHoaDon(maHoaDon);
            if (h == null || h.LoaiHD != HoaDon.LOAI_THANG) throw new LoiNghiepVu("Chỉ điều chỉnh được hóa đơn tháng.");
            if (ThanhToanService.DaThu(maHoaDon) > 0) throw new LoiNghiepVu("Hóa đơn đã có khoản thu, không điều chỉnh được.");
            var cs = Db.MotDong<ChiSoDienNuoc>("SELECT * FROM ChiSoDienNuoc WHERE MaChiSo=@p0", h.MaChiSo);
            if (cs == null) throw new LoiNghiepVu("Không tìm thấy bản ghi chỉ số của hóa đơn.");
            if (Db.DemSo("SELECT COUNT(*) FROM ChiSoDienNuoc WHERE MaHopDong=@p0 AND KyGhiSo>@p1", cs.MaHopDong, cs.KyGhiSo) > 0)
                throw new LoiNghiepVu("Đã có chỉ số kỳ sau, không sửa được chỉ số kỳ này.");
            if (dienMoi < cs.ChiSoDienCu || nuocMoi < cs.ChiSoNuocCu)
                throw new LoiNghiepVu("Chỉ số mới không được nhỏ hơn chỉ số kỳ trước (điện " + cs.ChiSoDienCu + ", nước " + cs.ChiSoNuocCu + ").");

            var hd = HopDongService.LayHopDong(h.MaHopDong);
            using (var gd = Db.BatDauGiaoDich())
            {
                cs.ChiSoDienMoi = dienMoi;
                cs.ChiSoNuocMoi = nuocMoi;
                Db.CapNhat(cs, "MaChiSo");

                // Gỡ phụ phí đã gắn rồi tính lại toàn bộ
                Db.ThucThi("UPDATE PhieuYeuCauBaoTri SET MaHoaDonPhuPhi=NULL WHERE MaHoaDonPhuPhi=@p0", maHoaDon);
                var n = TinhHoaDonThang(hd, cs, h.KyHoaDon);
                n.HoaDon.NgayLap = h.NgayLap;
                n.HoaDon.HanThanhToan = h.HanThanhToan;
                Db.ThucThi("DELETE FROM ChiTietHoaDon WHERE MaHoaDon=@p0", maHoaDon);
                Db.CapNhat(n.HoaDon, "MaHoaDon");
                foreach (var ct in n.ChiTiet) Db.Them(ct);
                foreach (var ma in n.MaPhieuBaoTriPhuPhi)
                    Db.ThucThi("UPDATE PhieuYeuCauBaoTri SET MaHoaDonPhuPhi=@p1 WHERE MaPhieuBT=@p0", ma, maHoaDon);
                ThongBaoService.Gui(hd.MaKhachThue, "Hóa đơn " + maHoaDon + " đã được điều chỉnh theo khiếu nại: điện "
                    + cs.ChiSoDienCu + "→" + dienMoi + ", nước " + cs.ChiSoNuocCu + "→" + nuocMoi + ". Tổng mới: " + TienIch.Tien(n.HoaDon.TongTien) + ".");
                gd.XacNhan();
            }
        }

        // ------------------- TraCuuHoaDon -------------------

        public static HoaDon LayHoaDon(string maHoaDon)
        {
            return Db.MotDong<HoaDon>("SELECT * FROM HoaDon WHERE MaHoaDon=@p0", maHoaDon);
        }

        public static List<ChiTietHoaDon> ChiTiet(string maHoaDon)
        {
            return Db.DanhSach<ChiTietHoaDon>("SELECT * FROM ChiTietHoaDon WHERE MaHoaDon=@p0 ORDER BY STT", maHoaDon);
        }

        private const string CHON_HOA_DON = @"SELECT h.MaHoaDon AS [Mã hóa đơn], h.KyHoaDon AS [Kỳ], h.MaPhong AS [Phòng], k.HoTen AS [Khách thuê],
                       h.LoaiHD AS [Loại], h.TongTien AS [Tổng tiền],
                       IFNULL((SELECT SUM(SoTienThu) FROM PhieuThanhToan t WHERE t.MaHoaDon=h.MaHoaDon),0) AS [Đã thu],
                       h.TongTien - IFNULL((SELECT SUM(SoTienThu) FROM PhieuThanhToan t WHERE t.MaHoaDon=h.MaHoaDon),0) AS [Còn nợ],
                       h.HanThanhToan AS [Hạn TT], h.TrangThaiTT AS [Trạng thái], h.NoiDungCK AS [Nội dung CK],
                       h.KhieuNai AS [Khiếu nại]
                FROM HoaDon h JOIN HopDongThue d ON d.MaHopDong=h.MaHopDong JOIN KhachThue k ON k.MaKhachThue=d.MaKhachThue ";

        public static DataTable TraCuuHoaDon(string ky, string trangThai, string maKhach = null)
        {
            return Db.Bang(CHON_HOA_DON + @"WHERE (@p0 IS NULL OR h.KyHoaDon=@p0) AND (@p1 IS NULL OR h.TrangThaiTT=@p1)
                                            AND (@p2 IS NULL OR d.MaKhachThue=@p2)
                                            ORDER BY h.KyHoaDon DESC, h.MaPhong",
                string.IsNullOrEmpty(ky) ? null : ky, string.IsNullOrEmpty(trangThai) ? null : trangThai, maKhach);
        }

        /// <summary>Danh sách hóa đơn cần đối soát (Bảng 2.13 bước 2).</summary>
        public static DataTable HoaDonCanDoiSoat()
        {
            return Db.Bang(CHON_HOA_DON + "WHERE h.TrangThaiTT<>@p0 ORDER BY CASE h.TrangThaiTT WHEN @p1 THEN 0 ELSE 1 END, h.KyHoaDon, h.MaPhong",
                           HoaDon.DA_TT, HoaDon.CHO_DOI_SOAT);
        }

        public static List<string> DanhSachKy()
        {
            return Db.DanhSachChuoi("SELECT DISTINCT KyHoaDon FROM HoaDon ORDER BY KyHoaDon DESC");
        }

        /// <summary>Phiếu thông báo tiền phòng dạng văn bản để in/gửi.</summary>
        public static string BanInPhieuBao(string maHoaDon)
        {
            var h = LayHoaDon(maHoaDon);
            if (h == null) return "";
            var hd = HopDongService.LayHopDong(h.MaHopDong);
            var kh = HopDongService.LayKhach(hd.MaKhachThue);
            var chu = TaiKhoanService.LayChuTro();
            var sb = new StringBuilder();
            sb.AppendLine("NHÀ TRỌ X – PHIẾU THÔNG BÁO TIỀN PHÒNG");
            sb.AppendLine("Mã hóa đơn: " + h.MaHoaDon + "    Kỳ: " + h.KyHoaDon + "    Loại: " + h.LoaiHD);
            sb.AppendLine("Phòng: " + h.MaPhong + "    Khách thuê: " + kh.HoTen);
            sb.AppendLine("Ngày lập: " + TienIch.Ngay(h.NgayLap) + "    Hạn thanh toán: " + TienIch.Ngay(h.HanThanhToan));
            sb.AppendLine(new string('-', 72));
            foreach (var ct in ChiTiet(maHoaDon))
                sb.AppendLine(string.Format("{0,2}. {1,-40} {2,6} {3,-5} x {4,11} = {5,13}", ct.STT, ct.NoiDung,
                    ct.SoLuong, ct.DonViTinh, TienIch.So(ct.DonGia), TienIch.Tien(ct.ThanhTien)));
            sb.AppendLine(new string('-', 72));
            sb.AppendLine("TỔNG CỘNG: " + TienIch.Tien(h.TongTien));
            long daThu = ThanhToanService.DaThu(maHoaDon);
            if (daThu > 0) sb.AppendLine("Đã thu: " + TienIch.Tien(daThu) + "    Còn nợ: " + TienIch.Tien(h.TongTien - daThu));
            sb.AppendLine("Trạng thái: " + h.TrangThaiTT);
            sb.AppendLine();
            sb.AppendLine("Chuyển khoản: " + chu.NganHang + " – STK " + chu.SoTK + " – " + chu.HoTen);
            sb.AppendLine("Nội dung chuyển khoản: " + h.NoiDungCK);
            return sb.ToString();
        }
    }
}
