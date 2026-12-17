using System.Data;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.BLL
{
    /// <summary>UC07 – GuiPhieuYeuCauBaoTri (Bảng 2.14) và UC08 – XuLyYeuCauBaoTri (Bảng 2.15).</summary>
    public static class BaoTriService
    {
        /// <summary>UC07 bước 3–5 (A4.1: thiếu mô tả hoặc ảnh sai định dạng).</summary>
        public static PhieuYeuCauBaoTri GuiYeuCau(string maKhach, string tieuDe, string moTa, string mucDo, string duongDanAnh)
        {
            var hd = HopDongService.HopDongHieuLucCuaKhach(maKhach);
            if (hd == null) throw new LoiNghiepVu("Chỉ khách đang có hợp đồng thuê hiệu lực mới gửi được yêu cầu bảo trì.");
            string ext = string.IsNullOrEmpty(duongDanAnh) ? "" : System.IO.Path.GetExtension(duongDanAnh).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(moTa)
                || (ext != ".jpg" && ext != ".jpeg" && ext != ".png") || !System.IO.File.Exists(duongDanAnh))
                throw new LoiNghiepVu("Vui lòng nhập mô tả sự cố và đính kèm ảnh hợp lệ (.jpg, .png).");

            var p = new PhieuYeuCauBaoTri
            {
                MaPhieuBT = Db.MaMoi("PhieuYeuCauBaoTri", "MaPhieuBT", "BT"),
                MaPhong = hd.MaPhong,
                MaKhachThue = maKhach,
                NgayGui = DongHo.Nay,
                TieuDe = tieuDe.Trim(),
                MoTaSuCo = moTa.Trim(),
                MucDo = mucDo == PhieuYeuCauBaoTri.KHAN_CAP ? PhieuYeuCauBaoTri.KHAN_CAP : PhieuYeuCauBaoTri.BINH_THUONG,
                TrangThaiXL = PhieuYeuCauBaoTri.CHO_TIEP_NHAN
            };
            p.HinhAnh = ThanhToanService.LuuTepDinhKem(duongDanAnh, p.MaPhieuBT);
            Db.Them(p);
            return p;
        }

        public static PhieuYeuCauBaoTri LayPhieu(string ma)
        {
            return Db.MotDong<PhieuYeuCauBaoTri>("SELECT * FROM PhieuYeuCauBaoTri WHERE MaPhieuBT=@p0", ma);
        }

        /// <summary>UC08 bước 2: sắp theo trạng thái, mức độ ưu tiên (khẩn cấp trước) rồi thời gian gửi.</summary>
        public static DataTable DanhSach(string maKhach = null)
        {
            return Db.Bang(@"SELECT b.MaPhieuBT AS [Mã phiếu], b.MaPhong AS [Phòng], k.HoTen AS [Khách thuê], b.NgayGui AS [Ngày gửi],
                                    b.MucDo AS [Mức độ], b.TieuDe AS [Sự cố], b.TrangThaiXL AS [Trạng thái], b.LichHen AS [Lịch hẹn],
                                    b.NguoiSua AS [Người sửa], b.ChiPhiSua AS [Chi phí], b.DoiTuongChiuPhi AS [Bên chịu phí],
                                    b.MaHoaDonPhuPhi AS [Cộng vào HĐ]
                             FROM PhieuYeuCauBaoTri b LEFT JOIN KhachThue k ON k.MaKhachThue=b.MaKhachThue
                             WHERE (@p0 IS NULL OR b.MaKhachThue=@p0)
                             ORDER BY CASE b.TrangThaiXL WHEN @p1 THEN 0 WHEN @p2 THEN 1 ELSE 2 END,
                                      CASE b.MucDo WHEN @p3 THEN 0 ELSE 1 END, b.NgayGui",
                maKhach, PhieuYeuCauBaoTri.CHO_TIEP_NHAN, PhieuYeuCauBaoTri.DANG_XU_LY, PhieuYeuCauBaoTri.KHAN_CAP);
        }

        /// <summary>UC08 bước 3: tiếp nhận, ghi lịch hẹn → "Đang xử lý".</summary>
        public static void TiepNhan(string maPhieu, string lichHen)
        {
            var p = LayPhieu(maPhieu);
            if (p == null || p.TrangThaiXL != PhieuYeuCauBaoTri.CHO_TIEP_NHAN) throw new LoiNghiepVu("Chỉ tiếp nhận được phiếu đang \"Chờ tiếp nhận\".");
            if (string.IsNullOrWhiteSpace(lichHen)) throw new LoiNghiepVu("Vui lòng ghi lịch hẹn sửa chữa.");
            Db.ThucThi("UPDATE PhieuYeuCauBaoTri SET TrangThaiXL=@p1, LichHen=@p2 WHERE MaPhieuBT=@p0",
                       maPhieu, PhieuYeuCauBaoTri.DANG_XU_LY, lichHen.Trim());
            ThongBaoService.Gui(p.MaKhachThue, "Yêu cầu bảo trì " + maPhieu + " (" + p.TieuDe + ") đã được tiếp nhận. Lịch hẹn: " + lichHen.Trim() + ".");
        }

        /// <summary>UC08 bước 4–5 (A4.1: khách chịu phí → cộng vào hóa đơn kỳ kế tiếp khi lập hóa đơn).</summary>
        public static void HoanTat(string maPhieu, long chiPhi, string doiTuongChiuPhi, string nguoiSua)
        {
            var p = LayPhieu(maPhieu);
            if (p == null || p.TrangThaiXL != PhieuYeuCauBaoTri.DANG_XU_LY) throw new LoiNghiepVu("Chỉ hoàn tất được phiếu đang \"Đang xử lý\".");
            if (chiPhi < 0) throw new LoiNghiepVu("Chi phí không hợp lệ.");
            if (doiTuongChiuPhi != PhieuYeuCauBaoTri.CHU_TRO_CHIU && doiTuongChiuPhi != PhieuYeuCauBaoTri.KHACH_CHIU)
                throw new LoiNghiepVu("Chọn đối tượng chịu phí.");
            Db.ThucThi(@"UPDATE PhieuYeuCauBaoTri SET TrangThaiXL=@p1, ChiPhiSua=@p2, DoiTuongChiuPhi=@p3, NguoiSua=@p4, NgayHoanThanh=@p5
                         WHERE MaPhieuBT=@p0", maPhieu, PhieuYeuCauBaoTri.HOAN_THANH, chiPhi, doiTuongChiuPhi, nguoiSua, DongHo.Nay);
            string them = (doiTuongChiuPhi == PhieuYeuCauBaoTri.KHACH_CHIU && chiPhi > 0)
                ? " Chi phí " + TienIch.Tien(chiPhi) + " do khách thuê chịu sẽ được cộng vào hóa đơn kỳ kế tiếp."
                : "";
            ThongBaoService.Gui(p.MaKhachThue, "Yêu cầu bảo trì " + maPhieu + " đã hoàn thành." + them);
        }
    }
}
