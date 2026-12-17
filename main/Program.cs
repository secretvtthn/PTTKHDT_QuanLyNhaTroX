using System;
using System.Windows.Forms;
using NhaTroX.DAL;
using NhaTroX.GUI;

namespace NhaTroX
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
#if !MONO
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
#endif
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Tạo CSDL và nạp dữ liệu giả lập ở lần chạy đầu tiên
            Db.KhoiTao();

            while (true)
            {
                using (var dn = new FormDangNhap())
                {
                    if (dn.ShowDialog() != DialogResult.OK) return;
                    Form main;
                    if (dn.LaChuTro) main = new FormChuTro(dn.MaNguoiDung);
                    else main = new FormKhachThue(dn.MaNguoiDung);
                    Application.Run(main);
                    if (!PhienLamViec.DangXuat) return;   // đóng cửa sổ = thoát; bấm Đăng xuất = quay lại đăng nhập
                    PhienLamViec.DangXuat = false;
                }
            }
        }
    }

    internal static class PhienLamViec
    {
        public static bool DangXuat;
    }
}
