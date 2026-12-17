using System;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>UC02 – LapHopDongThuePhong (Bảng 2.9) + GhiNhanDatCoc + TraCuuHopDong.</summary>
    internal class UcHopDong : UserControl, ICoTaiLai
    {
        private readonly DataGridView _hopDong = Ui.Luoi();
        private readonly DataGridView _coc = Ui.Luoi();
        private readonly ComboBox _loc = Ui.HopChon(140, HopDongThue.HIEU_LUC, HopDongThue.DA_THANH_LY, "(Tất cả)");

        public UcHopDong()
        {
            var cc1 = Ui.ThanhCongCu(
                Ui.Nhan("Hợp đồng:"), _loc,
                Ui.Nut("Lập hợp đồng thuê phòng", (s, e) => LapHopDong()),
                Ui.Nut("Gia hạn", (s, e) => GiaHan()),
                Ui.Nut("In hợp đồng", (s, e) => InHopDong()),
                Ui.Nut("Xem biên bản thanh lý", (s, e) => XemBienBan()));
            var cc2 = Ui.ThanhCongCu(
                Ui.Nhan("Phiếu đặt cọc:"),
                Ui.Nut("Đặt cọc giữ phòng", (s, e) => DatCoc()),
                Ui.Nut("Hủy phiếu cọc", (s, e) => HuyCoc()),
                Ui.Nut("Lập hợp đồng từ phiếu cọc", (s, e) => LapTuCoc()));
            _loc.SelectedIndexChanged += (s, e) => Ui.Chay(TaiLai);
            _hopDong.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) InHopDong(); };
            Controls.Add(Ui.ChiaDoc(Ui.KhungLuoi(cc1, _hopDong), Ui.KhungLuoi(cc2, _coc), 380));
        }

        public void TaiLai()
        {
            _hopDong.DataSource = HopDongService.TraCuuHopDong(_loc.SelectedIndex == 2 ? null : (string)_loc.SelectedItem);
            _coc.DataSource = HopDongService.DanhSachPhieuCoc();
        }

        private void LapHopDong(string maPhong = null)
        {
            using (var f = new FormLapHopDong(maPhong))
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    var kq = f.KetQua;
                    string tk = "Đã lập hợp đồng " + kq.HopDong.MaHopDong + ", phòng " + kq.HopDong.MaPhong + " chuyển sang \"Đang thuê\".\n\n";
                    tk += kq.MatKhauTam != null
                        ? "Tài khoản tra cứu cấp cho khách thuê:\n  Tên đăng nhập: " + kq.TenDangNhap + "\n  Mật khẩu tạm: " + kq.MatKhauTam + " (6 số cuối CCCD)"
                        : "Khách đã có tài khoản: " + kq.TenDangNhap;
                    Ui.Bao(tk);
                    Ui.Chay(TaiLai);
                    FormVanBan.Hien(this, "Hợp đồng " + kq.HopDong.MaHopDong, HopDongService.BanInHopDong(kq.HopDong.MaHopDong));
                }
        }

        private void LapTuCoc()
        {
            string phong = Ui.GiaTriDangChon(_coc, "Phòng");
            string tt = Ui.GiaTriDangChon(_coc, "Trạng thái");
            if (phong == null || tt != PhieuDatCoc.DANG_GIU) { Ui.Bao("Chọn một phiếu cọc đang giữ phòng."); return; }
            LapHopDong(phong);
        }

        private void GiaHan()
        {
            string ma = Ui.MaDangChon(_hopDong);
            var hd = ma == null ? null : HopDongService.LayHopDong(ma);
            if (hd == null) return;
            using (var f = new FormNhapLieu("Gia hạn hợp đồng " + ma, 400))
            {
                f.ThemChu("cu", "Kết thúc hiện tại", TienIch.Ngay(hd.NgayKetThuc), false, true);
                f.ThemNgay("moi", "Ngày kết thúc mới", hd.NgayKetThuc.AddYears(1));
                f.KiemTra = x => Ui.Chay(() => HopDongService.GiaHan(ma, x.Ngay("moi")));
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }

        private void InHopDong()
        {
            string ma = Ui.MaDangChon(_hopDong);
            if (ma != null) FormVanBan.Hien(this, "Hợp đồng " + ma, HopDongService.BanInHopDong(ma));
        }

        private void XemBienBan()
        {
            string ma = Ui.MaDangChon(_hopDong);
            var bb = ma == null ? null : ThanhLyService.LayBienBan(ma);
            if (bb == null) { Ui.Bao("Hợp đồng này chưa thanh lý."); return; }
            FormVanBan.Hien(this, "Biên bản thanh lý " + bb.MaBienBan, ThanhLyService.BanInBienBan(bb, null));
        }

        private void DatCoc()
        {
            var phong = PhongService.PhongTheoTrangThai(PhongTro.TRONG);
            if (phong.Count == 0) { Ui.Bao("Không còn phòng trống."); return; }
            var ds = new object[phong.Count];
            for (int i = 0; i < phong.Count; i++) ds[i] = phong[i].MaPhong + " – " + TienIch.Tien(phong[i].GiaThueHienTai);
            using (var f = new FormNhapLieu("Đặt cọc giữ phòng"))
            {
                var cb = f.ThemChon("phong", "Phòng trống", ds);
                f.ThemChu("ten", "Họ tên khách");
                f.ThemChu("cccd", "Số CCCD (12 số)");
                f.ThemChu("sdt", "SĐT (10 số)");
                var tien = f.ThemSo("tien", "Tiền cọc (đ)", phong[0].GiaThueHienTai, 100000000);
                tien.Increment = 100000;
                cb.SelectedIndexChanged += (s, e) => tien.Value = phong[cb.SelectedIndex].GiaThueHienTai;
                f.ThemNgay("nhan", "Ngày dự kiến nhận phòng", DateTime.Today.AddDays(7));
                f.ThemGhiChu("Theo Bảng 2.1: tiền cọc thông thường tương đương 01 tháng tiền phòng.");
                f.KiemTra = x =>
                {
                    PhieuDatCoc p = null;
                    bool ok = Ui.Chay(() => p = HopDongService.DatCocGiuPhong(phong[cb.SelectedIndex].MaPhong, x.Chu("ten"), x.Chu("cccd"), x.Chu("sdt"), x.So("tien"), x.Ngay("nhan")));
                    if (ok) Ui.Bao("Đã lập phiếu cọc " + p.MaPhieuCoc + ". Phòng " + p.MaPhong + " chuyển sang \"Đã đặt cọc\".");
                    return ok;
                };
                if (f.ShowDialog(this) == DialogResult.OK) Ui.Chay(TaiLai);
            }
        }

        private void HuyCoc()
        {
            string ma = Ui.MaDangChon(_coc);
            if (ma == null || !Ui.Hoi("Hủy phiếu cọc " + ma + " (khách không tiếp tục thuê)? Phòng sẽ trở về \"Phòng trống\".")) return;
            if (Ui.Chay(() => HopDongService.HuyDatCoc(ma))) Ui.Chay(TaiLai);
        }
    }

    /// <summary>Biểu mẫu lập hợp đồng (Bảng 2.9 bước 2–5).</summary>
    internal class FormLapHopDong : Form
    {
        public KetQuaLapHopDong KetQua;
        private readonly ComboBox _phong = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _ten = new TextBox(), _cccd = new TextBox(), _sdt = new TextBox(), _que = new TextBox();
        private readonly ComboBox _gt = Ui.HopChon(100, "Nam", "Nữ");
        private readonly DateTimePicker _sinh = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = new DateTime(2000, 1, 1) };
        private readonly DateTimePicker _bd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
        private readonly DateTimePicker _kt = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
        private readonly NumericUpDown _gia = new NumericUpDown { Maximum = 100000000, ThousandsSeparator = true, Increment = 100000 };
        private readonly NumericUpDown _coc = new NumericUpDown { Maximum = 100000000, ThousandsSeparator = true, Increment = 100000 };
        private readonly NumericUpDown _dien = new NumericUpDown { Maximum = 9999999 };
        private readonly NumericUpDown _nuoc = new NumericUpDown { Maximum = 9999999 };
        private readonly NumericUpDown _xe = new NumericUpDown { Maximum = 10, Value = 1 };
        private readonly CheckBox _wifi = new CheckBox { Text = "Đăng ký Internet/Wifi", Checked = true, AutoSize = true };
        private readonly Label _ghiChuCoc = new Label { AutoSize = true, ForeColor = Color.DarkBlue };
        private readonly System.Collections.Generic.List<PhongTro> _ds;

        public FormLapHopDong(string maPhongChon)
        {
            Text = "Lập hợp đồng thuê phòng";
            Font = Ui.CHU;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            _bd.Value = DateTime.Today;
            _kt.Value = DateTime.Today.AddYears(1).AddDays(-1);
            _ds = HopDongService.PhongCoTheLapHopDong();
            foreach (var p in _ds) _phong.Items.Add(p.MaPhong + " – " + p.TrangThai);

            var b = new TableLayoutPanel { ColumnCount = 4, AutoSize = true };
            Action<string, Control> them = (nhan, o) =>
            {
                o.Margin = new Padding(3, 4, 12, 4);
                if (!(o is CheckBox)) o.Width = 200;
                b.Controls.Add(new Label { Text = nhan, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
                b.Controls.Add(o);
            };
            them("Phòng (trống / đã cọc)", _phong);
            b.Controls.Add(_ghiChuCoc);
            b.SetColumnSpan(_ghiChuCoc, 2);
            them("Họ tên khách thuê", _ten);
            them("Số CCCD (12 số)", _cccd);
            them("Ngày sinh", _sinh);
            them("Giới tính", _gt);
            them("SĐT (10 số)", _sdt);
            them("Quê quán", _que);
            them("Ngày bắt đầu", _bd);
            them("Ngày kết thúc", _kt);
            them("Giá thuê thỏa thuận (đ)", _gia);
            them("Tiền đặt cọc (đ)", _coc);
            them("Chỉ số điện bàn giao", _dien);
            them("Chỉ số nước bàn giao", _nuoc);
            them("Số xe gửi", _xe);
            them("", _wifi);

            var dv = PhongService.DanhSachDichVu();
            var ghi = new Label
            {
                AutoSize = true, MaximumSize = new Size(880, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 10, 3, 3),
                Text = "Đơn giá áp dụng cho hợp đồng (lấy từ Danh mục dịch vụ): " +
                       string.Join(", ", dv.ConvertAll(d => d.TenDV + " " + TienIch.Tien(d.DonGia) + "/" + d.DonViTinh).ToArray())
            };
            b.Controls.Add(ghi);
            b.SetColumnSpan(ghi, 4);

            var ok = Ui.Nut("Lập hợp đồng", (s, e) => Luu());
            var huy = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, AutoSize = true };
            CancelButton = huy;
            var nut = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, MinimumSize = new Size(900, 0) };
            nut.Controls.Add(huy);
            nut.Controls.Add(ok);
            Controls.Add(Ui.XepDoc(b, nut));

            _phong.SelectedIndexChanged += (s, e) => ChonPhong();
            int chon = maPhongChon == null ? 0 : _ds.FindIndex(p => p.MaPhong == maPhongChon);
            if (_phong.Items.Count > 0) _phong.SelectedIndex = Math.Max(0, chon);
        }

        /// <summary>Dòng phụ A4.1: phòng đã có phiếu cọc thì tự nạp thông tin khách và tiền cọc.</summary>
        private void ChonPhong()
        {
            var p = _ds[_phong.SelectedIndex];
            _gia.Value = p.GiaThueHienTai;
            _coc.Value = p.GiaThueHienTai;
            var coc = HopDongService.PhieuCocDangGiu(p.MaPhong);
            if (coc != null)
            {
                var kh = HopDongService.LayKhach(coc.MaKhachThue);
                _ten.Text = kh.HoTen; _cccd.Text = kh.CCCD; _sdt.Text = kh.SDT; _que.Text = kh.QueQuan ?? "";
                _coc.Value = coc.SoTienCoc;
                if (coc.NgayNhanPhong.HasValue) { _bd.Value = coc.NgayNhanPhong.Value; _kt.Value = coc.NgayNhanPhong.Value.AddYears(1).AddDays(-1); }
                _ghiChuCoc.Text = "Đã nạp từ phiếu cọc " + coc.MaPhieuCoc + " (" + TienIch.Tien(coc.SoTienCoc) + ")";
            }
            else
            {
                _ghiChuCoc.Text = "Chưa có phiếu cọc – phiếu cọc sẽ được lập cùng hợp đồng";
            }
        }

        private void Luu()
        {
            if (_phong.SelectedIndex < 0) { Ui.Bao("Không có phòng trống hoặc đã đặt cọc."); return; }
            var tt = new ThongTinHopDongMoi
            {
                MaPhong = _ds[_phong.SelectedIndex].MaPhong,
                HoTen = _ten.Text, CCCD = _cccd.Text.Trim(), SDT = _sdt.Text.Trim(), QueQuan = _que.Text,
                GioiTinh = (string)_gt.SelectedItem, NgaySinh = _sinh.Value.Date,
                NgayBatDau = _bd.Value.Date, NgayKetThuc = _kt.Value.Date,
                GiaThueThoaThuan = (long)_gia.Value, TienCoc = (long)_coc.Value,
                ChiSoDienDau = (int)_dien.Value, ChiSoNuocDau = (int)_nuoc.Value,
                SoXe = (int)_xe.Value, DungWifi = _wifi.Checked
            };
            if (Ui.Chay(() => KetQua = HopDongService.LapHopDong(tt)))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
