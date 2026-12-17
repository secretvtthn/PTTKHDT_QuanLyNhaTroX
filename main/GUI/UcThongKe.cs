using System;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;

namespace NhaTroX.GUI
{
    /// <summary>UC10 – ThongKeDoanhThuCongNo (Bảng 2.17).</summary>
    internal class UcThongKe : UserControl, ICoTaiLai
    {
        private readonly ComboBox _loai = Ui.HopChon(80, "Tháng", "Quý", "Năm");
        private readonly NumericUpDown _nam = new NumericUpDown { Minimum = 2020, Maximum = 2100, Value = DateTime.Today.Year, Width = 70, Margin = new Padding(3, 5, 3, 3) };
        private readonly NumericUpDown _so = new NumericUpDown { Minimum = 1, Maximum = 12, Value = DateTime.Today.Month, Width = 50, Margin = new Padding(3, 5, 3, 3) };
        private readonly Label _nhanSo = Ui.Nhan("Tháng:");
        private readonly TableLayoutPanel _tong = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(6) };
        private readonly Label _ghi = new Label
        {
            Dock = DockStyle.Top, AutoSize = false, Height = 22, ForeColor = SystemColors.GrayText, Padding = new Padding(8, 0, 0, 0),
            Text = "Lợi nhuận ròng = Thực thu + Tiền cọc bị mất − Chi phí bảo trì chủ trọ chịu (chưa trừ các chi phí khác như tiền điện nước trả cho nhà cung cấp – báo cáo chưa có số liệu này)."
        };
        private readonly DataGridView _theoThang = Ui.Luoi();
        private readonly DataGridView _congNo = Ui.Luoi();
        private BaoCaoTongHop _bc;

        public UcThongKe()
        {
            var cc = Ui.ThanhCongCu(
                Ui.Nhan("Thống kê theo:"), _loai, Ui.Nhan("Năm:"), _nam, _nhanSo, _so,
                Ui.Nut("Xem báo cáo", (s, e) => Ui.Chay(Xem)),
                Ui.Nut("Xuất báo cáo ra tệp (.csv)", (s, e) => Xuat()));
            _loai.SelectedIndexChanged += (s, e) =>
            {
                _nhanSo.Visible = _so.Visible = _loai.SelectedIndex != 2;
                _nhanSo.Text = _loai.SelectedIndex == 1 ? "Quý:" : "Tháng:";
                _so.Maximum = _loai.SelectedIndex == 1 ? 4 : 12;
                if (_loai.SelectedIndex == 1) _so.Value = Math.Min(_so.Value, (DateTime.Today.Month - 1) / 3 + 1);
            };
            var duoi = Ui.ChiaNgang(Ui.Nhom("Theo kỳ hóa đơn", _theoThang), Ui.Nhom("Công nợ tồn đọng (tính đến cuối khoảng đã chọn)", _congNo), 560);
            Controls.Add(duoi);
            Controls.Add(_ghi);
            Controls.Add(_tong);
            Controls.Add(cc);
        }

        private bool _daMo;

        public void TaiLai()
        {
            if (!_daMo)
            {
                // Lần đầu mở: chọn kỳ hóa đơn gần nhất đang có dữ liệu
                _daMo = true;
                var ky = HoaDonService.DanhSachKy();
                if (ky.Count > 0)
                {
                    DateTime d = TienIch.DauKy(ky[0]);
                    _nam.Value = d.Year;
                    _so.Value = d.Month;
                }
            }
            Xem();
        }

        private void Xem()
        {
            string tu, den;
            ThongKeService.KhoangKy((string)_loai.SelectedItem, (int)_nam.Value, (int)_so.Value, out tu, out den);
            _bc = ThongKeService.TongHop(tu, den);
            _tong.Controls.Clear();
            if (_bc == null)
            {
                _tong.Controls.Add(Ui.Nhan("Không có dữ liệu giao dịch trong kỳ đã chọn", true));
                _tong.Controls.Add(Ui.Nhan("(" + tu + (tu == den ? "" : " → " + den) + ")."));
                _theoThang.DataSource = null;
                _congNo.DataSource = null;
                return;
            }
            Action<string, string> o = (nhan, gt) =>
            {
                _tong.Controls.Add(new Label { Text = nhan, AutoSize = true, Margin = new Padding(3, 5, 3, 3) });
                _tong.Controls.Add(new Label { Text = gt, AutoSize = true, Font = Ui.CHU_DAM, Margin = new Padding(3, 5, 30, 3) });
            };
            o("Khoảng kỳ:", tu == den ? tu : tu + " → " + den);
            o("Số hóa đơn:", _bc.SoHoaDon.ToString());
            o("Tổng doanh thu dự kiến:", TienIch.Tien(_bc.DoanhThuDuKien));
            o("Tổng thực thu:", TienIch.Tien(_bc.ThucThu));
            o("Tổng công nợ chưa thu:", TienIch.Tien(_bc.CongNoChuaThu));
            o("Chi phí bảo trì (chủ trọ chịu):", TienIch.Tien(_bc.ChiPhiBaoTri));
            o("Tiền cọc bị mất (vi phạm):", TienIch.Tien(_bc.TienCocBiMat));
            o("Lợi nhuận ròng:", TienIch.Tien(_bc.LoiNhuanRong));
            o("Tỷ lệ lấp đầy hiện tại:", _bc.SoPhongDangThue + "/" + _bc.TongSoPhong + " phòng = " + _bc.TyLeLapDay.ToString("0.0") + "%");
            _theoThang.DataSource = _bc.TheoThang;
            _congNo.DataSource = _bc.CongNoTonDong;
        }

        private void Xuat()
        {
            if (_bc == null) { Ui.Bao("Hãy xem báo cáo có dữ liệu trước khi xuất."); return; }
            using (var d = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "BaoCao_" + _bc.TuKy + "_" + _bc.DenKy + ".csv" })
                if (d.ShowDialog() == DialogResult.OK && Ui.Chay(() => ThongKeService.XuatCsv(_bc, d.FileName)))
                    Ui.Bao("Đã xuất báo cáo: " + d.FileName);
        }
    }
}
