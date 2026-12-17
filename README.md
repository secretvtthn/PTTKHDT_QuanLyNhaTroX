# Demo phần mềm Quản lý Nhà trọ X (WinForms)

Đây là ứng dụng demo cho tiểu luận "Hệ thống Quản lý Nhà trọ X", học phần Phân tích thiết kế hướng đối tượng.

- Ứng dụng hiện thực đủ **10 Use-Case hệ thống** ở Bảng 2.7 và **12 lớp thực thể** ở Bảng 2.18 của báo cáo Chương 2.
- Kiến trúc 3 tầng gồm GUI → BLL → DAL. Dữ liệu lưu trong CSDL SQLite.

## 1. Cách chạy

**Yêu cầu:** Windows 10/11 và Visual Studio 2022 (workload *.NET desktop development*, có sẵn .NET 11).

**Các bước:**

1. Giải nén, mở `NhaTroX.sln`.
2. Lần đầu build, Visual Studio tự tải 2 gói NuGet:
   - `Microsoft.Data.Sqlite`: CSDL.
   - `QRCoder`: vẽ ảnh mã QR.
   
   Máy cần có mạng ở bước này.
3. Bấm **F5**.

**Lần chạy đầu tiên:** ứng dụng tự tạo file `nhatro_x.db` cạnh file `.exe` (thư mục `bin\Debug\net11.0-windows\`) và nạp dữ liệu giả lập. Cùng lúc, nó tạo file sao kê mẫu `SaoKe_GiaLap_12-2026.csv`.

**Muốn làm lại từ đầu:**
- vào tab *Danh mục, cài đặt* → *Khôi phục dữ liệu mẫu ban đầu*;
- hoặc xóa file `nhatro_x.db`.

**Tài khoản demo (giả lập):**

| Vai trò | Tên đăng nhập | Mật khẩu | Ghi chú |
|---|---|---|---|
| Chủ nhà trọ | `chutro` | `123456` | |
| Khách thuê | `0900000001` … `0900000010` | `123456` | Số cuối là thứ tự khách |

Khách `0900000008` (P303) đã trả phòng. Khách mới lập hợp đồng trong app nhận tên đăng nhập là SĐT, mật khẩu tạm là 6 số cuối CCCD.

## 2. Use-Case ↔ màn hình ↔ mã nguồn

| Mã UC | Tên UC (Bảng 2.7) | Tác nhân | Màn hình | Lớp nghiệp vụ (BLL) |
|---|---|---|---|---|
| UC01 | QuanLyDanhMucPhong | Chủ trọ | Tab *Phòng trọ* | `PhongService` |
| UC02 | LapHopDongThuePhong (+ GhiNhanDatCoc, TraCuuHopDong) | Chủ trọ | Tab *Đặt cọc, hợp đồng* | `HopDongService` |
| UC03 | GhiNhanChiSoDienNuoc | Chủ trọ | Tab *Chỉ số điện nước* | `ChiSoService` |
| UC04 | LapVaXuatHoaDonThang (+ TaoMaVietQR) | Chủ trọ | Tab *Hóa đơn tháng* | `HoaDonService`, `VietQR` |
| UC05 | ThanhToanHoaDonQR | Khách thuê | Cổng khách thuê → *Hóa đơn và thanh toán* | `ThanhToanService` |
| UC06 | DoiSoatVaGachNo | Chủ trọ | Tab *Đối soát, gạch nợ* | `ThanhToanService` |
| UC07 | GuiPhieuYeuCauBaoTri | Khách thuê | Cổng khách thuê → *Yêu cầu bảo trì* | `BaoTriService` |
| UC08 | XuLyYeuCauBaoTri | Chủ trọ | Tab *Bảo trì* | `BaoTriService` |
| UC09 | ThanhLyHopDong | Chủ trọ | Tab *Thanh lý hợp đồng* | `ThanhLyService` |
| UC10 | ThongKeDoanhThuCongNo | Chủ trọ | Tab *Thống kê* | `ThongKeService` |

Các dòng sự kiện phụ đều có xử lý trong code. Chú thích trong code ghi rõ số bảng/dòng tương ứng, ví dụ `// A2.1`. Cụ thể:

- **UC01:** A5.1 trùng mã phòng; A3.1 không xóa phòng đang thuê.
- **UC02:**
  - A4.1: phòng đã có phiếu cọc thì tự nạp thông tin khách;
  - A5.1: CCCD/SĐT thiếu, ngày kết thúc trước ngày bắt đầu.
- **UC03:** A4.1 chỉ số mới nhỏ hơn cũ thì tô đỏ, chặn lưu; A4.2 vượt 300% trung bình 3 tháng thì hỏi lại.
- **UC04:** A2.1 còn phòng chưa chốt thì chuyển sang tab chỉ số; A4.1 nút tạo lại mã QR.
- **UC05:** A4.1 khiếu nại số liệu. Chủ trọ xử lý ở tab *Hóa đơn tháng* → *Xử lý khiếu nại*.
- **UC06:** A4.1 chuyển thiếu thì chuyển sang "Thanh toán một phần" và gửi nhắc nợ.
- **UC07:** A4.1 thiếu mô tả hoặc ảnh không phải .jpg/.png.
- **UC08:** A4.1 khách chịu phí thì tự cộng vào hóa đơn kỳ kế tiếp.
- **UC09:**
  - A5.1 vi phạm hạn báo trước thì mất cọc;
  - Bảng 2.5 A4: chi phí lớn hơn tiền cọc thì khách trả thêm.
- **UC10:** A4.1 kỳ không có dữ liệu.

## 3. Lớp thực thể (Bảng 2.18) ↔ bảng CSDL

12 lớp ở Bảng 2.18 nằm trong thư mục `Models/`, mỗi lớp là một bảng cùng tên. Lược đồ đầy đủ ở `DAL/LuocDo.cs`.

Ở bước thiết kế, app có **thêm** một số bảng và thuộc tính. Nên đưa phần này vào Chương 3 (thiết kế CSDL).

**Bảng thêm mới:**

| Bảng | Lý do |
|---|---|
| `DangKyDichVu` | Dịch vụ cố định từng hợp đồng đăng ký (wifi, rác, số xe) |
| `ChiTietHoaDon` | Hiện thực quan hệ HoaDon (0..*) – (1..*) DichVu; dùng cho "bảng kê chi tiết" ở UC05 |
| `GiaoDichNganHang` | Thực thể nghiệp vụ "Sao kê ngân hàng" (Bảng 2.6) để đối soát |
| `ThongBao` | Các bước "gửi thông báo cho khách thuê" trong UC04, 06, 08, 09 |

**Thuộc tính thêm vào lớp cũ:**

| Lớp | Thuộc tính thêm |
|---|---|
| `HoaDon` | `TienDienNuoc` ở Bảng 2.18 tách thành `TienDien` + `TienNuoc`. Thêm `PhuPhi`, `NoiDungCK`, `HanThanhToan`, `KhieuNai`, `AnhBienLai` |
| `HopDongThue` | `DonGiaDien`, `DonGiaNuoc`, `ChiSoDienDau`, `ChiSoNuocDau` (Bảng 2.9 bước 4) |
| `PhieuYeuCauBaoTri` | `TieuDe`, `MucDo`, `LichHen`, `NguoiSua`, `DoiTuongChiuPhi`, `NgayHoanThanh` (Bảng 2.14–2.15) |
| `ChuTro`, `KhachThue` | Tên đăng nhập, mật khẩu (băm SHA-256). `ChuTro` thêm `MaBIN` (mã ngân hàng theo chuẩn VietQR) |

## 4. Số liệu: đâu là thật, đâu là giả lập

Báo cáo Chương 1–2 **không có số liệu cụ thể** về phòng, giá hay khách thuê. Vì vậy app tách rõ 3 nhóm sau.

### 4.1. Lấy từ báo cáo

| Nội dung | Nguồn |
|---|---|
| Danh sách 10 UC, 12 lớp và thuộc tính chính | Bảng 2.7, 2.18 |
| Chốt chỉ số ngày 25–28; thu tiền ngày 01–05 tháng sau | Bảng 2.2, 2.3 |
| Tiền cọc thường bằng 1 tháng tiền phòng | Bảng 2.1 |
| Báo trước tối thiểu 30 ngày; trả phòng không báo trước đúng hạn thì mất cọc | Bảng 2.5 |
| Chỉ số mới ≥ chỉ số cũ; cảnh báo khi vượt 300% trung bình 3 tháng | Bảng 2.10 |
| Nội dung chuyển khoản dạng `NTX P101 HD202611` | Bảng 2.11 |
| Trạng thái phòng, hóa đơn, phiếu bảo trì; mức độ ưu tiên; bên chịu phí | Bảng 2.8–2.16 |
| Công thức hoàn cọc | Bảng 2.16 |
| Ảnh đính kèm .jpg/.png | Bảng 2.14 |
| Tên 3 loại phòng ví dụ: phòng đơn, phòng có gác, phòng máy lạnh | Bảng 2.18 |
| Các dịch vụ: điện, nước, Wifi, rác, giữ xe | Bảng 2.2, 2.18 |

### 4.2. Dữ liệu giả lập

Nhóm tự đặt các số liệu này để demo. **Không phải số liệu khảo sát.**

| Nội dung | Giá trị giả lập |
|---|---|
| Quy mô | 12 phòng, 3 tầng (P101–P304) |
| Giá thuê | Phòng đơn 2.500.000 đ (16 m²); có gác 3.000.000 đ (20 m²); máy lạnh 3.500.000 đ (22 m²) |
| Điện, nước | Điện 3.500 đ/kWh; nước 20.000 đ/m³ |
| Phí cố định | Wifi 100.000 đ/phòng; rác 30.000 đ/phòng; giữ xe 100.000 đ/xe |
| Khách thuê | 11 người, tên tự đặt; CCCD `0000000000xx` và SĐT `09000000xx` là số giả |
| Lịch sử | Chỉ số, hóa đơn, thanh toán từ kỳ 08/2026 đến 11/2026; 4 phiếu bảo trì; 1 phiếu cọc (P104); 1 hợp đồng đã thanh lý (P303) |
| Tài khoản nhận tiền | Vietcombank, mã BIN `970436` (mã công khai của ngân hàng). **Số tài khoản `0000000000` là giả**, nên mã QR không chuyển tiền thật được |
| Sao kê | File `SaoKe_GiaLap_12-2026.csv` gồm 3 giao dịch giả |

Ảnh đính kèm các phiếu bảo trì mẫu là ảnh xám có chữ "Ảnh minh họa sự cố (giả lập)".

Các số tiền trong dữ liệu mẫu được tạo bằng chính các hàm nghiệp vụ của app, nên luôn khớp với cách app tính (`DAL/DuLieuGiaLap.cs`).

**Muốn dùng số liệu khảo sát thật:** sửa trong app (tab *Danh mục*, *Phòng trọ*) hoặc sửa file `DAL/DuLieuGiaLap.cs` rồi khôi phục dữ liệu mẫu.

### 4.3. Quy ước demo (báo cáo chưa quy định – nhóm nên xác nhận hoặc ghi vào Chương 3)

| Quy ước | Cách app làm |
|---|---|
| Hạn thanh toán | Ngày 05 tháng sau kỳ (suy từ khoảng thu tiền 01–05) |
| Tiền phòng mỗi kỳ | Tính đủ 1 tháng |
| Thanh lý giữa tháng | Tiền phòng và phí cố định lẻ ngày = giá tháng × số ngày / 30, làm tròn đến 1.000 đ |
| Khấu trừ cọc khi thanh lý | Trừ vào các hóa đơn còn nợ theo thứ tự cũ trước, ghi thành phiếu thanh toán "Khấu trừ tiền cọc" |
| Lợi nhuận ròng (UC10) | Thực thu + Tiền cọc bị mất − Chi phí bảo trì chủ trọ chịu. Báo cáo chưa có các khoản chi khác |
| Thực thu theo kỳ | Tính theo kỳ của hóa đơn, không theo ngày nhận tiền |

## 5. Giới hạn của bản demo

Ứng dụng là bản chạy trên một máy (WinForms + SQLite), chưa phải hệ thống web. Hai cổng **Chủ trọ** và **Khách thuê** dùng chung một ứng dụng, phân biệt bằng tài khoản đăng nhập.

**VietQR:**
- App tự tạo chuỗi VietQR theo chuẩn EMVCo/NAPAS, có số tiền và nội dung, rồi vẽ thành ảnh QR ngay trên máy.
- App **không** kết nối ngân hàng. Bước "nhận webhook xác nhận tự động" ở Bảng 2.12 được thay bằng: chủ trọ nhập file sao kê (.csv), hệ thống tự đối chiếu theo nội dung chuyển khoản, rồi chủ trọ xác nhận gạch nợ.

**Kiểm thử:** Code đã được biên dịch và chạy thử bằng Mono trên Linux. Đã chạy kịch bản kiểm tra cả 10 UC và các dòng phụ, và chụp màn hình giao diện. Riêng bản build .NET 8 cần mở bằng Visual Studio trên Windows; nếu gặp lỗi khi build, chụp màn hình lỗi để sửa.

## 6. Kịch bản demo gợi ý (khoảng 7 phút)

**Phần chủ trọ** (đăng nhập `chutro` / `123456`):

1. **Phòng trọ:** xem 12 phòng, 4 trạng thái. Thử xóa P101 để thấy dòng phụ A3.1.
2. **Đặt cọc, hợp đồng:** chọn phiếu cọc PC0011 (P104) → *Lập hợp đồng từ phiếu cọc*. Thông tin khách tự nạp (A4.1). App cấp tài khoản cho khách và hiện bản in hợp đồng.
3. **Hóa đơn tháng:** chọn kỳ 12/2026 → *Lập dự thảo*. App báo các phòng chưa chốt (A2.1) và chuyển sang tab chỉ số.
4. **Chỉ số điện nước:**
   - Nhập chỉ số mới. Thử một số nhỏ hơn chỉ số cũ để thấy ô tô đỏ (A4.1).
   - Thử một số rất lớn để thấy cảnh báo đột biến (A4.2).
   - Lưu.
5. Quay lại **Hóa đơn tháng** → *Lập dự thảo* → *Phát hành*.
   - P202 có thêm phụ phí 150.000 đ từ phiếu bảo trì khách chịu (UC08 A4.1).
   - Bấm *Xem chi tiết, mã QR*.
6. **Đối soát, gạch nợ:** *Nhập file sao kê* (chọn `SaoKe_GiaLap_12-2026.csv`) → *Đối chiếu tự động* → chọn dòng khớp → *Xác nhận gạch nợ*. Xem biên nhận.
7. **Bảo trì:** phiếu khẩn cấp BT0004 (P203) → *Tiếp nhận* → *Hoàn tất*, chọn "Khách thuê chịu".
8. **Thanh lý hợp đồng:** chọn hợp đồng P302 (còn nợ, đang khiếu nại) → *Tính thử*. Thấy công nợ lớn hơn tiền cọc nên khách phải trả thêm. Tích "vi phạm" để thấy mất cọc.
9. **Thống kê:** chọn Quý 4/2026 → *Xem báo cáo* → *Xuất CSV*.

**Phần khách thuê** (đăng nhập `0900000006` / `123456`, phòng P203):

- *Hóa đơn và thanh toán:* xem bảng kê, mã QR, số tiền còn thiếu → *Xác nhận đã chuyển khoản* → *Khiếu nại số liệu*.
- *Yêu cầu bảo trì:* tạo phiếu mới, kèm ảnh .jpg/.png.
- *Thông báo:* xem thông báo hóa đơn, nhắc nợ, tiến độ bảo trì.

## 7. Cấu trúc thư mục

```
NhaTroX.sln
NhaTroX/
  Program.cs            Điểm vào: tạo CSDL, đăng nhập, mở màn hình theo vai trò
  Models/               12 lớp thực thể (Bảng 2.18) + lớp phụ
  DAL/Db.cs             Kết nối SQLite, giao dịch, ánh xạ đối tượng <-> bảng
  DAL/LuocDo.cs         Câu lệnh tạo bảng (CSDL quan hệ)
  DAL/DuLieuGiaLap.cs   Dữ liệu giả lập
  BLL/                  Nghiệp vụ theo từng UC (PhongService, HopDongService, ...)
  GUI/                  Giao diện WinForms (viết bằng code, không dùng Designer)
```
