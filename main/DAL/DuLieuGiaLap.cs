using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using NhaTroX.BLL;
using NhaTroX.Models;

namespace NhaTroX.DAL
{
    /// <summary>
    /// DỮ LIỆU GIẢ LẬP để chạy demo. Báo cáo Chương 1–2 không có số phòng, giá thuê, đơn giá điện nước, phí dịch vụ
    /// hay thông tin khách thuê, nên toàn bộ con số dưới đây do nhóm tự đặt để minh họa, KHÔNG phải số liệu khảo sát.
    /// Phần lấy từ báo cáo là quy tắc nghiệp vụ (ngày chốt 25–28, thu tiền 01–05, cọc ≈ 1 tháng tiền phòng,
    /// nội dung CK "NTX P101 HD202611", các trạng thái...) và tên 3 loại phòng ví dụ ở Bảng 2.18.
    ///
    /// Dữ liệu được tạo bằng chính các hàm nghiệp vụ (lập hợp đồng, chốt chỉ số, phát hành hóa đơn, gạch nợ, thanh lý)
    /// với đồng hồ đặt lùi về từng ngày từ 01/08/2026 đến 15/12/2026, nên các số tiền luôn khớp với cách app tính.
    /// </summary>
    internal static class DuLieuGiaLap
    {
        private class Mau
        {
            public string Phong, HoTen, GioiTinh, QueQuan;
            public int SoXe;
            public DateTime BatDau;
            public int DienDau, NuocDau;
            public int[] Dien, Nuoc;   // sản lượng theo kỳ, bắt đầu từ kỳ đầu tiên của hợp đồng
        }

        private static readonly string[] KY = { "2026-08", "2026-09", "2026-10", "2026-11" };

        public static void Nap()
        {
            try
            {
                NapThat();
            }
            finally
            {
                DongHo.DatCoDinh(null);
            }
        }

        private static DateTime N(int thang, int ngay, int gio = 9) { return new DateTime(2026, thang, ngay, gio, 0, 0); }

        private static void NapThat()
        {
            // ---------- Danh mục ----------
            Db.Them(new ChuTro
            {
                MaChuTro = "CT01", HoTen = "Chủ nhà trọ X (giả lập)", SDT = "0900000000",
                NganHang = "Vietcombank", MaBIN = "970436", SoTK = "0000000000",
                TenDangNhap = "chutro", MatKhauHash = TienIch.BamMatKhau("123456")
            });

            Db.Them(new LoaiPhong { MaLoaiPhong = "LP01", TenLoai = "Phòng đơn", DonGiaCoBan = 2500000, DienTich = 16, MoTa = "Không gác, quạt trần" });
            Db.Them(new LoaiPhong { MaLoaiPhong = "LP02", TenLoai = "Phòng có gác", DonGiaCoBan = 3000000, DienTich = 20, MoTa = "Gác lửng" });
            Db.Them(new LoaiPhong { MaLoaiPhong = "LP03", TenLoai = "Phòng máy lạnh", DonGiaCoBan = 3500000, DienTich = 22, MoTa = "Có gác, máy lạnh" });

            var loai = new Dictionary<string, string>
            {
                {"P101","LP01"},{"P102","LP01"},{"P103","LP02"},{"P104","LP02"},
                {"P201","LP02"},{"P202","LP02"},{"P203","LP03"},{"P204","LP03"},
                {"P301","LP01"},{"P302","LP02"},{"P303","LP03"},{"P304","LP03"}
            };
            var gia = new Dictionary<string, long> { { "LP01", 2500000 }, { "LP02", 3000000 }, { "LP03", 3500000 } };
            foreach (var kv in loai)
                Db.Them(new PhongTro
                {
                    MaPhong = kv.Key, TenPhong = "Phòng " + kv.Key.Substring(1), Tang = kv.Key[1] - '0',
                    MaLoaiPhong = kv.Value, GiaThueHienTai = gia[kv.Value], TrangThai = PhongTro.TRONG
                });

            Db.Them(new DichVu { MaDV = DichVu.DIEN, TenDV = "Tiền điện", DonViTinh = "kWh", DonGia = 3500, TinhTheoChiSo = true });
            Db.Them(new DichVu { MaDV = DichVu.NUOC, TenDV = "Tiền nước", DonViTinh = "m³", DonGia = 20000, TinhTheoChiSo = true });
            Db.Them(new DichVu { MaDV = "WIFI", TenDV = "Internet/Wifi", DonViTinh = "phòng/tháng", DonGia = 100000 });
            Db.Them(new DichVu { MaDV = "RAC", TenDV = "Phí rác", DonViTinh = "phòng/tháng", DonGia = 30000 });
            Db.Them(new DichVu { MaDV = "XE", TenDV = "Giữ xe", DonViTinh = "xe/tháng", DonGia = 100000 });

            // ---------- Khách thuê và hợp đồng (giả lập) ----------
            var mau = new List<Mau>
            {
                new Mau{Phong="P101",HoTen="Nguyễn Văn An",GioiTinh="Nam",QueQuan="Long An",SoXe=1,BatDau=N(8,1),DienDau=1200,NuocDau=300,Dien=new[]{95,102,98,110},Nuoc=new[]{4,5,4,5}},
                new Mau{Phong="P102",HoTen="Trần Thị Bình",GioiTinh="Nữ",QueQuan="Tiền Giang",SoXe=1,BatDau=N(8,1),DienDau=2350,NuocDau=410,Dien=new[]{80,85,90,88},Nuoc=new[]{3,4,3,4}},
                new Mau{Phong="P103",HoTen="Lê Hoàng Cường",GioiTinh="Nam",QueQuan="Bến Tre",SoXe=2,BatDau=N(8,1),DienDau=3100,NuocDau=520,Dien=new[]{120,130,125,140},Nuoc=new[]{6,6,7,6}},
                new Mau{Phong="P201",HoTen="Phạm Thị Dung",GioiTinh="Nữ",QueQuan="Đồng Nai",SoXe=1,BatDau=N(8,1),DienDau=1800,NuocDau=260,Dien=new[]{110,105,115,120},Nuoc=new[]{5,5,6,5}},
                new Mau{Phong="P202",HoTen="Hoàng Minh Đức",GioiTinh="Nam",QueQuan="Bình Dương",SoXe=1,BatDau=N(8,1),DienDau=2650,NuocDau=330,Dien=new[]{100,98,104,96},Nuoc=new[]{4,4,5,4}},
                new Mau{Phong="P203",HoTen="Võ Thị Hà",GioiTinh="Nữ",QueQuan="Tây Ninh",SoXe=2,BatDau=N(8,1),DienDau=4200,NuocDau=610,Dien=new[]{160,175,180,170},Nuoc=new[]{7,8,7,8}},
                new Mau{Phong="P204",HoTen="Đặng Quốc Huy",GioiTinh="Nam",QueQuan="Cần Thơ",SoXe=1,BatDau=N(8,1),DienDau=3900,NuocDau=580,Dien=new[]{150,165,170,160},Nuoc=new[]{6,7,7,7}},
                new Mau{Phong="P303",HoTen="Mai Văn Phúc",GioiTinh="Nam",QueQuan="Vĩnh Long",SoXe=1,BatDau=N(8,1),DienDau=2800,NuocDau=350,Dien=new[]{130,128,135},Nuoc=new[]{6,6,6}},
                new Mau{Phong="P302",HoTen="Bùi Thị Lan",GioiTinh="Nữ",QueQuan="An Giang",SoXe=1,BatDau=N(10,1),DienDau=2100,NuocDau=300,Dien=new[]{105,112},Nuoc=new[]{5,11}},
                new Mau{Phong="P301",HoTen="Đỗ Văn Nam",GioiTinh="Nam",QueQuan="Đồng Tháp",SoXe=0,BatDau=N(11,1),DienDau=1500,NuocDau=220,Dien=new[]{90},Nuoc=new[]{4}},
            };

            var maHopDong = new Dictionary<string, string>();
            var maKhach = new Dictionary<string, string>();
            int stt = 0;
            foreach (var m in mau)
            {
                stt++;
                DongHo.DatCoDinh(m.BatDau.AddDays(-1));
                var kq = HopDongService.LapHopDong(new ThongTinHopDongMoi
                {
                    MaPhong = m.Phong, HoTen = m.HoTen, GioiTinh = m.GioiTinh, QueQuan = m.QueQuan,
                    CCCD = "0000000000" + stt.ToString("00"), SDT = "09000000" + stt.ToString("00"),
                    NgaySinh = new DateTime(2000 + stt % 6, stt, 10),
                    NgayBatDau = m.BatDau, NgayKetThuc = m.BatDau.AddYears(1).AddDays(-1),
                    GiaThueThoaThuan = gia[loai[m.Phong]], TienCoc = gia[loai[m.Phong]],   // cọc = 1 tháng tiền phòng (Bảng 2.1)
                    ChiSoDienDau = m.DienDau, ChiSoNuocDau = m.NuocDau, SoXe = m.SoXe, DungWifi = true
                });
                maHopDong[m.Phong] = kq.HopDong.MaHopDong;
                maKhach[m.Phong] = kq.HopDong.MaKhachThue;
                // Mật khẩu demo chung cho khách giả lập: 123456 (khách lập hợp đồng mới trong app dùng 6 số cuối CCCD)
                Db.ThucThi("UPDATE KhachThue SET MatKhauHash=@p1 WHERE MaKhachThue=@p0", kq.HopDong.MaKhachThue, TienIch.BamMatKhau("123456"));
            }

            // ---------- Chốt chỉ số, phát hành hóa đơn, thu tiền từng kỳ ----------
            int thuTuGD = 0;
            foreach (string ky in KY)
            {
                int thang = int.Parse(ky.Substring(5));

                if (ky == "2026-11")
                {
                    // 12/11: P301 báo cháy bóng đèn – chủ trọ tự thay, chủ trọ chịu phí
                    DongHo.DatCoDinh(N(11, 12, 20));
                    var bt = BaoTriService.GuiYeuCau(maKhach["P301"], "Cháy bóng đèn nhà tắm", "Bóng đèn nhà tắm bị cháy, không bật được.", PhieuYeuCauBaoTri.BINH_THUONG, AnhMinhHoa());
                    DongHo.DatCoDinh(N(11, 13, 8));
                    BaoTriService.TiepNhan(bt.MaPhieuBT, "Chiều 13/11");
                    DongHo.DatCoDinh(N(11, 13, 17));
                    BaoTriService.HoanTat(bt.MaPhieuBT, 45000, PhieuYeuCauBaoTri.CHU_TRO_CHIU, "Chủ trọ tự sửa");

                    // 15/11: P303 trả phòng, thanh lý hợp đồng (đã báo trước đủ 30 ngày), ở lẻ 15 ngày tháng 11
                    DongHo.DatCoDinh(N(11, 15, 10));
                    ThanhLyService.XacNhan(new ThongTinThanhLy
                    {
                        MaHopDong = maHopDong["P303"], NgayThanhLy = N(11, 15), ChiSoDienCuoi = 2800 + 130 + 128 + 135 + 62,
                        ChiSoNuocCuoi = 350 + 18 + 3, SoNgayOLe = 15, ChiPhiKhauTruHuHong = 0, ViPhamBaoTruoc = false,
                        LyDo = "Khách chuyển chỗ làm, đã báo trước 30 ngày", HienTrangPhong = "Phòng sạch, thiết bị đầy đủ"
                    });
                }

                // Chốt chỉ số ngày 27 (trong khoảng 25–28 theo Bảng 2.2)
                DongHo.DatCoDinh(N(thang, 27, 18));
                var bang = ChiSoService.BangNhap(ky);
                foreach (var d in bang)
                {
                    var m = mau.Find(x => x.Phong == d.MaPhong);
                    int idx = SoKyTuBatDau(m.BatDau, ky);
                    d.DienMoi = d.DienCu + m.Dien[idx];
                    d.NuocMoi = d.NuocCu + m.Nuoc[idx];
                }
                ChiSoService.Luu(ky, bang);

                // Phát hành hóa đơn ngày 28
                DongHo.DatCoDinh(N(thang, 28, 9));
                var duThao = HoaDonService.LapDuThao(ky);
                HoaDonService.PhatHanh(duThao.DanhSach);

                // Thu tiền ngày 01–05 tháng sau, chuyển khoản qua mã QR
                int thangSau = thang + 1;
                foreach (var n in duThao.DanhSach)
                {
                    string phong = n.HoaDon.MaPhong;
                    long soTien = n.HoaDon.TongTien;
                    if (ky == "2026-11")
                    {
                        if (phong == "P204" || phong == "P302") continue;   // chưa đối soát / chưa trả
                        if (phong == "P203") soTien = 2000000;              // chuyển thiếu
                    }
                    thuTuGD++;
                    int ngay = 1 + thuTuGD % 5;
                    DongHo.DatCoDinh(N(thangSau, ngay, 20));
                    string maGD = "FT26" + thangSau.ToString("00") + ngay.ToString("00") + thuTuGD.ToString("0000");
                    Db.Them(new GiaoDichNganHang { MaGD = maGD, NgayGD = DongHo.Nay, SoTien = soTien, NoiDung = "CK " + n.HoaDon.NoiDungCK });
                    DongHo.DatCoDinh(N(thangSau, ngay, 21));
                    ThanhToanService.XacNhanGachNo(n.HoaDon.MaHoaDon, soTien, PhieuThanhToan.CK_QR, maGD, null);
                }
            }

            // ---------- Tình huống đang mở trong tháng 12 (để demo) ----------
            // P202: khóa cửa kẹt do khách làm gãy chìa – thợ ngoài sửa, khách chịu 150.000 đ → sẽ cộng vào hóa đơn kỳ 12
            DongHo.DatCoDinh(N(12, 8, 19));
            var bt2 = BaoTriService.GuiYeuCau(maKhach["P202"], "Khóa cửa bị kẹt", "Chìa bị gãy trong ổ khóa, không mở được cửa từ bên ngoài.", PhieuYeuCauBaoTri.KHAN_CAP, AnhMinhHoa());
            DongHo.DatCoDinh(N(12, 9, 7));
            BaoTriService.TiepNhan(bt2.MaPhieuBT, "Sáng 09/12, gọi thợ khóa");
            DongHo.DatCoDinh(N(12, 9, 11));
            BaoTriService.HoanTat(bt2.MaPhieuBT, 150000, PhieuYeuCauBaoTri.KHACH_CHIU, "Thợ khóa bên ngoài");

            // P104: khách đặt cọc giữ phòng, dự kiến nhận phòng 01/01/2027
            DongHo.DatCoDinh(N(12, 12, 15));
            HopDongService.DatCocGiuPhong("P104", "Ngô Thị Oanh", "000000000011", "0900000011", 3000000, new DateTime(2027, 1, 1));

            // P302: khách khiếu nại số liệu nước kỳ 11, chưa thanh toán
            DongHo.DatCoDinh(N(12, 13, 21));
            ThanhToanService.KhachKhieuNai(HoaDonService.MaHoaDonThang("2026-11", "P302"), maKhach["P302"],
                "Nước tháng 11 là 11 m³, gấp đôi tháng trước, nhờ chủ trọ kiểm tra lại đồng hồ.");

            // P101: vòi nước rỉ – đã tiếp nhận, đang chờ sửa
            DongHo.DatCoDinh(N(12, 14, 9));
            var bt3 = BaoTriService.GuiYeuCau(maKhach["P101"], "Vòi nước bồn rửa bị rỉ", "Vòi bồn rửa chén rỉ nước liên tục.", PhieuYeuCauBaoTri.BINH_THUONG, AnhMinhHoa());
            DongHo.DatCoDinh(N(12, 14, 16));
            BaoTriService.TiepNhan(bt3.MaPhieuBT, "Sáng 18/12");

            // P204: khách bấm "Đã chuyển khoản" cho hóa đơn kỳ 11 → chờ chủ trọ đối soát
            DongHo.DatCoDinh(N(12, 15, 19));
            ThanhToanService.KhachXacNhanDaChuyenKhoan(HoaDonService.MaHoaDonThang("2026-11", "P204"), maKhach["P204"], null);

            // P203: máy lạnh hỏng – khẩn cấp, chưa tiếp nhận
            DongHo.DatCoDinh(N(12, 15, 22));
            BaoTriService.GuiYeuCau(maKhach["P203"], "Máy lạnh không lạnh", "Máy lạnh chạy nhưng chỉ ra gió, không lạnh, có tiếng kêu lớn.", PhieuYeuCauBaoTri.KHAN_CAP, AnhMinhHoa());

            // P304: tạm ngưng cho thuê để sửa ống nước âm tường
            var p304 = PhongService.LayPhong("P304");
            p304.TrangThai = PhongTro.DANG_BAO_TRI;
            p304.GhiChu = "Tạm ngưng cho thuê: sửa ống nước âm tường (giả lập)";
            PhongService.LuuPhong(p304, false);

            DongHo.DatCoDinh(null);
            GhiFileSaoKeMau(maKhach);
        }

        private static int SoKyTuBatDau(DateTime batDau, string ky)
        {
            DateTime d = TienIch.DauKy(ky);
            return (d.Year - batDau.Year) * 12 + d.Month - batDau.Month;
        }

        private static string _anh;

        /// <summary>Ảnh minh họa đính kèm phiếu bảo trì giả lập (hình chữ nhật xám có chữ).</summary>
        private static string AnhMinhHoa()
        {
            if (_anh != null && File.Exists(_anh)) return _anh;
            _anh = Path.Combine(Path.GetTempPath(), "nhatrox_anh_minh_hoa.png");
            using (var bmp = new Bitmap(320, 200))
            using (var g = Graphics.FromImage(bmp))
            using (var f = new Font(FontFamily.GenericSansSerif, 12))
            {
                g.Clear(Color.Gainsboro);
                g.DrawRectangle(Pens.Gray, 0, 0, 319, 199);
                g.DrawString("Ảnh minh họa sự cố\n(giả lập)", f, Brushes.Black, 70, 75);
                bmp.Save(_anh, System.Drawing.Imaging.ImageFormat.Png);
            }
            return _anh;
        }

        /// <summary>
        /// File sao kê giả lập tháng 12/2026 để thử chức năng đối soát: 1 khoản bổ sung của P203, 1 khoản của P204,
        /// 1 khoản không liên quan. Số tiền đọc từ CSDL nên luôn khớp hóa đơn.
        /// </summary>
        private static void GhiFileSaoKeMau(Dictionary<string, string> maKhach)
        {
            string hd203 = HoaDonService.MaHoaDonThang("2026-11", "P203");
            string hd204 = HoaDonService.MaHoaDonThang("2026-11", "P204");
            var sb = new StringBuilder();
            sb.AppendLine("MaGD,NgayGD,SoTien,NoiDung");
            sb.AppendLine("FT26121600001,2026-12-14 10:21," + ThanhToanService.ConNo(hd203) + ",VO THI HA chuyen tien NTX P203 HD202611 bo sung");
            sb.AppendLine("FT26121600002,2026-12-15 19:05," + ThanhToanService.ConNo(hd204) + ",DANG QUOC HUY NTX P204 HD202611");
            sb.AppendLine("FT26121600003,2026-12-16 08:00,500000,CHUYEN TIEN AN SANG");
            File.WriteAllText(Path.Combine(Db.ThuMucChay, "SaoKe_GiaLap_12-2026.csv"), sb.ToString(), new UTF8Encoding(false));
        }
    }
}
