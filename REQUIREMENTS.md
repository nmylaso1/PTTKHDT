# Yêu cầu cài đặt (Requirements)

Dự án **Cổng Quản lý & Đánh giá Kết quả Rèn luyện Sinh viên — HCMUE** được xây dựng bằng **ASP.NET Core (.NET 11)** và giao diện HTML/CSS/JS thuần, không dùng thêm thư viện ngoài.

---

## 1. Phần mềm bắt buộc cần cài

### 1.1. .NET 11 SDK
- **Yêu cầu:** `.NET SDK 11.0` trở lên (dự án target `net11.0` trong `HcmueDrl.csproj`).
- **Kiểm tra đã cài chưa** (mở PowerShell hoặc CMD):
  ```powershell
  dotnet --version
  ```
- **Cách cài đặt trên Windows:**
  - **Cách 1 (Khuyên dùng — dùng `winget`):**
    ```powershell
    winget install Microsoft.DotNet.SDK.11
    ```
  - **Cách 2 (Tải file cài đặt trực tiếp):**
    Truy cập trang chính thức của Microsoft và tải bản **SDK x64** cho hệ điều hành của bạn:  
    https://dotnet.microsoft.com/download/dotnet/11.0

> **Lưu ý:** Sau khi cài xong, hãy **đóng và mở lại** cửa sổ PowerShell / CMD để máy nhận lệnh `dotnet`.

### 1.2. Trình duyệt Web
- Google Chrome, Microsoft Edge, Cốc Cốc hoặc Firefox phiên bản mới.

---

## 2. Những thứ KHÔNG cần cài thêm
- **Không cần cài Node.js / npm** (Frontend viết bằng HTML/CSS/JS thuần trong `wwwroot/`).
- **Không cần cài SQL Server riêng** nếu máy đã có **SQL Server LocalDB** (có sẵn cùng Visual Studio hoặc SQL Server Express). Khi chạy lần đầu, hệ thống tự tạo database `HCMUE_DRL` và nạp sẵn dữ liệu mẫu. Nếu dùng SQL Server chính thức, chỉnh `ConnectionStrings:DefaultConnection` trong `appsettings.json`.

---

## 3. Phần mềm tùy chọn (nếu cần)
- **Git** (để clone hoặc cập nhật mã nguồn từ GitHub):
  ```powershell
  winget install Git.Git
  ```
- **Visual Studio Code** hoặc **Visual Studio 2022/2026** (để đọc/sửa code).
- **SQL Server & SSMS** (chỉ cần nếu muốn chạy script `database/hcmue_drl_sqlserver.sql` để nộp/demo CSDL quan hệ).

---

## 4. Cách chạy dự án sau khi cài xong
1. Mở thư mục dự án, nhấp đúp file **`run.bat`**  
   *hoặc* mở PowerShell tại thư mục dự án và chạy:
   ```powershell
   dotnet run --urls http://localhost:5099
   ```
2. Trình duyệt sẽ mở tại `http://localhost:5099`.
