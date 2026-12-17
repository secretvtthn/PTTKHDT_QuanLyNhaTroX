using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NhaTroX.BLL;

namespace NhaTroX.GUI
{
    /// <summary>UC03 – GhiNhanChiSoDienNuoc (Bảng 2.10).</summary>
    internal class UcChiSo : UserControl, ICoTaiLai
    {
        private readonly DateTimePicker _ky = Ui.ChonKy(DateTime.Today);
        private readonly DataGridView _luoi = new DataGridView
        {
            Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = SystemColors.Window
        };
        private readonly Label _tt = Ui.Nhan("");
        private List<DongNhapChiSo> _ds = new List<DongNhapChiSo>();
        private string _kyDangXem;

        public UcChiSo()
        {
            var cc = Ui.ThanhCongCu(
                Ui.Nhan("Kỳ ghi sổ:"), _ky,
                Ui.Nut("Tải danh sách phòng", (s, e) => Ui.Chay(TaiLai)),
                Ui.Nut("Lưu chỉ số", (s, e) => Luu()),
                _tt);
            _ky.ValueChanged += (s, e) => Ui.Chay(TaiLai);

            Action<string, string, bool> cot = (ten, tieuDe, sua) =>
            {
                int i = _luoi.Columns.Add(ten, tieuDe);
                _luoi.Columns[i].ReadOnly = !sua;
                _luoi.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
                if (sua) _luoi.Columns[i].DefaultCellStyle.BackColor = Color.LightYellow;
            };
            cot("Phong", "Phòng", false);
            cot("Khach", "Khách thuê", false);
            cot("DienCu", "Điện cũ", false);
            cot("DienMoi", "Điện mới", true);
            cot("SLDien", "Tiêu thụ (kWh)", false);
            cot("NuocCu", "Nước cũ", false);
            cot("NuocMoi", "Nước mới", true);
            cot("SLNuoc", "Tiêu thụ (m³)", false);
            cot("GhiChu", "Ghi chú", false);
            _luoi.Columns["Khach"].FillWeight = 160;
            _luoi.Columns["GhiChu"].FillWeight = 160;
            _luoi.CellEndEdit += (s, e) => CapNhatDong(e.RowIndex);

            var huongDan = Ui.GhiChuDuoi("Nhập chỉ số mới vào các ô màu vàng. Ô bị tô đỏ: chỉ số mới nhỏ hơn chỉ số kỳ trước (A4.1). " +
                       "Khi lưu, nếu sản lượng vượt quá 300% trung bình 3 tháng trước, hệ thống hỏi lại (A4.2). Ô để trống = chưa chốt phòng đó.");
            Controls.Add(_luoi);
            Controls.Add(huongDan);
            Controls.Add(cc);
        }

        public void DatKy(string ky) { _ky.Value = TienIch.DauKy(ky); }

        public void TaiLai()
        {
            _kyDangXem = TienIch.Ky(_ky.Value);
            _ds = ChiSoService.BangNhap(_kyDangXem);
            _luoi.Rows.Clear();
            int daChot = 0;
            foreach (var d in _ds)
            {
                int r = _luoi.Rows.Add(d.MaPhong, d.KhachThue, d.DienCu, d.DienMoi, d.SanLuongDien, d.NuocCu, d.NuocMoi, d.SanLuongNuoc, d.GhiChu);
                if (d.DaLapHoaDon)
                {
                    _luoi.Rows[r].ReadOnly = true;
                    _luoi.Rows[r].DefaultCellStyle.ForeColor = SystemColors.GrayText;
                    _luoi.Rows[r].Cells["DienMoi"].Style.BackColor = SystemColors.Control;
                    _luoi.Rows[r].Cells["NuocMoi"].Style.BackColor = SystemColors.Control;
                }
                if (d.DienMoi.HasValue) daChot++;
            }
            _tt.Text = "  Kỳ " + _kyDangXem + ": " + _ds.Count + " phòng đang thuê, đã chốt " + daChot;
        }

        private static int? DocSo(object v)
        {
            if (v == null) return null;
            string s = Convert.ToString(v).Trim().Replace(".", "").Replace(",", "");
            int n;
            if (s.Length == 0 || !int.TryParse(s, out n)) return null;
            return n;
        }

        /// <summary>Bước 4: tính sản lượng ngay khi nhập; tô đỏ nếu chỉ số mới nhỏ hơn chỉ số cũ.</summary>
        private void CapNhatDong(int r)
        {
            if (r < 0 || r >= _ds.Count) return;
            var d = _ds[r];
            var row = _luoi.Rows[r];
            d.DienMoi = DocSo(row.Cells["DienMoi"].Value);
            d.NuocMoi = DocSo(row.Cells["NuocMoi"].Value);
            row.Cells["SLDien"].Value = d.SanLuongDien;
            row.Cells["SLNuoc"].Value = d.SanLuongNuoc;
            row.Cells["DienMoi"].Style.BackColor = d.DienMoi.HasValue && d.DienMoi < d.DienCu ? Color.LightCoral : Color.LightYellow;
            row.Cells["NuocMoi"].Style.BackColor = d.NuocMoi.HasValue && d.NuocMoi < d.NuocCu ? Color.LightCoral : Color.LightYellow;
        }

        private void Luu()
        {
            _luoi.EndEdit();
            for (int i = 0; i < _ds.Count; i++) if (!_ds[i].DaLapHoaDon) CapNhatDong(i);
            var kt = ChiSoService.KiemTra(_kyDangXem, _ds);
            if (kt.Loi.Count > 0)
            {
                MessageBox.Show(string.Join("\n", kt.Loi) + "\n\nVui lòng nhập lại.", "Chỉ số chưa hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (kt.CanhBao.Count > 0 &&
                MessageBox.Show("Sản lượng tăng đột biến (vượt 300% trung bình 3 tháng trước):\n" + string.Join("\n", kt.CanhBao) +
                                "\n\nBạn có chắc chắn muốn lưu?", "Cảnh báo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            int n = 0;
            if (Ui.Chay(() => n = ChiSoService.Luu(_kyDangXem, _ds)))
            {
                Ui.Bao("Đã lưu chỉ số điện nước kỳ " + _kyDangXem + " cho " + n + " phòng.");
                Ui.Chay(TaiLai);
            }
        }
    }
}
