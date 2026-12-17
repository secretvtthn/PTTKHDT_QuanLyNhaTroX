using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NhaTroX.BLL;

namespace NhaTroX.GUI
{
    /// <summary>Các hàm dựng giao diện dùng chung (giao diện mặc định của Windows, không trang trí).</summary>
    internal static class Ui
    {
        public static readonly Font CHU = new Font("Segoe UI", 9.5f);
        public static readonly Font CHU_DAM = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font CHU_DEU = new Font(FontFamily.GenericMonospace, 9.5f);

        /// <summary>Chạy một thao tác; lỗi nghiệp vụ hiện cảnh báo, lỗi khác hiện thông báo lỗi.</summary>
        public static bool Chay(Action viec)
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                viec();
                return true;
            }
            catch (LoiNghiepVu ex)
            {
                MessageBox.Show(ex.Message, "Không thực hiện được", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Có lỗi xảy ra: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
            return false;
        }

        public static void Bao(string s) { MessageBox.Show(s, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        public static bool Hoi(string s)
        {
            return MessageBox.Show(s, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        /// <summary>Dòng hướng dẫn chữ xám ở đáy khung, tự xuống dòng.</summary>
        public static Label GhiChuDuoi(string chu)
        {
            return new Label { Text = chu, Dock = DockStyle.Bottom, AutoSize = false, Height = 40, ForeColor = SystemColors.GrayText, Padding = new Padding(4, 2, 4, 2) };
        }

        public static Button Nut(string chu, EventHandler bam)
        {
            var b = new Button { Text = chu, AutoSize = true, Margin = new Padding(3), Padding = new Padding(4, 1, 4, 1) };
            if (bam != null) b.Click += bam;
            return b;
        }

        public static Label Nhan(string chu, bool dam = false)
        {
            return new Label { Text = chu, AutoSize = true, Margin = new Padding(3, 8, 3, 3), Font = dam ? CHU_DAM : CHU };
        }

        public static FlowLayoutPanel ThanhCongCu(params Control[] ds)
        {
            var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(2) };
            p.Controls.AddRange(ds);
            return p;
        }

        /// <summary>Xếp các khối từ trên xuống, tự co giãn theo nội dung (dùng cho hộp thoại AutoSize).</summary>
        public static FlowLayoutPanel XepDoc(params Control[] ds)
        {
            var p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Location = new Point(0, 0) };
            p.Controls.AddRange(ds);
            return p;
        }

        public static ComboBox HopChon(int rong, params object[] muc)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = rong, Margin = new Padding(3, 5, 3, 3) };
            c.Items.AddRange(muc);
            if (c.Items.Count > 0) c.SelectedIndex = 0;
            return c;
        }

        /// <summary>Ô chọn kỳ (tháng/năm).</summary>
        public static DateTimePicker ChonKy(DateTime giaTri)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom, CustomFormat = "MM/yyyy", ShowUpDown = true,
                Width = 90, Value = giaTri, Margin = new Padding(3, 5, 3, 3)
            };
        }

        public static DataGridView Luoi()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
                BackgroundColor = SystemColors.Window
            };
            g.DataBindingComplete += (s, e) => DinhDangCot(g);
            g.VisibleChanged += (s, e) => { if (g.Visible && g.DataSource != null) try { g.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells); } catch { } };
            return g;
        }

        /// <summary>Định dạng cột tiền (#.##0) và cột ngày (dd/MM/yyyy, có giờ nếu dữ liệu có giờ).</summary>
        public static void DinhDangCot(DataGridView g)
        {
            var dt = g.DataSource as DataTable;
            if (dt == null) return;
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.DataPropertyName == null || !dt.Columns.Contains(c.DataPropertyName)) continue;
                Type t = dt.Columns[c.DataPropertyName].DataType;
                if (t == typeof(long) || t == typeof(double))
                {
                    c.DefaultCellStyle.Format = "#,##0.##";
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (t == typeof(DateTime))
                {
                    bool coGio = false;
                    foreach (DataRow r in dt.Rows)
                        if (r[c.DataPropertyName] != DBNull.Value && ((DateTime)r[c.DataPropertyName]).TimeOfDay != TimeSpan.Zero) { coGio = true; break; }
                    c.DefaultCellStyle.Format = coGio ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy";
                }
            }
            try { g.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells); } catch { }
        }

        /// <summary>Giá trị cột đầu tiên của dòng đang chọn (thường là mã).</summary>
        public static string MaDangChon(DataGridView g, int cot = 0)
        {
            if (g.CurrentRow == null || g.CurrentRow.Index < 0) return null;
            object v = g.CurrentRow.Cells[cot].Value;
            return v == null || v == DBNull.Value ? null : Convert.ToString(v);
        }

        public static string GiaTriDangChon(DataGridView g, string cot)
        {
            if (g.CurrentRow == null || !g.Columns.Contains(cot)) return null;
            object v = g.CurrentRow.Cells[cot].Value;
            return v == null || v == DBNull.Value ? null : Convert.ToString(v);
        }

        public static GroupBox Nhom(string tieuDe, Control noiDung)
        {
            var gb = new GroupBox { Text = tieuDe, Dock = DockStyle.Fill, Padding = new Padding(6), Font = CHU };
            noiDung.Dock = DockStyle.Fill;
            gb.Controls.Add(noiDung);
            return gb;
        }

        /// <summary>Panel chứa thanh công cụ ở trên và lưới ở dưới.</summary>
        public static Panel KhungLuoi(FlowLayoutPanel congCu, DataGridView luoi)
        {
            var p = new Panel { Dock = DockStyle.Fill };
            p.Controls.Add(luoi);
            p.Controls.Add(congCu);
            return p;
        }

        public static SplitContainer ChiaDoc(Control tren, Control duoi, int caoTren)
        {
            var sc = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            sc.Panel1.Controls.Add(tren);
            sc.Panel2.Controls.Add(duoi);
            sc.HandleCreated += (s, e) => { try { sc.SplitterDistance = caoTren; } catch { } };
            return sc;
        }

        public static SplitContainer ChiaNgang(Control trai, Control phai, int rongTrai)
        {
            var sc = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
            sc.Panel1.Controls.Add(trai);
            sc.Panel2.Controls.Add(phai);
            sc.HandleCreated += (s, e) => { try { sc.SplitterDistance = rongTrai; } catch { } };
            return sc;
        }

        /// <summary>Vẽ ảnh mã QR từ chuỗi VietQR.</summary>
        public static Image AnhQR(string chuoi, int pixelMoiO = 5)
        {
            if (string.IsNullOrEmpty(chuoi)) return null;
#if MONO
            // Bản kiểm thử trên Mono không có thư viện QRCoder: hiển thị khung thay thế
            var bmp = new Bitmap(200, 200);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.DrawRectangle(Pens.Black, 0, 0, 199, 199);
                g.DrawString("[Ảnh QR]", CHU, Brushes.Black, 65, 90);
            }
            return bmp;
#else
            using (var gen = new QRCoder.QRCodeGenerator())
            using (var data = gen.CreateQrCode(chuoi, QRCoder.QRCodeGenerator.ECCLevel.M))
            {
                byte[] png = new QRCoder.PngByteQRCode(data).GetGraphic(pixelMoiO);
                using (var ms = new MemoryStream(png))
                using (var tam = Image.FromStream(ms))
                    return new Bitmap(tam);
            }
#endif
        }

        /// <summary>Mở ảnh đính kèm (ảnh trong thư mục TepDinhKem) thành đối tượng Image, không khóa file.</summary>
        public static Image MoAnh(string tenTep)
        {
            if (string.IsNullOrEmpty(tenTep)) return null;
            string p = Path.Combine(NhaTroX.DAL.Db.ThuMucTep, tenTep);
            if (!File.Exists(p)) return null;
            using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read))
            using (var tam = Image.FromStream(fs))
                return new Bitmap(tam);
        }

        public static void HienAnh(string tieuDe, Image anh)
        {
            if (anh == null) { Bao("Không có ảnh đính kèm."); return; }
            using (var f = new Form { Text = tieuDe, StartPosition = FormStartPosition.CenterParent, Size = new Size(Math.Min(anh.Width + 40, 900), Math.Min(anh.Height + 60, 700)) })
            {
                f.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = anh, SizeMode = PictureBoxSizeMode.Zoom });
                f.ShowDialog();
            }
        }

        public static string ChonAnh()
        {
            using (var d = new OpenFileDialog { Filter = "Ảnh (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|Tất cả|*.*", Title = "Chọn ảnh" })
                return d.ShowDialog() == DialogResult.OK ? d.FileName : null;
        }

        public static DataTable BangTuDanhSach<T>(IEnumerable<T> ds, params string[] cotVaTieuDe)
        {
            // cotVaTieuDe: "TenThuocTinh=Tiêu đề"
            var dt = new DataTable();
            var props = new List<System.Reflection.PropertyInfo>();
            foreach (var ct in cotVaTieuDe)
            {
                var a = ct.Split('=');
                var p = typeof(T).GetProperty(a[0]);
                props.Add(p);
                Type t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                if (t == typeof(int)) t = typeof(long);
                dt.Columns.Add(a.Length > 1 ? a[1] : a[0], t);
            }
            foreach (var o in ds)
            {
                var r = dt.NewRow();
                for (int i = 0; i < props.Count; i++)
                {
                    object v = props[i].GetValue(o, null);
                    if (v is int) v = (long)(int)v;
                    r[i] = v ?? DBNull.Value;
                }
                dt.Rows.Add(r);
            }
            return dt;
        }
    }
}
