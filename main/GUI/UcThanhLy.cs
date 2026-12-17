using System;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;
using NhaTroX.DAL;
using NhaTroX.Models;

namespace NhaTroX.GUI
{
    /// <summary>UC09 – ThanhLyHopDong (Bảng 2.16).</summary>
    internal class UcThanhLy : UserControl, ICoTaiLai
    {
        private readonly ComboBox _hd = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
        private readonly DateTimePicker _ngay = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 130 };
        private readonly NumericUpDown _dien = new NumericUpDown { Maximum = 99999999, Width = 130 };
        private readonly NumericUpDown _nuoc = new NumericUpDown { Maximum = 99999999, Width = 130 };
        private readonly NumericUpDown _le = new NumericUpDown { Maximum = ThanhLyService.SO_NGAY_QUY_DOI, Width = 130 };
        private readonly NumericUpDown _huHong = new NumericUpDown { Maximum = 100000000, ThousandsSeparator = true, Increment = 10000, Width = 130 };
        private readonly CheckBox _viPham = new CheckBox { Text = "Vi phạm hạn báo trước 30 ngày (mất cọc)", AutoSize = true };
        private readonly TextBox _lyDo = new TextBox { Width = 330 };
        private readonly TextBox _hienTrang = new TextBox { Width = 330, Text = "Phòng sạch, thiết bị đầy đủ" };
        private readonly TextBox _ketQua = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = Ui.CHU_DEU, Dock = DockStyle.Fill };
        private readonly Label _thongTin = new Label { AutoSize = true, ForeColor = Color.DarkBlue, MaximumSize = new Size(330, 0) };
        private System.Collections.Generic.List<HopDongThue> _ds = new System.Collections.Generic.List<HopDongThue>();

        public UcThanhLy()
        {
            var b = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(4) };
            Action<string, Control> them = (nhan, o) =>
            {
                o.Margin = new Padding(3, 4, 3, 4);
                b.Controls.Add(new Label { Text = nhan, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
                b.Controls.Add(o);
            };
            them("Hợp đồng đang hiệu lực", _hd);
            b.Controls.Add(new Label());
            b.Controls.Add(_thongTin);
            them("Ngày trả phòng", _ngay);
            them("Chỉ số điện cuối kỳ", _dien);
            them("Chỉ số nước cuối kỳ", _nuoc);
            them("Số ngày ở lẻ chưa tính tiền", _le);
            them("Khấu trừ hư hỏng tài sản (đ)", _huHong);
            them("", _viPham);
            them("Lý do thanh lý", _lyDo);
            them("Hiện trạng phòng", _hienTrang);
            var nut = Ui.ThanhCongCu(
                Ui.Nut("Tính thử", (s, e) => TinhThu()),
                Ui.Nut("Xác nhận thanh lý", (s, e) => XacNhan()));
            nut.Dock = DockStyle.None;
            b.Controls.Add(new Label());
            b.Controls.Add(nut);
            var ghi = new Label
            {
                AutoSize = true, MaximumSize = new Size(480, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 10, 3, 3),
                Text = "Hoàn cọc = Tiền cọc − (Công nợ tồn đọng + Chi phí kỳ cuối + Khấu trừ hư hỏng). Âm thì khách trả thêm phần chênh lệch (Bảng 2.5 A4). " +
                       "Vi phạm hạn báo trước: hoàn cọc = 0, khoản kỳ cuối thu riêng (A5.1). " +
                       "Tiền phòng/dịch vụ lẻ ngày = giá tháng × số ngày / 30, làm tròn 1.000 đ (quy ước demo)."
            };
            b.Controls.Add(ghi);
            b.SetColumnSpan(ghi, 2);

            var trai = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            trai.Controls.Add(b);
            Controls.Add(Ui.ChiaNgang(trai, Ui.Nhom("Biên bản thanh lý", _ketQua), 520));
            _hd.SelectedIndexChanged += (s, e) => ChonHopDong();
        }

        public void TaiLai()
        {
            string dangChon = _hd.SelectedIndex >= 0 && _hd.SelectedIndex < _ds.Count ? _ds[_hd.SelectedIndex].MaHopDong : null;
            _ds = HopDongService.HopDongHieuLuc();
            _hd.Items.Clear();
            foreach (var h in _ds)
            {
                var kh = HopDongService.LayKhach(h.MaKhachThue);
                _hd.Items.Add(h.MaHopDong + " – " + h.MaPhong + " – " + kh.HoTen);
            }
            int i = dangChon == null ? 0 : _ds.FindIndex(x => x.MaHopDong == dangChon);
            if (_hd.Items.Count > 0) _hd.SelectedIndex = Math.Max(0, i);
            else { _thongTin.Text = "Không có hợp đồng đang hiệu lực."; _ketQua.Text = ""; }
        }

        private void ChonHopDong()
        {
            if (_hd.SelectedIndex < 0) return;
            var h = _ds[_hd.SelectedIndex];
            var cuoi = Db.MotDong<ChiSoDienNuoc>("SELECT * FROM ChiSoDienNuoc WHERE MaHopDong=@p0 ORDER BY KyGhiSo DESC LIMIT 1", h.MaHopDong);
            int dien = cuoi != null ? cuoi.ChiSoDienMoi : h.ChiSoDienDau;
            int nuoc = cuoi != null ? cuoi.ChiSoNuocMoi : h.ChiSoNuocDau;
            _dien.Value = dien;
            _nuoc.Value = nuoc;
            _ngay.Value = DateTime.Today;
            _le.Value = 0;
            _huHong.Value = 0;
            _viPham.Checked = false;
            _lyDo.Text = "";
            _thongTin.Text = "Tiền cọc: " + TienIch.Tien(h.TienCoc) + ". Hợp đồng đến " + TienIch.Ngay(h.NgayKetThuc) +
                             ". Lần chốt gần nhất: điện " + dien + ", nước " + nuoc + (cuoi != null ? " (kỳ " + cuoi.KyGhiSo + ")" : " (bàn giao)") + ".";
            _ketQua.Text = "";
        }

        private ThongTinThanhLy DocNhap()
        {
            if (_hd.SelectedIndex < 0) return null;
            return new ThongTinThanhLy
            {
                MaHopDong = _ds[_hd.SelectedIndex].MaHopDong,
                NgayThanhLy = _ngay.Value.Date,
                ChiSoDienCuoi = (int)_dien.Value,
                ChiSoNuocCuoi = (int)_nuoc.Value,
                SoNgayOLe = (int)_le.Value,
                ChiPhiKhauTruHuHong = (long)_huHong.Value,
                ViPhamBaoTruoc = _viPham.Checked,
                LyDo = _lyDo.Text.Trim(),
                HienTrangPhong = _hienTrang.Text.Trim()
            };
        }

        private void TinhThu()
        {
            var tt = DocNhap();
            if (tt == null) return;
            KetQuaTinhThanhLy kq = null;
            if (Ui.Chay(() => kq = ThanhLyService.TinhThu(tt)))
                _ketQua.Text = ThanhLyService.BanInBienBan(kq.BienBan, kq).Replace("\n", "\r\n");
        }

        private void XacNhan()
        {
            var tt = DocNhap();
            if (tt == null) return;
            KetQuaTinhThanhLy thu = null;
            if (!Ui.Chay(() => thu = ThanhLyService.TinhThu(tt))) return;
            var bb0 = thu.BienBan;
            if (!Ui.Hoi("Thanh lý hợp đồng " + tt.MaHopDong + "?\nHoàn cọc: " + TienIch.Tien(bb0.SoTienHoanCoc) +
                        "\nKhách trả thêm: " + TienIch.Tien(bb0.SoTienThuThem) + "\n\nPhòng sẽ chuyển về \"Phòng trống\" và hợp đồng kết thúc.")) return;
            BienBanThanhLy bb = null;
            if (Ui.Chay(() => bb = ThanhLyService.XacNhan(tt)))
            {
                string van = ThanhLyService.BanInBienBan(bb, thu);
                Ui.Chay(TaiLai);
                _ketQua.Text = van.Replace("\n", "\r\n");
                FormVanBan.Hien(this, "Biên bản thanh lý " + bb.MaBienBan, van);
            }
        }
    }
}
