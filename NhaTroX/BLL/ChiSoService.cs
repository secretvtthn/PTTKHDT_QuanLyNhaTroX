using System;
using System.Collections.Generic;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    /// <summary>Một dòng trên bảng nhập chỉ số (Bảng 2.10 bước 2–4).</summary>
    public class DongNhapChiSo
    {
        public string MaHopDong { get; set; }
        public string MaPhong { get; set; }
        public string KhachThue { get; set; }
        public int DienCu { get; set; }
        public int? DienMoi { get; set; }
        public int NuocCu { get; set; }
        public int? NuocMoi { get; set; }
        public string GhiChu { get; set; }
        public bool DaLapHoaDon { get; set; }

        public int? SanLuongDien { get { return DienMoi.HasValue ? DienMoi - DienCu : null; } }
        public int? SanLuongNuoc { get { return NuocMoi.HasValue ? NuocMoi - NuocCu : null; } }
    }

    public class KetQuaKiemTraChiSo
    {
        public List<string> Loi = new List<string>();       // A4.1: chặn lưu
        public List<string> CanhBao = new List<string>();   // A4.2: hỏi lại trước khi lưu
    }

    /// <summary>UC03 – GhiNhanChiSoDienNuoc (Bảng 2.10).</summary>
    public static class ChiSoService
    {
        /// <summary>Ngưỡng A4.2: sản lượng vượt quá 300% mức trung bình 3 tháng trước.</summary>
        public const double NGUONG_DOT_BIEN = 3.0;

        /// <summary>Hợp đồng đang hiệu lực và đã bắt đầu trước khi kỳ kết thúc.</summary>
        public static List<HopDongThue> HopDongCanChot(string ky)
        {
            return Db.DanhSach<HopDongThue>(
                "SELECT * FROM HopDongThue WHERE TrangThaiHD=@p0 AND NgayBatDau<=@p1 ORDER BY MaPhong",
                HopDongThue.HIEU_LUC, TienIch.CuoiKy(ky).AddDays(1).AddSeconds(-1));
        }

        /// <summary>Chỉ số "cũ" của kỳ = chỉ số mới của lần chốt gần nhất trước kỳ; chưa có thì lấy chỉ số bàn giao.</summary>
        public static void ChiSoCu(HopDongThue hd, string ky, out int dienCu, out int nuocCu)
        {
            var truoc = Db.MotDong<ChiSoDienNuoc>(
                "SELECT * FROM ChiSoDienNuoc WHERE MaHopDong=@p0 AND KyGhiSo<@p1 ORDER BY KyGhiSo DESC LIMIT 1", hd.MaHopDong, ky);
            dienCu = truoc != null ? truoc.ChiSoDienMoi : hd.ChiSoDienDau;
            nuocCu = truoc != null ? truoc.ChiSoNuocMoi : hd.ChiSoNuocDau;
        }

        public static ChiSoDienNuoc LayChiSo(string maHopDong, string ky)
        {
            return Db.MotDong<ChiSoDienNuoc>("SELECT * FROM ChiSoDienNuoc WHERE MaHopDong=@p0 AND KyGhiSo=@p1", maHopDong, ky);
        }

        /// <summary>Bước 2: danh sách phòng cần chốt cùng chỉ số cũ (và chỉ số đã nhập nếu có).</summary>
        public static List<DongNhapChiSo> BangNhap(string ky)
        {
            var ds = new List<DongNhapChiSo>();
            foreach (var hd in HopDongCanChot(ky))
            {
                var d = new DongNhapChiSo { MaHopDong = hd.MaHopDong, MaPhong = hd.MaPhong };
                var kh = HopDongService.LayKhach(hd.MaKhachThue);
                d.KhachThue = kh != null ? kh.HoTen : "";
                var daCo = LayChiSo(hd.MaHopDong, ky);
                if (daCo != null)
                {
                    d.DienCu = daCo.ChiSoDienCu; d.NuocCu = daCo.ChiSoNuocCu;
                    d.DienMoi = daCo.ChiSoDienMoi; d.NuocMoi = daCo.ChiSoNuocMoi;
                    d.GhiChu = "Đã chốt " + TienIch.Ngay(daCo.NgayChot);
                }
                else
                {
                    int dc, nc;
                    ChiSoCu(hd, ky, out dc, out nc);
                    d.DienCu = dc; d.NuocCu = nc;
                    d.GhiChu = "Chưa chốt";
                }
                d.DaLapHoaDon = Db.DemSo("SELECT COUNT(*) FROM HoaDon WHERE MaHopDong=@p0 AND KyHoaDon=@p1 AND LoaiHD=@p2",
                                         hd.MaHopDong, ky, HoaDon.LOAI_THANG) > 0;
                if (d.DaLapHoaDon) d.GhiChu = "Đã lập hóa đơn – khóa";
                else if (Db.DemSo("SELECT COUNT(*) FROM ChiSoDienNuoc WHERE MaHopDong=@p0 AND KyGhiSo>@p1", hd.MaHopDong, ky) > 0)
                {
                    d.DaLapHoaDon = true;   // đã có kỳ sau nên không sửa kỳ này nữa
                    d.GhiChu = "Đã có kỳ sau – khóa";
                }
                ds.Add(d);
            }
            return ds;
        }

        /// <summary>Trung bình sản lượng tối đa 3 kỳ liền trước (dùng cho A4.2). Trả về null nếu chưa có lịch sử.</summary>
        public static void TrungBinh3Ky(string maHopDong, string ky, out double? tbDien, out double? tbNuoc)
        {
            var ls = Db.DanhSach<ChiSoDienNuoc>(
                "SELECT * FROM ChiSoDienNuoc WHERE MaHopDong=@p0 AND KyGhiSo<@p1 ORDER BY KyGhiSo DESC LIMIT 3", maHopDong, ky);
            tbDien = null; tbNuoc = null;
            if (ls.Count == 0) return;
            double d = 0, n = 0;
            foreach (var c in ls) { d += c.SanLuongDien; n += c.SanLuongNuoc; }
            tbDien = d / ls.Count;
            tbNuoc = n / ls.Count;
        }

        /// <summary>Bước 4: kiểm tra từng dòng. Lỗi = A4.1, cảnh báo = A4.2.</summary>
        public static KetQuaKiemTraChiSo KiemTra(string ky, List<DongNhapChiSo> ds)
        {
            var kq = new KetQuaKiemTraChiSo();
            foreach (var d in ds)
            {
                if (d.DaLapHoaDon || !d.DienMoi.HasValue && !d.NuocMoi.HasValue) continue;
                if (!d.DienMoi.HasValue || !d.NuocMoi.HasValue)
                {
                    kq.Loi.Add(d.MaPhong + ": cần nhập đủ cả chỉ số điện mới và nước mới.");
                    continue;
                }
                if (d.DienMoi < d.DienCu) kq.Loi.Add(d.MaPhong + ": Chỉ số điện mới (" + d.DienMoi + ") không được nhỏ hơn chỉ số kỳ trước (" + d.DienCu + ").");
                if (d.NuocMoi < d.NuocCu) kq.Loi.Add(d.MaPhong + ": Chỉ số nước mới (" + d.NuocMoi + ") không được nhỏ hơn chỉ số kỳ trước (" + d.NuocCu + ").");
                if (d.DienMoi < d.DienCu || d.NuocMoi < d.NuocCu) continue;

                double? tbD, tbN;
                TrungBinh3Ky(d.MaHopDong, ky, out tbD, out tbN);
                if (tbD.HasValue && tbD.Value > 0 && d.SanLuongDien.Value > NGUONG_DOT_BIEN * tbD.Value)
                    kq.CanhBao.Add(d.MaPhong + ": điện " + d.SanLuongDien + " kWh, trung bình 3 tháng trước " + Math.Round(tbD.Value, 1) + " kWh");
                if (tbN.HasValue && tbN.Value > 0 && d.SanLuongNuoc.Value > NGUONG_DOT_BIEN * tbN.Value)
                    kq.CanhBao.Add(d.MaPhong + ": nước " + d.SanLuongNuoc + " m³, trung bình 3 tháng trước " + Math.Round(tbN.Value, 1) + " m³");
            }
            return kq;
        }

        /// <summary>Bước 5–6: lưu các dòng đã nhập. Trả về số dòng đã lưu.</summary>
        public static int Luu(string ky, List<DongNhapChiSo> ds)
        {
            var kt = KiemTra(ky, ds);
            if (kt.Loi.Count > 0) throw new LoiNghiepVu(string.Join("\n", kt.Loi));
            int dem = 0;
            using (var gd = Db.BatDauGiaoDich())
            {
                foreach (var d in ds)
                {
                    if (d.DaLapHoaDon || !d.DienMoi.HasValue || !d.NuocMoi.HasValue) continue;
                    var daCo = LayChiSo(d.MaHopDong, ky);
                    if (daCo != null)
                    {
                        daCo.ChiSoDienMoi = d.DienMoi.Value;
                        daCo.ChiSoNuocMoi = d.NuocMoi.Value;
                        daCo.NgayChot = DongHo.Nay;
                        Db.CapNhat(daCo, "MaChiSo");
                    }
                    else
                    {
                        Db.Them(new ChiSoDienNuoc
                        {
                            MaChiSo = "CS" + TienIch.KySo(ky) + "-" + d.MaPhong + "-" + d.MaHopDong,
                            MaPhong = d.MaPhong,
                            MaHopDong = d.MaHopDong,
                            KyGhiSo = ky,
                            NgayChot = DongHo.Nay,
                            ChiSoDienCu = d.DienCu,
                            ChiSoDienMoi = d.DienMoi.Value,
                            ChiSoNuocCu = d.NuocCu,
                            ChiSoNuocMoi = d.NuocMoi.Value
                        });
                    }
                    dem++;
                }
                gd.XacNhan();
            }
            return dem;
        }
    }
}
