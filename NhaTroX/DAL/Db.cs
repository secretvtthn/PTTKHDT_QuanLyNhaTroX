using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Reflection;
#if MONO
using SqliteConnection = Mono.Data.Sqlite.SqliteConnection;
#else
using Microsoft.Data.Sqlite;
#endif

namespace NhaTroX.DAL
{
    /// <summary>
    /// Tầng truy cập dữ liệu (DAL). CSDL SQLite nằm trong 1 file "nhatro_x.db" cạnh file chạy.
    /// Lớp này gom các hàm dùng chung: mở kết nối, chạy câu lệnh, đọc dữ liệu thành đối tượng.
    /// </summary>
    public static class Db
    {
        public const string DINH_DANG_NGAY = "yyyy-MM-dd HH:mm:ss";

        public static string ThuMucChay { get { return AppDomain.CurrentDomain.BaseDirectory; } }
        public static string DuongDanDb { get { return Path.Combine(ThuMucChay, "nhatro_x.db"); } }
        public static string ThuMucTep
        {
            get
            {
                string p = Path.Combine(ThuMucChay, "TepDinhKem");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                return p;
            }
        }

        [ThreadStatic] private static DbConnection _ketNoiGiaoDich;
        [ThreadStatic] private static DbTransaction _giaoDich;

        private static DbConnection MoKetNoi()
        {
#if MONO
            var cn = new SqliteConnection("Data Source=" + DuongDanDb + ";Version=3;");
#else
            var cn = new SqliteConnection("Data Source=" + DuongDanDb);
#endif
            cn.Open();
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA foreign_keys = ON;";
                cmd.ExecuteNonQuery();
            }
            return cn;
        }

        /// <summary>Tạo CSDL nếu chưa có và nạp dữ liệu giả lập.</summary>
        public static void KhoiTao()
        {
            bool moi = !File.Exists(DuongDanDb);
            ThucThi(LuocDo.TAO_BANG);
            if (moi || DemSo("SELECT COUNT(*) FROM ChuTro") == 0)
                DuLieuGiaLap.Nap();
        }

        /// <summary>Xóa CSDL hiện tại và nạp lại dữ liệu giả lập ban đầu.</summary>
        public static void KhoiPhucDuLieuMau()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
#if !MONO
            SqliteConnection.ClearAllPools();
#endif
            if (File.Exists(DuongDanDb)) File.Delete(DuongDanDb);
            KhoiTao();
        }

        // ---------------- Giao dịch (transaction) ----------------

        public sealed class PhienGiaoDich : IDisposable
        {
            private bool _xong;
            internal PhienGiaoDich() { }
            public void XacNhan() { _giaoDich.Commit(); _xong = true; }
            public void Dispose()
            {
                if (!_xong && _giaoDich != null) _giaoDich.Rollback();
                if (_ketNoiGiaoDich != null) _ketNoiGiaoDich.Dispose();
                _giaoDich = null;
                _ketNoiGiaoDich = null;
            }
        }

        /// <summary>Bắt đầu giao dịch: mọi lệnh trong khối using dùng chung 1 giao dịch; gọi XacNhan() để lưu.</summary>
        public static PhienGiaoDich BatDauGiaoDich()
        {
            if (_ketNoiGiaoDich != null) throw new InvalidOperationException("Đang có giao dịch khác.");
            _ketNoiGiaoDich = MoKetNoi();
            _giaoDich = _ketNoiGiaoDich.BeginTransaction();
            return new PhienGiaoDich();
        }

        // ---------------- Chạy câu lệnh ----------------

        private static DbCommand TaoLenh(DbConnection cn, string sql, object[] thamSo)
        {
            var cmd = cn.CreateCommand();
            cmd.CommandText = sql;
            if (_giaoDich != null && cn == _ketNoiGiaoDich) cmd.Transaction = _giaoDich;
            if (thamSo != null)
            {
                for (int i = 0; i < thamSo.Length; i++)
                {
                    var p = cmd.CreateParameter();
                    p.ParameterName = "@p" + i;
                    p.Value = ChuyenGiaTriLuu(thamSo[i]);
                    cmd.Parameters.Add(p);
                }
            }
            return cmd;
        }

        private static object ChuyenGiaTriLuu(object v)
        {
            if (v == null) return DBNull.Value;
            if (v is DateTime) return ((DateTime)v).ToString(DINH_DANG_NGAY, CultureInfo.InvariantCulture);
            if (v is bool) return ((bool)v) ? 1L : 0L;
            if (v is int) return (long)(int)v;
            return v;
        }

        private static T DungKetNoi<T>(Func<DbConnection, T> viec)
        {
            if (_ketNoiGiaoDich != null) return viec(_ketNoiGiaoDich);
            using (var cn = MoKetNoi()) return viec(cn);
        }

        /// <summary>Chạy lệnh INSERT/UPDATE/DELETE; tham số viết @p0, @p1...</summary>
        public static int ThucThi(string sql, params object[] thamSo)
        {
            return DungKetNoi(cn => { using (var cmd = TaoLenh(cn, sql, thamSo)) return cmd.ExecuteNonQuery(); });
        }

        public static object GiaTri(string sql, params object[] thamSo)
        {
            return DungKetNoi(cn =>
            {
                using (var cmd = TaoLenh(cn, sql, thamSo))
                {
                    object v = cmd.ExecuteScalar();
                    return v == DBNull.Value ? null : v;
                }
            });
        }

        public static long DemSo(string sql, params object[] thamSo)
        {
            object v = GiaTri(sql, thamSo);
            return v == null ? 0 : Convert.ToInt64(v, CultureInfo.InvariantCulture);
        }

        /// <summary>Đọc kết quả truy vấn thành DataTable để hiển thị lên lưới.</summary>
        public static DataTable Bang(string sql, params object[] thamSo)
        {
            return DungKetNoi(cn =>
            {
                var dt = new DataTable();
                using (var cmd = TaoLenh(cn, sql, thamSo))
                using (var rd = cmd.ExecuteReader())
                {
                    for (int i = 0; i < rd.FieldCount; i++) dt.Columns.Add(rd.GetName(i), typeof(object));
                    while (rd.Read())
                    {
                        var row = dt.NewRow();
                        for (int i = 0; i < rd.FieldCount; i++) row[i] = rd.IsDBNull(i) ? DBNull.Value : rd.GetValue(i);
                        dt.Rows.Add(row);
                    }
                }
                // Đặt kiểu cột theo giá trị thật để lưới sắp xếp đúng
                var kq = dt.Clone();
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    Type t = null;
                    foreach (DataRow r in dt.Rows) if (r[c] != DBNull.Value) { t = r[c].GetType(); break; }
                    if (t == typeof(int)) t = typeof(long);
                    if (t == typeof(string) && LaCotNgay(dt, c)) t = typeof(DateTime);
                    kq.Columns[c].DataType = t ?? typeof(string);
                }
                foreach (DataRow r in dt.Rows)
                {
                    var nr = kq.NewRow();
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        object v = r[c];
                        if (v != DBNull.Value && kq.Columns[c].DataType == typeof(DateTime))
                            v = ChuyenGiaTriDoc(v, typeof(DateTime));
                        else if (v != DBNull.Value && v.GetType() != kq.Columns[c].DataType)
                            v = Convert.ChangeType(v, kq.Columns[c].DataType, CultureInfo.InvariantCulture);
                        nr[c] = v;
                    }
                    kq.Rows.Add(nr);
                }
                return kq;
            });
        }

        private static bool LaCotNgay(DataTable dt, int c)
        {
            bool coGiaTri = false;
            foreach (DataRow r in dt.Rows)
            {
                if (r[c] == DBNull.Value) continue;
                string s = r[c] as string;
                DateTime d;
                if (s == null || s.Length != DINH_DANG_NGAY.Length
                    || !DateTime.TryParseExact(s, DINH_DANG_NGAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return false;
                coGiaTri = true;
            }
            return coGiaTri;
        }

        // ---------------- Ánh xạ đối tượng <-> bảng ----------------

        /// <summary>Đọc danh sách đối tượng; tên cột trùng tên thuộc tính.</summary>
        public static List<T> DanhSach<T>(string sql, params object[] thamSo) where T : new()
        {
            return DungKetNoi(cn =>
            {
                var ds = new List<T>();
                using (var cmd = TaoLenh(cn, sql, thamSo))
                using (var rd = cmd.ExecuteReader())
                {
                    var props = new PropertyInfo[rd.FieldCount];
                    for (int i = 0; i < rd.FieldCount; i++)
                    {
                        var p = typeof(T).GetProperty(rd.GetName(i));
                        props[i] = (p != null && p.CanWrite) ? p : null;
                    }
                    while (rd.Read())
                    {
                        var o = new T();
                        for (int i = 0; i < rd.FieldCount; i++)
                        {
                            if (props[i] == null || rd.IsDBNull(i)) continue;
                            props[i].SetValue(o, ChuyenGiaTriDoc(rd.GetValue(i), props[i].PropertyType), null);
                        }
                        ds.Add(o);
                    }
                }
                return ds;
            });
        }

        public static T MotDong<T>(string sql, params object[] thamSo) where T : new()
        {
            var ds = DanhSach<T>(sql, thamSo);
            return ds.Count > 0 ? ds[0] : default(T);
        }

        private static object ChuyenGiaTriDoc(object v, Type kieu)
        {
            Type goc = Nullable.GetUnderlyingType(kieu) ?? kieu;
            if (goc == typeof(DateTime))
            {
                string s = Convert.ToString(v, CultureInfo.InvariantCulture);
                return DateTime.ParseExact(s, new[] { DINH_DANG_NGAY, "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None);
            }
            if (goc == typeof(bool)) return Convert.ToInt64(v, CultureInfo.InvariantCulture) != 0;
            if (goc == typeof(string)) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return Convert.ChangeType(v, goc, CultureInfo.InvariantCulture);
        }

        private static List<PropertyInfo> CotLuu(Type t)
        {
            var ds = new List<PropertyInfo>();
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                if (p.CanWrite && p.CanRead && p.Name != "Id") ds.Add(p);   // Id là khóa tự tăng
            return ds;
        }

        /// <summary>INSERT đối tượng vào bảng cùng tên (hoặc tên chỉ định).</summary>
        public static void Them(object o, string bang = null)
        {
            var props = CotLuu(o.GetType());
            var cot = new List<string>();
            var ts = new List<string>();
            var gt = new List<object>();
            for (int i = 0; i < props.Count; i++)
            {
                cot.Add(props[i].Name);
                ts.Add("@p" + i);
                gt.Add(props[i].GetValue(o, null));
            }
            ThucThi("INSERT INTO " + (bang ?? o.GetType().Name) + " (" + string.Join(",", cot) + ") VALUES (" + string.Join(",", ts) + ")", gt.ToArray());
        }

        /// <summary>UPDATE mọi cột của đối tượng theo khóa chính.</summary>
        public static void CapNhat(object o, string khoa, string bang = null)
        {
            var props = CotLuu(o.GetType());
            var gan = new List<string>();
            var gt = new List<object>();
            object giaTriKhoa = null;
            foreach (var p in props)
            {
                if (p.Name == khoa) { giaTriKhoa = p.GetValue(o, null); continue; }
                gan.Add(p.Name + "=@p" + gt.Count);
                gt.Add(p.GetValue(o, null));
            }
            gt.Add(giaTriKhoa);
            ThucThi("UPDATE " + (bang ?? o.GetType().Name) + " SET " + string.Join(",", gan) + " WHERE " + khoa + "=@p" + (gt.Count - 1), gt.ToArray());
        }

        /// <summary>Sinh mã kế tiếp dạng TIENTO + số (VD: HD0012) cho bảng có khóa là chuỗi.</summary>
        public static string MaMoi(string bang, string cotKhoa, string tienTo, int doDai = 4)
        {
            var ds = DanhSachChuoi("SELECT " + cotKhoa + " FROM " + bang + " WHERE " + cotKhoa + " LIKE @p0", tienTo + "%");
            int max = 0;
            foreach (var s in ds)
            {
                int n;
                if (int.TryParse(s.Substring(tienTo.Length), out n) && n > max) max = n;
            }
            return tienTo + (max + 1).ToString().PadLeft(doDai, '0');
        }

        public static List<string> DanhSachChuoi(string sql, params object[] thamSo)
        {
            return DungKetNoi(cn =>
            {
                var ds = new List<string>();
                using (var cmd = TaoLenh(cn, sql, thamSo))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) ds.Add(rd.IsDBNull(0) ? null : Convert.ToString(rd.GetValue(0), CultureInfo.InvariantCulture));
                return ds;
            });
        }
    }
}
