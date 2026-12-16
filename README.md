# Hệ thống Quản lý & Đánh giá Kết quả Rèn luyện Sinh viên — HCMUE

Ứng dụng web mô phỏng đầy đủ quy trình đánh giá điểm rèn luyện tại Trường Đại học Sư phạm TP. Hồ Chí Minh (theo Thông tư `16/2015/TT-BGDĐT` và Quyết định `2000/QĐ-ĐHSP`), xây dựng trên **ASP.NET Core (.NET 11)** với **CSDL dựng sẵn** (không cần đăng ký tài khoản).

---

## 1. Cách chạy ứng dụng web

### Yêu cầu môi trường
- Đã cài đặt **.NET SDK** (trên máy hiện tại đã có `.NET 11.0.101`). Không cần cài Node.js hay SQL Server để chạy bản web demo vì dữ liệu đã được đóng gói sẵn trong `data/hcmue_drl_db.json`.

### Các bước chạy
1. Mở **PowerShell** hoặc **Command Prompt** tại thư mục dự án:
   ```powershell
   cd "c:\Users\akash\OneDrive\Tài liệu\GitHub\PTTKHDT"
   ```
2. Chạy lệnh khởi động web server:
   ```powershell
   dotnet run
   ```
3. Mở trình duyệt và truy cập địa chỉ hiển thị trên terminal (thường là `http://localhost:5000` hoặc `http://localhost:5xxx`).

> **Lưu ý:** Nếu muốn chỉ định cổng cố định (ví dụ `5099`), chạy:
> ```powershell
> dotnet run --urls http://localhost:5099
> ```
> Sau đó truy cập: `http://localhost:5099`

---

## 2. Tài khoản dùng thử có sẵn (Mật khẩu: `123456`)

Không cần đăng ký tài khoản. Trên màn hình đăng nhập có sẵn nút **Đăng nhập nhanh theo vai trò**, hoặc nhập thủ công:

| Vai trò | Mã đăng nhập | Họ tên | Quyền hạn chính |
| :--- | :--- | :--- | :--- |
| **Sinh viên** | `50.01.104.160` | Nguyễn Thanh Thủy | Tự đánh giá, tải minh chứng (RB8, RB9), gửi khiếu nại, tra cứu kết quả |
| **Ban cán sự lớp** | `50.01.104.027` | Nguyễn Tiến Đạt | Chấm & duyệt cấp lớp (RB10), lập biên bản họp lớp (RB11), xử lý phản hồi |
| **Cố vấn học tập** | `CB_CVHT_01` | TS. Trần Văn A | Kiểm tra minh chứng, duyệt điểm cấp lớp, lập biên bản họp lớp |
| **Hội đồng Khoa** | `CB_KHOA_01` | PGS.TS. Nguyễn Văn An | Thẩm định & duyệt hồ sơ các lớp thuộc Khoa CNTT, giải quyết khiếu nại |
| **P.CTCT-HSSV / Admin** | `CB_ADMIN_01` | TS. Nguyễn Quốc Bảo | Quản lý đợt (RB1), xem bộ tiêu chí (RB6), chốt & công bố QĐ cấp Trường (RB12), thống kê & nhật ký |

---

## 3. Cấu trúc thư mục chính

- `Program.cs`: Backend Minimal API (xử lý đăng nhập, luồng chấm điểm 4 cấp, kiểm tra ràng buộc RB1–RB12, QN01–QN08).
- `Models/Entities.cs`: Định nghĩa 11 bảng thực thể + bảng nhật ký thao tác.
- `Services/DatabaseService.cs`: Quản lý đọc/ghi CSDL và khởi tạo dữ liệu mẫu.
- `data/hcmue_drl_db.json`: File CSDL JSON dựng sẵn (tự động cập nhật khi thao tác trên web; có nút **Khôi phục dữ liệu mẫu** trong trang Thống kê của Admin).
- `database/hcmue_drl_sqlserver.sql`: Script SQL Server đầy đủ 11 bảng + `CHECK/UNIQUE` constraints dùng để import vào SSMS nếu cần nộp kèm báo cáo.
- `wwwroot/`: Giao diện HTML/CSS/JS thuần theo phong cách cổng thông tin học vụ HCMUE.
