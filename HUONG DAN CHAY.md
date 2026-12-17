# Hướng dẫn chạy app Quản lý Nhà trọ X

App viết bằng C# WinForms trên .NET 11, dữ liệu lưu bằng SQLite. Có hai cách mở dự án:

- **Cách A:** Visual Studio 2022. Dễ nhất, chỉ cần bấm F5.
- **Cách B:** Visual Studio Code. Nhẹ hơn, chạy bằng lệnh trong terminal.

Cả hai cách đều cần **máy Windows 10/11**, vì WinForms chỉ chạy trên Windows. Lần build đầu tiên máy phải **có mạng** để tải 2 gói thư viện `Microsoft.Data.Sqlite` và `QRCoder`.

---

## Cách A – Visual Studio 2022

### 1. Cài đặt (làm một lần)

1. Tải **Visual Studio 2022 Community** (miễn phí) tại visualstudio.microsoft.com.
2. Trong bộ cài *Visual Studio Installer*, tích workload **.NET desktop development**. Workload này đã gồm .NET 11.
3. Bấm *Install* và chờ cài xong.

Nếu máy đã có Visual Studio 2022 nhưng thiếu workload này: mở *Visual Studio Installer* → *Modify* → tích **.NET desktop development** → *Modify*.

### 2. Mở dự án

1. Giải nén file zip, ví dụ ra `D:\NhaTroX`.
2. Mở Visual Studio → **Open a project or solution** → chọn file **`NhaTroX.sln`**.

### 3. Chạy

1. Bấm **F5**, hoặc nút ▶ **NhaTroX** trên thanh công cụ.
2. Lần đầu, Visual Studio tự tải gói NuGet rồi mới build, mất khoảng 1 phút.
3. Màn hình **Đăng nhập** hiện lên là xong.

Muốn chạy không gỡ lỗi (nhanh hơn): bấm **Ctrl + F5**.

---

## Cách B – Visual Studio Code

### 1. Cài đặt (làm một lần)

1. Cài **.NET 11 SDK** tại dotnet.microsoft.com/download/dotnet/11.0. Chọn bản **SDK, Windows x64**, không chọn *Runtime*.
2. Kiểm tra: mở *Command Prompt* hoặc *PowerShell*, gõ:
   ```
   dotnet --version
   ```
   Kết quả bắt đầu bằng `11.` là được.
3. Cài **Visual Studio Code** tại code.visualstudio.com.
4. Trong VS Code, mở mục **Extensions** (Ctrl + Shift + X) và cài **C# Dev Kit** của Microsoft. Extension *C#* sẽ tự cài kèm.

### 2. Mở dự án

1. Giải nén file zip.
2. VS Code → **File → Open Folder…** → chọn thư mục **`NhaTroX`**, tức thư mục chứa file `NhaTroX.sln` và `README.md`.
3. Nếu VS Code hỏi *"Do you trust the authors…"*, chọn **Yes, I trust the authors**.

### 3. Chạy bằng terminal (khuyên dùng)

Mở terminal bằng **Ctrl + `** (phím dưới Esc), gõ:

```
dotnet run --project NhaTroX
```

- Lần đầu, lệnh này tải gói thư viện và build, mất khoảng 1 phút.
- Từ lần sau, gõ lại đúng lệnh này là chạy.
- Muốn dừng app thì đóng cửa sổ app, hoặc bấm **Ctrl + C** trong terminal.

### 4. Chạy bằng F5 (để gỡ lỗi)

1. Bấm **F5**.
2. Nếu VS Code hỏi chọn trình gỡ lỗi, chọn **C#**.
3. Nếu hỏi chọn dự án, chọn **NhaTroX**.

---

## Tài khoản đăng nhập (dữ liệu giả lập)

| Vai trò | Tên đăng nhập | Mật khẩu |
|---|---|---|
| Chủ nhà trọ | `chutro` | `123456` |
| Khách thuê | `0900000001` … `0900000010` | `123456` |

Ví dụ: `0900000006` là khách phòng P203, đang nợ một phần hóa đơn tháng 11. Khách `0900000008` đã trả phòng.

---

## Dữ liệu nằm ở đâu

Ở lần chạy đầu tiên, app tự tạo các file sau, cạnh file `.exe`:

| File / thư mục | Nội dung |
|---|---|
| `nhatro_x.db` | CSDL SQLite chứa toàn bộ dữ liệu |
| `SaoKe_GiaLap_12-2026.csv` | File sao kê mẫu để demo chức năng *Đối soát, gạch nợ* |
| `TepDinhKem\` | Ảnh khách gửi: ảnh sự cố, ảnh biên lai |

Đường dẫn khi chạy ở chế độ Debug (cả hai cách):

```
NhaTroX\NhaTroX\bin\Debug\net11.0-windows\
```

Đường dẫn đầy đủ của file CSDL còn hiện ở thanh trạng thái phía dưới màn hình chủ trọ.

**Đưa dữ liệu về như ban đầu:** đăng nhập chủ trọ → tab **Danh mục, cài đặt** → **Khôi phục dữ liệu mẫu ban đầu**. Cách khác là tắt app rồi xóa file `nhatro_x.db`.

---

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `dotnet` không phải lệnh hợp lệ (*'dotnet' is not recognized…*) | Chưa cài .NET 11 **SDK**, hoặc cài xong chưa mở lại terminal. Cài SDK rồi đóng hết VS Code / terminal và mở lại |
| `NETSDK1045: The current .NET SDK does not support targeting .NET 11.0` | Máy đang dùng SDK cũ (6 hoặc 7). Cài thêm .NET 11 SDK |
| `Unable to load the service index for source https://api.nuget.org…` hoặc `NU1101` | Không tải được gói thư viện. Kiểm tra mạng, tắt VPN/proxy chặn, rồi chạy lại. Có thể gõ `dotnet restore NhaTroX` trước |
| Visual Studio báo thiếu *Windows Forms* hoặc *Microsoft.NET.Sdk.WindowsDesktop* | Chưa cài workload **.NET desktop development**. Xem mục A.1 |
| Chạy trên macOS/Linux báo lỗi | WinForms chỉ chạy trên Windows |
| *The process cannot access the file … nhatro_x.db* khi xóa CSDL | App đang mở. Tắt app rồi xóa lại |
| Chữ tiếng Việt bị lỗi trong file .csv khi mở bằng Excel | File báo cáo xuất ra đã có BOM UTF-8. Với file sao kê, mở bằng Excel qua *Data → From Text/CSV*, chọn mã hóa UTF-8 |

Nếu gặp lỗi khác khi build: copy nguyên văn đoạn lỗi (trong cửa sổ *Error List* của Visual Studio, hoặc trong terminal của VS Code) để nhờ sửa.

---

## Cấu trúc thư mục

```
NhaTroX\
├─ NhaTroX.sln            ← mở file này bằng Visual Studio
├─ README.md              ← mô tả app, bảng UC, nguồn số liệu (thật / giả lập)
├─ HUONG_DAN_CHAY.md      ← hướng dẫn cách chạy project
└─ NhaTroX\               ← mã nguồn (thư mục chạy lệnh dotnet run --project NhaTroX)
   ├─ NhaTroX.csproj
   ├─ Program.cs
   ├─ Models\  DAL\  BLL\  GUI\
```