using System;
using System.Collections.Generic;
using System.Text;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    public class ThongTinThanhLy
    {
        public string MaHopDong;
        public DateTime NgayThanhLy;
        public int ChiSoDienCuoi, ChiSoNuocCuoi;
        /// <summary>Số ngày ở lẻ của tháng cuối chưa tính tiền phòng (Bảng 2.5 bước 3 "tiền phòng lẻ ngày nếu có").</summary>
        public int SoNgayOLe;
        public long ChiPhiKhauTruHuHong;
        public bool ViPhamBaoTruoc;
        public string LyDo;
        public string HienTrangPhong;
    }

    public class KetQuaTinhThanhLy
    {
        public BienBanThanhLy BienBan;
        public HoaDonNhap HoaDonKyCuoi;          // null nếu kỳ cuối không phát sinh khoản nào
        public List<HoaDon> HoaDonConNo = new List<HoaDon>();
        public Dictionary<string, long> NoLucTinh = new Dictionary<string, long>();
        public int DienCu, NuocCu;
    }

    /// <summary>UC09 – ThanhLyHopDong (Bảng 2.16).</summary>
    public static class ThanhLyService
    {
        /// <summary>Quy ước tính tiền lẻ ngày: 1 tháng = 30 ngày (báo cáo chưa quy định – xem README).</summary>
        public const int SO_NGAY_QUY_DOI = 30;

        /// <summary>Làm tròn khoản tiền lẻ ngày đến 1.000 đ (quy ước demo, xem README).</summary>
        private static long LamTron(double v) { return (long)Math.Round(v / 1000.0, MidpointRounding.AwayFromZero) * 1000; }

        /// <summary>Bước 3–5: tính thử, chưa lưu.</summary>
        public static KetQuaTinhThanhLy TinhThu(ThongTinThanhLy tt)
        {
            var hd = HopDongService.LayHopDong(tt.MaHopDong);
            if (hd == null || hd.TrangThaiHD != HopDongThue.HIEU_LUC) throw new LoiNghiepVu("Chọn một hợp đồng đang hiệu lực.");
            if (tt.SoNgayOLe < 0 || tt.SoNgayOLe > SO_NGAY_QUY_DOI) throw new LoiNghiepVu("Số ngày ở lẻ từ 0 đến " + SO_NGAY_QUY_DOI + ".");
            if (tt.ChiPhiKhauTruHuHong < 0) throw new LoiNghiepVu("Chi phí khấu trừ hư hỏng không hợp lệ.");

            var kq = new KetQuaTinhThanhLy();
            var cuoi = Db.MotDong<ChiSoDienNuoc>("SELECT * FROM ChiSoDienNuoc WHERE MaHopDong=@p0 ORDER BY KyGhiSo DESC LIMIT 1", hd.MaHopDong);
            kq.DienCu = cuoi != null ? cuoi.ChiSoDienMoi : hd.ChiSoDienDau;
            kq.NuocCu = cuoi != null ? cuoi.ChiSoNuocMoi : hd.ChiSoNuocDau;
            if (tt.ChiSoDienCuoi < kq.DienCu || tt.ChiSoNuocCuoi < kq.NuocCu)
                throw new LoiNghiepVu("Chỉ số cuối kỳ không được nhỏ hơn lần chốt gần nhất (điện " + kq.DienCu + ", nước " + kq.NuocCu + ").");

            // Công nợ tồn đọng
            long congNo = 0;
            foreach (var h in Db.DanhSach<HoaDon>("SELECT * FROM HoaDon WHERE MaHopDong=@p0 AND TrangThaiTT<>@p1 ORDER BY KyHoaDon", hd.MaHopDong, HoaDon.DA_TT))
            {
                long no = ThanhToanService.ConNo(h.MaHoaDon);
                if (no <= 0) continue;
                congNo += no;
                kq.HoaDonConNo.Add(h);
                kq.NoLucTinh[h.MaHoaDon] = no;
            }

            // Hóa đơn kỳ cuối: điện nước kỳ cuối + tiền phòng lẻ + dịch vụ theo tỷ lệ ngày + phụ phí bảo trì chưa tính + khấu trừ hư hỏng
            string ky = TienIch.Ky(tt.NgayThanhLy);
            var n = new HoaDonNhap { MaKhachThue = hd.MaKhachThue };
            var h2 = new HoaDon
            {
                MaHoaDon = "TL-" + hd.MaHopDong,
                MaHopDong = hd.MaHopDong,
                MaPhong = hd.MaPhong,
                KyHoaDon = ky,
                LoaiHD = HoaDon.LOAI_KY_CUOI,
                NgayLap = DongHo.Nay,
                HanThanhToan = tt.NgayThanhLy.Date,
                NoiDungCK = "NTX " + hd.MaPhong + " TL" + hd.MaHopDong,
                TrangThaiTT = HoaDon.CHUA_TT
            };
            n.HoaDon = h2;
            int stt = 0;
            Action<string, string, double, string, long, long> dong = (maDV, nd, sl, dvt, dg, thanhTien) =>
            {
                if (thanhTien == 0) return;
                n.ChiTiet.Add(new ChiTietHoaDon { MaHoaDon = h2.MaHoaDon, STT = ++stt, MaDV = maDV, NoiDung = nd, SoLuong = sl, DonViTinh = dvt, DonGia = dg, ThanhTien = thanhTien });
            };

            if (tt.SoNgayOLe > 0)
            {
                h2.TienPhong = LamTron((double)hd.GiaThueThoaThuan * tt.SoNgayOLe / SO_NGAY_QUY_DOI);
                dong(null, "Tiền phòng lẻ " + tt.SoNgayOLe + " ngày (giá tháng x " + tt.SoNgayOLe + "/" + SO_NGAY_QUY_DOI + ")", 1, "lần",
                     h2.TienPhong, h2.TienPhong);
                foreach (var dk in HopDongService.DichVuCuaHopDong(hd.MaHopDong))
                {
                    var dv = PhongService.LayDichVu(dk.MaDV);
                    long t = LamTron((double)dk.SoLuong * dk.DonGia * tt.SoNgayOLe / SO_NGAY_QUY_DOI);
                    h2.TienDichVu += t;
                    dong(dk.MaDV, dv.TenDV + " (" + dk.SoLuong + " " + dv.DonViTinh + " x " + tt.SoNgayOLe + "/" + SO_NGAY_QUY_DOI + ")", 1, "lần", t, t);
                }
            }
            int slDien = tt.ChiSoDienCuoi - kq.DienCu, slNuoc = tt.ChiSoNuocCuoi - kq.NuocCu;
            h2.TienDien = slDien * hd.DonGiaDien;
            dong(DichVu.DIEN, "Điện kỳ cuối (" + kq.DienCu + " → " + tt.ChiSoDienCuoi + ")", slDien, "kWh", hd.DonGiaDien, h2.TienDien);
            h2.TienNuoc = slNuoc * hd.DonGiaNuoc;
            dong(DichVu.NUOC, "Nước kỳ cuối (" + kq.NuocCu + " → " + tt.ChiSoNuocCuoi + ")", slNuoc, "m³", hd.DonGiaNuoc, h2.TienNuoc);
            foreach (var bt in HoaDonService.PhuPhiBaoTriChoCong(hd))
            {
                h2.PhuPhi += bt.ChiPhiSua;
                dong(null, "Phụ phí sửa chữa (" + bt.MaPhieuBT + "): " + bt.TieuDe, 1, "lần", bt.ChiPhiSua, bt.ChiPhiSua);
                n.MaPhieuBaoTriPhuPhi.Add(bt.MaPhieuBT);
            }
            if (tt.ChiPhiKhauTruHuHong > 0)
            {
                h2.PhuPhi += tt.ChiPhiKhauTruHuHong;
                dong(null, "Bồi thường hư hỏng tài sản khi trả phòng", 1, "lần", tt.ChiPhiKhauTruHuHong, tt.ChiPhiKhauTruHuHong);
            }
            h2.TinhTongTien();
            h2.MaVietQR = HoaDonService.TaoMaVietQR(h2.TongTien, h2.NoiDungCK);
            if (h2.TongTien > 0) kq.HoaDonKyCuoi = n;

            long chiPhiKyCuoi = h2.TongTien - tt.ChiPhiKhauTruHuHong;   // phần điện nước + tiền phòng lẻ + dịch vụ + phụ phí
            var bb = new BienBanThanhLy
            {
                MaHopDong = hd.MaHopDong,
                NgayThanhLy = tt.NgayThanhLy.Date,
                LyDo = tt.LyDo,
                ViPhamBaoTruoc = tt.ViPhamBaoTruoc,
                ChiSoDienCuoi = tt.ChiSoDienCuoi,
                ChiSoNuocCuoi = tt.ChiSoNuocCuoi,
                SoNgayOLe = tt.SoNgayOLe,
                ChiPhiKyCuoi = chiPhiKyCuoi,
                CongNoTonDong = congNo,
                ChiPhiKhauTru = tt.ChiPhiKhauTruHuHong,
                TienCoc = hd.TienCoc,
                HienTrangPhong = tt.HienTrangPhong
            };
            long tongPhaiTra = congNo + chiPhiKyCuoi + tt.ChiPhiKhauTruHuHong;
            if (tt.ViPhamBaoTruoc)
            {
                // A5.1: mất cọc, hoàn trả = 0, các khoản kỳ cuối (và nợ cũ) phải thu thêm
                bb.SoTienHoanCoc = 0;
                bb.SoTienThuThem = tongPhaiTra;
            }
            else
            {
                // Bước 5: Hoàn cọc = Tiền cọc − (Công nợ tồn đọng + Chi phí kỳ cuối + Khấu trừ hư hỏng); âm thì thu thêm (Bảng 2.5 A4)
                bb.SoTienHoanCoc = Math.Max(0, hd.TienCoc - tongPhaiTra);
                bb.SoTienThuThem = Math.Max(0, tongPhaiTra - hd.TienCoc);
            }
            kq.BienBan = bb;
            return kq;
        }

        /// <summary>Bước 6: lưu biên bản, khấu trừ cọc vào các hóa đơn, kết thúc hợp đồng, trả phòng về "Phòng trống".</summary>
        public static BienBanThanhLy XacNhan(ThongTinThanhLy tt)
        {
            var kq = TinhThu(tt);
            var hd = HopDongService.LayHopDong(tt.MaHopDong);
            string ky = TienIch.Ky(tt.NgayThanhLy);
            using (var gd = Db.BatDauGiaoDich())
            {
                Db.Them(new ChiSoDienNuoc
                {
                    MaChiSo = "CS-TL-" + hd.MaHopDong,
                    MaPhong = hd.MaPhong,
                    MaHopDong = hd.MaHopDong,
                    KyGhiSo = ky + "-TL",
                    NgayChot = tt.NgayThanhLy.Date,
                    ChiSoDienCu = kq.DienCu,
                    ChiSoDienMoi = tt.ChiSoDienCuoi,
                    ChiSoNuocCu = kq.NuocCu,
                    ChiSoNuocMoi = tt.ChiSoNuocCuoi
                });
                var canTru = new List<HoaDon>(kq.HoaDonConNo);
                if (kq.HoaDonKyCuoi != null)
                {
                    kq.HoaDonKyCuoi.HoaDon.MaChiSo = "CS-TL-" + hd.MaHopDong;
                    HoaDonService.LuuHoaDon(kq.HoaDonKyCuoi);
                    canTru.Add(kq.HoaDonKyCuoi.HoaDon);
                }

                if (!tt.ViPhamBaoTruoc)
                {
                    long conCoc = hd.TienCoc;
                    foreach (var h in canTru)
                    {
                        if (conCoc <= 0) break;
                        long no = ThanhToanService.ConNo(h.MaHoaDon);
                        long tru = Math.Min(no, conCoc);
                        if (tru <= 0) continue;
                        ThanhToanService.GhiPhieu(h, tru, PhieuThanhToan.KHAU_TRU_COC, null, "Khấu trừ khi thanh lý " + hd.MaHopDong);
                        ThanhToanService.CapNhatTrangThai(h);
                        conCoc -= tru;
                    }
                }

                kq.BienBan.MaBienBan = "BB-" + hd.MaHopDong;
                Db.Them(kq.BienBan);
                Db.ThucThi("UPDATE HopDongThue SET TrangThaiHD=@p1 WHERE MaHopDong=@p0", hd.MaHopDong, HopDongThue.DA_THANH_LY);
                Db.ThucThi("UPDATE PhongTro SET TrangThai=@p1 WHERE MaPhong=@p0", hd.MaPhong, PhongTro.TRONG);
                if (!string.IsNullOrEmpty(hd.MaPhieuCoc))
                    Db.ThucThi("UPDATE PhieuDatCoc SET TrangThaiCoc=@p1 WHERE MaPhieuCoc=@p0", hd.MaPhieuCoc,
                               tt.ViPhamBaoTruoc ? PhieuDatCoc.MAT_COC : PhieuDatCoc.DA_QUYET_TOAN);
                ThongBaoService.Gui(hd.MaKhachThue, "Hợp đồng " + hd.MaHopDong + " đã thanh lý ngày " + TienIch.Ngay(tt.NgayThanhLy)
                    + ". Hoàn cọc: " + TienIch.Tien(kq.BienBan.SoTienHoanCoc)
                    + (kq.BienBan.SoTienThuThem > 0 ? "; còn phải thanh toán thêm: " + TienIch.Tien(kq.BienBan.SoTienThuThem) : "") + ".");
                gd.XacNhan();
            }
            return kq.BienBan;
        }

        public static BienBanThanhLy LayBienBan(string maHopDong)
        {
            return Db.MotDong<BienBanThanhLy>("SELECT * FROM BienBanThanhLy WHERE MaHopDong=@p0", maHopDong);
        }

        public static string BanInBienBan(BienBanThanhLy bb, KetQuaTinhThanhLy chiTiet)
        {
            var hd = HopDongService.LayHopDong(bb.MaHopDong);
            var kh = HopDongService.LayKhach(hd.MaKhachThue);
            var sb = new StringBuilder();
            sb.AppendLine("BIÊN BẢN THANH LÝ HỢP ĐỒNG THUÊ PHÒNG " + (bb.MaBienBan ?? "(bản tính thử)"));
            sb.AppendLine("Hợp đồng: " + hd.MaHopDong + "   Phòng: " + hd.MaPhong + "   Khách thuê: " + kh.HoTen);
            sb.AppendLine("Ngày thanh lý: " + TienIch.Ngay(bb.NgayThanhLy) + "   Lý do: " + bb.LyDo);
            sb.AppendLine("Hiện trạng phòng: " + bb.HienTrangPhong);
            sb.AppendLine("Chỉ số cuối kỳ: điện " + bb.ChiSoDienCuoi + ", nước " + bb.ChiSoNuocCuoi);
            sb.AppendLine(new string('-', 64));
            if (chiTiet != null)
            {
                foreach (var h in chiTiet.HoaDonConNo)
                    sb.AppendLine("  Nợ hóa đơn " + h.MaHoaDon + ": " + TienIch.Tien(chiTiet.NoLucTinh[h.MaHoaDon]));
                if (chiTiet.HoaDonKyCuoi != null)
                    foreach (var ct in chiTiet.HoaDonKyCuoi.ChiTiet)
                        sb.AppendLine("  " + ct.NoiDung + ": " + TienIch.Tien(ct.ThanhTien));
                sb.AppendLine(new string('-', 64));
            }
            sb.AppendLine("Tiền đặt cọc ban đầu:        " + TienIch.Tien(bb.TienCoc));
            sb.AppendLine("Công nợ tồn đọng:            " + TienIch.Tien(bb.CongNoTonDong));
            sb.AppendLine("Chi phí kỳ cuối:             " + TienIch.Tien(bb.ChiPhiKyCuoi));
            sb.AppendLine("Khấu trừ hư hỏng tài sản:    " + TienIch.Tien(bb.ChiPhiKhauTru));
            if (bb.ViPhamBaoTruoc) sb.AppendLine("VI PHẠM THỜI HẠN BÁO TRƯỚC: khách mất toàn bộ tiền cọc.");
            sb.AppendLine("SỐ TIỀN HOÀN CỌC:            " + TienIch.Tien(bb.SoTienHoanCoc));
            sb.AppendLine("SỐ TIỀN KHÁCH PHẢI TRẢ THÊM: " + TienIch.Tien(bb.SoTienThuThem));
            sb.AppendLine();
            sb.AppendLine("        BÊN CHO THUÊ                         BÊN THUÊ");
            return sb.ToString();
        }
    }
}
