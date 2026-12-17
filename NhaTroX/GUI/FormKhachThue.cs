using System;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>Cổng thông tin của Khách thuê: UC05 (xem & thanh toán hóa đơn qua VietQR), UC07 (gửi yêu cầu bảo trì).</summary>
    internal class FormKhachThue : Form
    {
        private readonly string _ma;
        private readonly TabControl _tabs = new TabControl { Dock = DockStyle.Fill };
        private readonly TabPage _tpThongBao = new TabPage("Thông báo");

        // UC05
        private readonly DataGridView _hoaDon = Ui.Luoi();
        private readonly DataGridView _chiTiet = Ui.Luoi();
        private readonly PictureBox _qr = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Width = 230, Height = 230, BorderStyle = BorderStyle.FixedSingle };
        private readonly Label _ttCk = new Label { AutoSize = true, MaximumSize = new Size(300, 0), Margin = new Padding(3, 8, 3, 3) };
        // UC07
        private readonly DataGridView _baoTri = Ui.Luoi();
        // Thông báo
        private readonly DataGridView _thongBao = Ui.Luoi();

        public FormKhachThue(string maKhach)
        {
            _ma = maKhach;
            var kh = HopDongService.LayKhach(maKhach);
            var hd = HopDongService.HopDongHieuLucCuaKhach(maKhach);
            Text = "Nhà trọ X – Khách thuê: " + kh.HoTen;
            Font = Ui.CHU;
            Size = new Size(1240, 740);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;

            // ---- Tab hóa đơn ----
            var cc = Ui.ThanhCongCu(
                Ui.Nut("Xác nhận đã chuyển khoản", (s, e) => XacNhanCK()),
                Ui.Nut("Khiếu nại số liệu", (s, e) => KhieuNai()),
                Ui.Nut("In phiếu báo", (s, e) => { string m = Ui.MaDangChon(_hoaDon); if (m != null) FormVanBan.Hien(this, "Hóa đơn " + m, HoaDonService.BanInPhieuBao(m)); }));
            _hoaDon.SelectionChanged += (s, e) => HienChiTiet();
            var phai = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 320, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(6) };
            phai.Controls.Add(Ui.Nhan("Quét mã bằng ứng dụng ngân hàng:", true));
            phai.Controls.Add(_qr);
            phai.Controls.Add(_ttCk);
            var trai = Ui.ChiaDoc(Ui.KhungLuoi(cc, _hoaDon), Ui.Nhom("Bảng kê chi tiết hóa đơn đang chọn", _chiTiet), 260);
            var tpHoaDon = new TabPage("Hóa đơn và thanh toán (UC05)") { Padding = new Padding(4) };
            tpHoaDon.Controls.Add(trai);
            tpHoaDon.Controls.Add(phai);

            // ---- Tab bảo trì ----
            var cc2 = Ui.ThanhCongCu(
                Ui.Nut("Tạo yêu cầu mới", (s, e) => TaoYeuCau()),
                Ui.Nut("Xem phiếu", (s, e) => { string m = Ui.MaDangChon(_baoTri); if (m != null) UcBaoTri.HienPhieu(this, m); }));
            var tpBaoTri = new TabPage("Yêu cầu bảo trì (UC07)") { Padding = new Padding(4) };
            tpBaoTri.Controls.Add(Ui.KhungLuoi(cc2, _baoTri));

            // ---- Tab thông báo ----
            _tpThongBao.Padding = new Padding(4);
            _tpThongBao.Controls.Add(_thongBao);

            // ---- Tab hợp đồng ----
            var tpHopDong = new TabPage("Hợp đồng của tôi") { Padding = new Padding(4) };
            tpHopDong.Controls.Add(new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, Font = Ui.CHU_DEU, Dock = DockStyle.Fill,
                Text = (hd != null ? HopDongService.BanInHopDong(hd.MaHopDong) : "Không có hợp đồng đang hiệu lực (đã thanh lý). Vẫn xem được hóa đơn và công nợ cũ.").Replace("\n", "\r\n")
            });

            _tabs.TabPages.AddRange(new[] { tpHoaDon, tpBaoTri, _tpThongBao, tpHopDong });
            _tabs.SelectedIndexChanged += (s, e) => { if (_tabs.SelectedTab == _tpThongBao) DocThongBao(); };

            var tren = Ui.ThanhCongCu(
                Ui.Nhan("Xin chào " + kh.HoTen + (hd != null ? " – phòng " + hd.MaPhong + " (hợp đồng " + hd.MaHopDong + ")" : " – hợp đồng đã thanh lý"), true),
                Ui.Nut("Đổi mật khẩu", (s, e) => DoiMatKhau.Hien(this, false, _ma)),
                Ui.Nut("Đăng xuất", (s, e) => { PhienLamViec.DangXuat = true; Close(); }));
            Controls.Add(_tabs);
            Controls.Add(tren);
            Load += (s, e) => Ui.Chay(TaiLai);
        }

        private void TaiLai()
        {
            string chon = Ui.MaDangChon(_hoaDon);
            _hoaDon.DataSource = HoaDonService.TraCuuHoaDon(null, null, _ma);
            if (_hoaDon.Columns.Contains("Khách thuê")) _hoaDon.Columns["Khách thuê"].Visible = false;
            if (chon != null)
                foreach (DataGridViewRow r in _hoaDon.Rows)
                    if (Convert.ToString(r.Cells[0].Value) == chon) { _hoaDon.CurrentCell = r.Cells[0]; break; }
            HienChiTiet();
            _baoTri.DataSource = BaoTriService.DanhSach(_ma);
            if (_baoTri.Columns.Contains("Khách thuê")) _baoTri.Columns["Khách thuê"].Visible = false;
            _thongBao.DataSource = Db.Bang("SELECT NgayTao AS [Thời gian], CASE DaDoc WHEN 0 THEN 'Mới' ELSE 'Đã đọc' END AS [Tình trạng], NoiDung AS [Nội dung] FROM ThongBao WHERE MaKhachThue=@p0 ORDER BY NgayTao DESC, Id DESC", _ma);
            long moi = ThongBaoService.SoChuaDoc(_ma);
            _tpThongBao.Text = moi > 0 ? "Thông báo (" + moi + " mới)" : "Thông báo";
        }

        private void DocThongBao()
        {
            ThongBaoService.DanhDauDaDoc(_ma);
            _tpThongBao.Text = "Thông báo";
        }

        /// <summary>UC05 bước 4: bảng kê chi tiết + mã VietQR.</summary>
        private void HienChiTiet()
        {
            string ma = Ui.MaDangChon(_hoaDon);
            if (_qr.Image != null) { var cu = _qr.Image; _qr.Image = null; cu.Dispose(); }
            if (ma == null) { _chiTiet.DataSource = null; _ttCk.Text = ""; return; }
            var h = HoaDonService.LayHoaDon(ma);
            if (h == null) return;
            _chiTiet.DataSource = Ui.BangTuDanhSach(HoaDonService.ChiTiet(ma), "STT", "NoiDung=Nội dung", "SoLuong=Số lượng", "DonViTinh=ĐVT", "DonGia=Đơn giá", "ThanhTien=Thành tiền");
            long conNo = ThanhToanService.ConNo(ma);
            var chu = TaiKhoanService.LayChuTro();
            if (h.TrangThaiTT == HoaDon.DA_TT)
            {
                _ttCk.Text = "Hóa đơn " + ma + " đã thanh toán đủ " + TienIch.Tien(h.TongTien) + ".";
                return;
            }
            _qr.Image = Ui.AnhQR(h.MaVietQR);
            _ttCk.Text = "Hóa đơn: " + ma + "\nTrạng thái: " + h.TrangThaiTT + "\nSố tiền cần chuyển: " + TienIch.Tien(conNo) +
                         "\nNgân hàng: " + chu.NganHang + "\nSố TK: " + chu.SoTK + "\nChủ TK: " + chu.HoTen +
                         "\nNội dung: " + h.NoiDungCK + "\nHạn: " + TienIch.Ngay(h.HanThanhToan) +
                         (string.IsNullOrEmpty(h.KhieuNai) ? "" : "\n\nĐã gửi khiếu nại: " + h.KhieuNai) +
                         "\n\n(Dữ liệu demo: tài khoản nhận là giả lập, không chuyển tiền thật.)";
        }

        private void XacNhanCK()
        {
            string ma = Ui.MaDangChon(_hoaDon);
            if (ma == null) return;
            var h = HoaDonService.LayHoaDon(ma);
            if (h.TrangThaiTT == HoaDon.DA_TT) { Ui.Bao("Hóa đơn đã thanh toán."); return; }
            string anh = null;
            if (Ui.Hoi("Đính kèm ảnh chụp biên lai chuyển khoản? (không bắt buộc)")) anh = Ui.ChonAnh();
            if (Ui.Chay(() => ThanhToanService.KhachXacNhanDaChuyenKhoan(ma, _ma, anh)))
            {
                Ui.Bao("Đã ghi nhận. Hóa đơn chuyển sang \"Chờ đối soát\"; chủ trọ sẽ xác nhận sau khi kiểm tra sao kê.");
                Ui.Chay(TaiLai);
            }
        }

        /// <summary>UC05 dòng phụ A4.1.</summary>
        private void KhieuNai()
        {
            string ma = Ui.MaDangChon(_hoaDon);
            if (ma == null) return;
            using (var f = new FormNhapLieu("Khiếu nại số liệu hóa đơn " + ma, 440))
            {
                f.ThemChu("nd", "Nội dung khiếu nại", "", true);
                f.TenNutLuu = "Gửi khiếu nại";
                f.KiemTra = x => Ui.Chay(() => ThanhToanService.KhachKhieuNai(ma, _ma, x.Chu("nd")));
                if (f.ShowDialog(this) == DialogResult.OK) { Ui.Bao("Đã gửi khiếu nại cho chủ nhà trọ."); Ui.Chay(TaiLai); }
            }
        }

        /// <summary>UC07 bước 3–5.</summary>
        private void TaoYeuCau()
        {
            using (var f = new FormNhapLieu("Tạo yêu cầu bảo trì", 460))
            {
                f.ThemChu("td", "Tiêu đề sự cố");
                f.ThemChu("mt", "Mô tả chi tiết", "", true);
                f.ThemChon("md", "Mức độ ưu tiên", new object[] { PhieuYeuCauBaoTri.BINH_THUONG, PhieuYeuCauBaoTri.KHAN_CAP });
                var duongDan = f.ThemChu("anh", "Ảnh hiện trạng (.jpg/.png)", "", false, true);
                var chonAnh = new Button { Text = "Chọn ảnh...", AutoSize = true };
                chonAnh.Click += (s, e) => { var p = Ui.ChonAnh(); if (p != null) duongDan.Text = p; };
                f.ThemNut(chonAnh);
                f.TenNutLuu = "Gửi yêu cầu";
                PhieuYeuCauBaoTri phieu = null;
                f.KiemTra = x => Ui.Chay(() => phieu = BaoTriService.GuiYeuCau(_ma, x.Chu("td"), x.Chu("mt"), (string)x.Chon("md"), x.Chu("anh")));
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    Ui.Bao("Đã gửi yêu cầu " + phieu.MaPhieuBT + " (trạng thái \"Chờ tiếp nhận\").");
                    Ui.Chay(TaiLai);
                }
            }
        }
    }
}
