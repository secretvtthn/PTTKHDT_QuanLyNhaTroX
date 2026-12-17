using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    /// <summary>Dữ liệu nhập trên màn hình lập hợp đồng (Bảng 2.9, bước 3–4).</summary>
    public class ThongTinHopDongMoi
    {
        public string MaPhong;
        public string HoTen, CCCD, SDT, QueQuan, GioiTinh;
        public DateTime? NgaySinh;
        public DateTime NgayBatDau, NgayKetThuc;
        public long GiaThueThoaThuan;
        public long TienCoc;
        public int ChiSoDienDau, ChiSoNuocDau;
        public int SoXe;
        public bool DungWifi = true;
    }

    public class KetQuaLapHopDong
    {
        public HopDongThue HopDong;
        public string TenDangNhap;
        public string MatKhauTam;   // null nếu khách đã có tài khoản từ trước
    }

    /// <summary>UC02 – LapHopDongThuePhong (Bảng 2.9), gồm UC con GhiNhanDatCoc và TraCuuHopDong.</summary>
    public static class HopDongService
    {
        // ------------------- GhiNhanDatCoc -------------------

        /// <summary>Đặt cọc giữ phòng trước khi ký hợp đồng (Bảng 2.1 bước 3–4).</summary>
        public static PhieuDatCoc DatCocGiuPhong(string maPhong, string hoTen, string cccd, string sdt, long soTienCoc, DateTime? ngayNhanPhong)
        {
            var p = PhongService.LayPhong(maPhong);
            if (p == null) throw new LoiNghiepVu("Chưa chọn phòng.");
            if (p.TrangThai != PhongTro.TRONG) throw new LoiNghiepVu("Phòng " + maPhong + " đang ở trạng thái \"" + p.TrangThai + "\", chỉ đặt cọc được phòng trống.");
            if (string.IsNullOrWhiteSpace(hoTen) || !TienIch.CccdHopLe(cccd) || !TienIch.SdtHopLe(sdt))
                throw new LoiNghiepVu("Thông tin khách chưa hợp lệ: cần Họ tên, CCCD 12 chữ số và SĐT 10 chữ số (bắt đầu bằng 0).");
            if (soTienCoc <= 0) throw new LoiNghiepVu("Số tiền cọc phải lớn hơn 0.");

            using (var gd = Db.BatDauGiaoDich())
            {
                var kh = TimHoacTaoKhach(hoTen, cccd, sdt, null, null, null);
                var phieu = new PhieuDatCoc
                {
                    MaPhieuCoc = Db.MaMoi("PhieuDatCoc", "MaPhieuCoc", "PC"),
                    MaPhong = maPhong,
                    MaKhachThue = kh.MaKhachThue,
                    NgayDatCoc = DongHo.Nay,
                    SoTienCoc = soTienCoc,
                    NgayNhanPhong = ngayNhanPhong,
                    TrangThaiCoc = PhieuDatCoc.DANG_GIU
                };
                Db.Them(phieu);
                Db.ThucThi("UPDATE PhongTro SET TrangThai=@p1 WHERE MaPhong=@p0", maPhong, PhongTro.DA_DAT_COC);
                gd.XacNhan();
                return phieu;
            }
        }

        /// <summary>Bảng 2.1 dòng A3: khách không tiếp tục, hủy giữ phòng.</summary>
        public static void HuyDatCoc(string maPhieuCoc)
        {
            var phieu = Db.MotDong<PhieuDatCoc>("SELECT * FROM PhieuDatCoc WHERE MaPhieuCoc=@p0", maPhieuCoc);
            if (phieu == null || phieu.TrangThaiCoc != PhieuDatCoc.DANG_GIU) throw new LoiNghiepVu("Phiếu cọc không ở trạng thái đang giữ phòng.");
            using (var gd = Db.BatDauGiaoDich())
            {
                Db.ThucThi("UPDATE PhieuDatCoc SET TrangThaiCoc=@p1 WHERE MaPhieuCoc=@p0", maPhieuCoc, PhieuDatCoc.DA_HUY);
                Db.ThucThi("UPDATE PhongTro SET TrangThai=@p1 WHERE MaPhong=@p0", phieu.MaPhong, PhongTro.TRONG);
                gd.XacNhan();
            }
        }

        public static PhieuDatCoc PhieuCocDangGiu(string maPhong)
        {
            return Db.MotDong<PhieuDatCoc>("SELECT * FROM PhieuDatCoc WHERE MaPhong=@p0 AND TrangThaiCoc=@p1", maPhong, PhieuDatCoc.DANG_GIU);
        }

        public static DataTable DanhSachPhieuCoc()
        {
            return Db.Bang(@"SELECT c.MaPhieuCoc AS [Mã phiếu], c.MaPhong AS [Phòng], k.HoTen AS [Khách], k.SDT AS [SĐT],
                                    c.NgayDatCoc AS [Ngày cọc], c.SoTienCoc AS [Tiền cọc], c.NgayNhanPhong AS [Ngày nhận phòng], c.TrangThaiCoc AS [Trạng thái]
                             FROM PhieuDatCoc c JOIN KhachThue k ON k.MaKhachThue=c.MaKhachThue
                             ORDER BY c.NgayDatCoc DESC");
        }

        public static KhachThue LayKhach(string maKhach)
        {
            return Db.MotDong<KhachThue>("SELECT * FROM KhachThue WHERE MaKhachThue=@p0", maKhach);
        }

        private static KhachThue TimHoacTaoKhach(string hoTen, string cccd, string sdt, string queQuan, string gioiTinh, DateTime? ngaySinh)
        {
            var kh = Db.MotDong<KhachThue>("SELECT * FROM KhachThue WHERE CCCD=@p0", cccd);
            if (kh != null)
            {
                kh.HoTen = hoTen.Trim();
                kh.SDT = sdt;
                if (!string.IsNullOrWhiteSpace(queQuan)) kh.QueQuan = queQuan.Trim();
                if (!string.IsNullOrWhiteSpace(gioiTinh)) kh.GioiTinh = gioiTinh;
                if (ngaySinh.HasValue) kh.NgaySinh = ngaySinh;
                Db.CapNhat(kh, "MaKhachThue");
                return kh;
            }
            kh = new KhachThue
            {
                MaKhachThue = Db.MaMoi("KhachThue", "MaKhachThue", "KT"),
                HoTen = hoTen.Trim(),
                CCCD = cccd,
                SDT = sdt,
                QueQuan = string.IsNullOrWhiteSpace(queQuan) ? null : queQuan.Trim(),
                GioiTinh = gioiTinh,
                NgaySinh = ngaySinh
            };
            Db.Them(kh);
            return kh;
        }

        // ------------------- LapHopDongThuePhong -------------------

        /// <summary>Bước 2: các phòng "Phòng trống" hoặc "Đã đặt cọc".</summary>
        public static List<PhongTro> PhongCoTheLapHopDong()
        {
            return PhongService.PhongTheoTrangThai(PhongTro.TRONG, PhongTro.DA_DAT_COC);
        }

        /// <summary>Bước 5–6 (và dòng phụ A4.1, A5.1).</summary>
        public static KetQuaLapHopDong LapHopDong(ThongTinHopDongMoi tt)
        {
            var phong = PhongService.LayPhong(tt.MaPhong);
            if (phong == null) throw new LoiNghiepVu("Chưa chọn phòng.");
            if (phong.TrangThai != PhongTro.TRONG && phong.TrangThai != PhongTro.DA_DAT_COC)
                throw new LoiNghiepVu("Phòng " + tt.MaPhong + " đang \"" + phong.TrangThai + "\", không lập hợp đồng được.");

            // A5.1
            if (string.IsNullOrWhiteSpace(tt.HoTen) || !TienIch.CccdHopLe(tt.CCCD) || !TienIch.SdtHopLe(tt.SDT)
                || tt.NgayKetThuc.Date <= tt.NgayBatDau.Date || tt.GiaThueThoaThuan <= 0 || tt.TienCoc <= 0
                || tt.ChiSoDienDau < 0 || tt.ChiSoNuocDau < 0 || tt.SoXe < 0)
                throw new LoiNghiepVu("Thông tin hợp đồng chưa hợp lệ, vui lòng kiểm tra lại.\n" +
                    "- Họ tên, CCCD (12 chữ số), SĐT (10 chữ số) là bắt buộc\n- Ngày kết thúc phải sau ngày bắt đầu\n- Giá thuê, tiền cọc > 0; chỉ số đầu kỳ ≥ 0");

            var phieuCoc = PhieuCocDangGiu(tt.MaPhong);
            if (phieuCoc != null)
            {
                var khCoc = LayKhach(phieuCoc.MaKhachThue);
                if (khCoc != null && khCoc.CCCD != tt.CCCD)
                    throw new LoiNghiepVu("Phòng đang được giữ cho khách " + khCoc.HoTen + " (CCCD " + khCoc.CCCD + "). Hãy hủy phiếu cọc trước nếu đổi người thuê.");
            }

            var dien = PhongService.LayDichVu(DichVu.DIEN);
            var nuoc = PhongService.LayDichVu(DichVu.NUOC);
            var kq = new KetQuaLapHopDong();

            using (var gd = Db.BatDauGiaoDich())
            {
                var kh = TimHoacTaoKhach(tt.HoTen, tt.CCCD, tt.SDT, tt.QueQuan, tt.GioiTinh, tt.NgaySinh);

                // GhiNhanDatCoc: chưa có phiếu cọc thì lập phiếu ngay lúc ký
                if (phieuCoc == null)
                {
                    phieuCoc = new PhieuDatCoc
                    {
                        MaPhieuCoc = Db.MaMoi("PhieuDatCoc", "MaPhieuCoc", "PC"),
                        MaPhong = tt.MaPhong,
                        MaKhachThue = kh.MaKhachThue,
                        NgayDatCoc = DongHo.Nay,
                        SoTienCoc = tt.TienCoc,
                        NgayNhanPhong = tt.NgayBatDau.Date,
                        TrangThaiCoc = PhieuDatCoc.DA_CHUYEN_HD
                    };
                    Db.Them(phieuCoc);
                }
                else
                {
                    phieuCoc.SoTienCoc = tt.TienCoc;
                    phieuCoc.TrangThaiCoc = PhieuDatCoc.DA_CHUYEN_HD;
                    Db.CapNhat(phieuCoc, "MaPhieuCoc");
                }

                var hd = new HopDongThue
                {
                    MaHopDong = Db.MaMoi("HopDongThue", "MaHopDong", "HDT"),
                    MaPhong = tt.MaPhong,
                    MaKhachThue = kh.MaKhachThue,
                    MaPhieuCoc = phieuCoc.MaPhieuCoc,
                    NgayLap = DongHo.Nay,
                    NgayBatDau = tt.NgayBatDau.Date,
                    NgayKetThuc = tt.NgayKetThuc.Date,
                    GiaThueThoaThuan = tt.GiaThueThoaThuan,
                    TienCoc = tt.TienCoc,
                    DonGiaDien = dien.DonGia,
                    DonGiaNuoc = nuoc.DonGia,
                    ChiSoDienDau = tt.ChiSoDienDau,
                    ChiSoNuocDau = tt.ChiSoNuocDau,
                    TrangThaiHD = HopDongThue.HIEU_LUC
                };
                Db.Them(hd);

                foreach (var dv in PhongService.DanhSachDichVu())
                {
                    if (dv.TinhTheoChiSo) continue;
                    int sl = 1;
                    if (dv.MaDV == "XE") sl = tt.SoXe;
                    else if (dv.MaDV == "WIFI" && !tt.DungWifi) sl = 0;
                    if (sl <= 0) continue;
                    Db.Them(new DangKyDichVu { MaHopDong = hd.MaHopDong, MaDV = dv.MaDV, SoLuong = sl, DonGia = dv.DonGia });
                }

                Db.ThucThi("UPDATE PhongTro SET TrangThai=@p1 WHERE MaPhong=@p0", tt.MaPhong, PhongTro.DANG_THUE);

                // Cấp tài khoản tra cứu cho khách thuê (bước 6)
                if (string.IsNullOrEmpty(kh.TenDangNhap))
                {
                    string ten = kh.SDT;
                    if (Db.DemSo("SELECT COUNT(*) FROM KhachThue WHERE TenDangNhap=@p0", ten) > 0) ten = kh.SDT + "_" + kh.MaKhachThue;
                    kq.MatKhauTam = kh.CCCD.Substring(6);   // 6 số cuối CCCD, khách nên đổi sau khi đăng nhập
                    Db.ThucThi("UPDATE KhachThue SET TenDangNhap=@p1, MatKhauHash=@p2 WHERE MaKhachThue=@p0",
                               kh.MaKhachThue, ten, TienIch.BamMatKhau(kq.MatKhauTam));
                    kh.TenDangNhap = ten;
                }
                kq.TenDangNhap = kh.TenDangNhap;

                ThongBaoService.Gui(kh.MaKhachThue, "Hợp đồng " + hd.MaHopDong + " thuê phòng " + hd.MaPhong + " đã được lập, hiệu lực từ "
                    + TienIch.Ngay(hd.NgayBatDau) + " đến " + TienIch.Ngay(hd.NgayKetThuc) + ".");
                gd.XacNhan();
                kq.HopDong = hd;
            }
            return kq;
        }

        /// <summary>giaHanHopDong() – Bảng 2.18.</summary>
        public static void GiaHan(string maHopDong, DateTime ngayKetThucMoi)
        {
            var hd = LayHopDong(maHopDong);
            if (hd == null || hd.TrangThaiHD != HopDongThue.HIEU_LUC) throw new LoiNghiepVu("Chỉ gia hạn được hợp đồng đang hiệu lực.");
            if (ngayKetThucMoi.Date <= hd.NgayKetThuc.Date) throw new LoiNghiepVu("Ngày kết thúc mới phải sau ngày kết thúc hiện tại (" + TienIch.Ngay(hd.NgayKetThuc) + ").");
            Db.ThucThi("UPDATE HopDongThue SET NgayKetThuc=@p1 WHERE MaHopDong=@p0", maHopDong, ngayKetThucMoi.Date);
            ThongBaoService.Gui(hd.MaKhachThue, "Hợp đồng " + maHopDong + " được gia hạn đến " + TienIch.Ngay(ngayKetThucMoi) + ".");
        }

        // ------------------- TraCuuHopDong -------------------

        public static HopDongThue LayHopDong(string maHopDong)
        {
            return Db.MotDong<HopDongThue>("SELECT * FROM HopDongThue WHERE MaHopDong=@p0", maHopDong);
        }

        public static HopDongThue HopDongHieuLucCuaKhach(string maKhach)
        {
            return Db.MotDong<HopDongThue>("SELECT * FROM HopDongThue WHERE MaKhachThue=@p0 AND TrangThaiHD=@p1 ORDER BY NgayBatDau DESC",
                                           maKhach, HopDongThue.HIEU_LUC);
        }

        public static List<HopDongThue> HopDongHieuLuc()
        {
            return Db.DanhSach<HopDongThue>("SELECT * FROM HopDongThue WHERE TrangThaiHD=@p0 ORDER BY MaPhong", HopDongThue.HIEU_LUC);
        }

        public static DataTable TraCuuHopDong(string trangThai = null)
        {
            return Db.Bang(@"SELECT h.MaHopDong AS [Mã HĐ], h.MaPhong AS [Phòng], k.HoTen AS [Khách thuê], k.CCCD AS [CCCD], k.SDT AS [SĐT],
                                    h.NgayBatDau AS [Bắt đầu], h.NgayKetThuc AS [Kết thúc], h.GiaThueThoaThuan AS [Giá thuê],
                                    h.TienCoc AS [Tiền cọc], h.TrangThaiHD AS [Trạng thái]
                             FROM HopDongThue h JOIN KhachThue k ON k.MaKhachThue=h.MaKhachThue
                             WHERE (@p0 IS NULL OR h.TrangThaiHD=@p0)
                             ORDER BY h.TrangThaiHD DESC, h.MaPhong", string.IsNullOrEmpty(trangThai) ? null : trangThai);
        }

        public static List<DangKyDichVu> DichVuCuaHopDong(string maHopDong)
        {
            return Db.DanhSach<DangKyDichVu>("SELECT * FROM DangKyDichVu WHERE MaHopDong=@p0 ORDER BY MaDV", maHopDong);
        }

        /// <summary>Bản in hợp đồng dạng văn bản (bước 6 "xuất bản in Hợp đồng").</summary>
        public static string BanInHopDong(string maHopDong)
        {
            var hd = LayHopDong(maHopDong);
            if (hd == null) return "";
            var kh = LayKhach(hd.MaKhachThue);
            var p = PhongService.LayPhong(hd.MaPhong);
            var chu = TaiKhoanService.LayChuTro();
            var sb = new StringBuilder();
            sb.AppendLine("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM");
            sb.AppendLine("Độc lập - Tự do - Hạnh phúc");
            sb.AppendLine();
            sb.AppendLine("HỢP ĐỒNG THUÊ PHÒNG TRỌ  Số: " + hd.MaHopDong);
            sb.AppendLine("Ngày lập: " + TienIch.Ngay(hd.NgayLap));
            sb.AppendLine();
            sb.AppendLine("BÊN CHO THUÊ (Bên A): " + chu.HoTen + "   SĐT: " + chu.SDT);
            sb.AppendLine("BÊN THUÊ (Bên B): " + kh.HoTen);
            sb.AppendLine("  CCCD: " + kh.CCCD + "   SĐT: " + kh.SDT);
            sb.AppendLine("  Ngày sinh: " + (kh.NgaySinh.HasValue ? TienIch.Ngay(kh.NgaySinh.Value) : "") + "   Giới tính: " + kh.GioiTinh);
            sb.AppendLine("  Quê quán: " + kh.QueQuan);
            sb.AppendLine();
            sb.AppendLine("Điều 1. Bên A cho Bên B thuê phòng " + p.MaPhong + " (" + p.TenPhong + ", tầng " + p.Tang + ") tại Nhà trọ X.");
            sb.AppendLine("Điều 2. Thời hạn: từ " + TienIch.Ngay(hd.NgayBatDau) + " đến " + TienIch.Ngay(hd.NgayKetThuc) + ".");
            sb.AppendLine("Điều 3. Giá thuê: " + TienIch.Tien(hd.GiaThueThoaThuan) + "/tháng. Tiền đặt cọc: " + TienIch.Tien(hd.TienCoc) + ".");
            sb.AppendLine("        Điện: " + TienIch.Tien(hd.DonGiaDien) + "/kWh. Nước: " + TienIch.Tien(hd.DonGiaNuoc) + "/m³.");
            foreach (var dk in DichVuCuaHopDong(hd.MaHopDong))
            {
                var dv = PhongService.LayDichVu(dk.MaDV);
                sb.AppendLine("        " + dv.TenDV + ": " + dk.SoLuong + " " + dv.DonViTinh + " x " + TienIch.Tien(dk.DonGia));
            }
            sb.AppendLine("Điều 4. Chỉ số bàn giao: điện " + hd.ChiSoDienDau + " kWh, nước " + hd.ChiSoNuocDau + " m³.");
            sb.AppendLine("Điều 5. Chốt điện nước ngày 25–28 hằng tháng; thanh toán từ ngày 01 đến ngày 05 tháng sau.");
            sb.AppendLine("Điều 6. Bên B báo trước tối thiểu 30 ngày khi trả phòng; trả phòng không báo trước đúng hạn thì mất toàn bộ tiền cọc.");
            sb.AppendLine();
            sb.AppendLine("        ĐẠI DIỆN BÊN A                          ĐẠI DIỆN BÊN B");
            return sb.ToString();
        }
    }
}
