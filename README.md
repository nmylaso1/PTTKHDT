# Hệ thống Quản lý & Đánh giá Kết quả Rèn luyện Sinh viên — HCMUE

Đây là bản web demo cho đồ án môn **Phân tích Thiết kế Hướng đối tượng**, mô phỏng lại quy trình đánh giá điểm rèn luyện sinh viên tại Trường ĐH Sư phạm TP.HCM (theo Thông tư `16/2015/TT-BGDĐT` và QĐ `2000/QĐ-ĐHSP`).

Web làm bằng **ASP.NET Core (.NET 11)** và **HTML/CSS/JS thuần**, dữ liệu có sẵn hết trong file JSON nên mở lên là chạy test được luôn, không cần cài database hay tạo tài khoản.

---

## 1. Hướng dẫn tải về và chạy (từ đầu cho bạn nào chưa cài gì)

### Bước 1: Tải code về máy
Bạn chọn 1 trong 2 cách sau:
- **Cách 1 (Tải file nén):** Tải file `.zip` nhóm gửi (hoặc bấm **Code → Download ZIP** trên GitHub), xong chuột phải chọn **Extract All...** để giải nén ra một thư mục (ví dụ `D:\PTTKHDT`).
- **Cách 2 (Dùng Git):**
  ```powershell
  git clone <link-repo-github>
  cd PTTKHDT
  ```

### Bước 2: Mở thư mục dự án
Mở thư mục `PTTKHDT` vừa giải nén bằng một trong các cách dưới đây:
- **Visual Studio Code** (dễ dùng nhất): Mở VS Code → **File → Open Folder...** → chọn thư mục `PTTKHDT` → bấm `` Ctrl + ` `` để mở Terminal.
- **Visual Studio**: Mở file `HcmueDrl.csproj`.
- **Cách nhanh nhất khỏi mở IDE:** Vào thư mục `PTTKHDT` ngoài File Explorer, lát nữa chỉ cần nhấp đúp file `run.bat` là chạy.

### Bước 3: Cài .NET 11 SDK trước khi chạy
Project này chỉ cần cài **duy nhất .NET 11 SDK** thôi (chi tiết xem thêm trong [REQUIREMENTS.md](REQUIREMENTS.md)).

1. Mở Terminal / PowerShell lên gõ thử xem máy có sẵn chưa:
   ```powershell
   dotnet --version
   ```
   Nếu thấy hiện `11.x.x` là máy đã có rồi, nhảy thẳng xuống **Bước 4** luôn.
2. Nếu máy báo chưa có `dotnet` (hoặc bản cũ hơn 11), bạn cài theo 1 trong 2 cách:
   - **Cài nhanh bằng lệnh** (dán vào PowerShell):
     ```powershell
     winget install Microsoft.DotNet.SDK.11
     ```
   - **Hoặc tải file cài đặt từ Microsoft:**  
     Vào https://dotnet.microsoft.com/download/dotnet/11.0 → tải bản **SDK x64** cho Windows rồi chạy cài bình thường như các phần mềm khác.
3. **Lưu ý nhỏ:** Cài xong nhớ **tắt hẳn** PowerShell / VS Code rồi mở lại thì máy mới nhận lệnh `dotnet`.

> **Các thứ KHÔNG cần cài thêm:** Không cần cài Node.js, không cần cài thêm thư viện NuGet, cũng không cần cài SQL Server để chạy web demo này vì dữ liệu đã nằm sẵn trong `data/hcmue_drl_db.json`.

### Bước 4: Chạy web lên xem
- **Cách 1:** Nhấp đúp vào file **`run.bat`** trong thư mục dự án. Nó sẽ tự chạy server và bật trình duyệt lên ở địa chỉ `http://localhost:5099`.
- **Cách 2:** Nếu chạy bằng lệnh trong Terminal thì gõ:
  ```powershell
  dotnet run --urls http://localhost:5099
  ```
  Rồi mở Chrome/Edge/Cốc Cốc vào link: **`http://localhost:5099`**

*(Muốn tắt server thì bấm `Ctrl + C` trong cửa sổ đang chạy hoặc tắt cửa sổ `run.bat` đi là được.)*

---

## 2. Tài khoản mẫu để đăng nhập test

Mật khẩu chung của tất cả tài khoản đều là **`123456`**. Ở màn hình đăng nhập có sẵn nút **Đăng nhập qua tài khoản HCMUE** để bấm chọn nhanh, hoặc bạn tự gõ mã bên dưới:

| Vai trò | Mã đăng nhập | Tên | Dùng để test gì |
| :--- | :--- | :--- | :--- |
| **Sinh viên** | `50.01.104.160` | Nguyễn Thanh Thủy | Tự chấm điểm, up minh chứng, gửi khiếu nại, xem điểm |
| **Sinh viên (chưa nộp)** | `50.01.104.045` | Nguyễn Ngọc Minh Hiển | Phiếu đang là bản nháp, dùng để test lúc SV tự điền & nộp phiếu |
| **Ban cán sự lớp** | `50.01.104.027` | Nguyễn Tiến Đạt | Chấm điểm cấp lớp, lập biên bản họp lớp, xử lý phản hồi |
| **Cố vấn học tập** | `CB_CVHT_01` | TS. Trần Văn A | Kiểm tra minh chứng, duyệt điểm lớp `50.01.CNTT.C`, chuyển đơn lên Khoa |
| **Hội đồng Khoa** | `CB_KHOA_01` | PGS.TS. Nguyễn Văn An | Duyệt hồ sơ các lớp Khoa CNTT, giải quyết đơn khiếu nại Khoa |
| **P.CTCT-HSSV / Admin** | `CB_ADMIN_01` | TS. Nguyễn Quốc Bảo | Mở/đóng đợt, xem bộ tiêu chí, chốt & công bố QĐ, xem thống kê |

---

## 3. Một số trường hợp (Test Case) để chạy thử

Nhóm mình có thể chạy lần lượt mấy case này để kiểm tra xem các ràng buộc trong báo cáo đã chạy đúng chưa:

1. **Test 1 — Đăng nhập & F5 không bị mất trang:**
   - Thử nhập sai mật khẩu (`111111`) xem web có báo lỗi không.
   - Đăng nhập đúng bằng `50.01.104.045` / `123456`, bấm qua tab **Quản lý minh chứng** rồi nhấn **F5** → Web vẫn giữ nguyên ở tab đó chứ không bị văng về tab đầu.

2. **Test 2 — Tự chấm điểm & Bắt buộc minh chứng (RB8, RB9):**
   - Dùng tài khoản **Nguyễn Ngọc Minh Hiển** (`50.01.104.045`).
   - Ở tab **Tự đánh giá rèn luyện**, nhập điểm `> 0` cho một mục có chữ **Bắt buộc MC** (ví dụ `TC01.2.1`) mà chưa đính kèm file, xong bấm **Gửi phiếu đánh giá** → Web sẽ chặn lại và báo đang thiếu minh chứng ở mục đó.
   - Bấm **Đính kèm**, thử chọn file `.txt` hoặc file nặng hơn 5 MB → Web báo lỗi định dạng/dung lượng. Chọn lại file `.pdf`/`.jpg`/`.png` ≤ 5 MB rồi nộp lại là qua.

3. **Test 3 — Giới hạn trần điểm từng mục & Điểm trừ:**
   - Trong bảng chấm của SV, thử nhập nhiều mục con trong Mục 1 cộng lại lớn hơn 20 (ví dụ `TC01.2.1 = 15` và `TC01.3.2 = 10`) → Dòng tổng của Mục 1 tự động giữ tối đa là **20.00** chứ không bị lố.
   - Thử tích thêm một mục bị trừ điểm (VD: *Vi phạm nội quy học đường `-3`*) → Tổng điểm tự trừ theo đúng quy định.

4. **Test 4 — Cấp lớp chấm, ghi lý do & lập biên bản họp lớp (RB10, RB11):**
   - Đăng nhập tài khoản **CVHT** (`CB_CVHT_01`).
   - Qua tab **Chấm & Duyệt cấp lớp**, sửa điểm của SV `50.01.104.160` khác với điểm SV tự chấm nhưng **bỏ trống ô Ghi chú điều chỉnh**, bấm **Lưu điểm tạm** → Web sẽ báo lỗi bắt nhập lý do (RB10).
   - Qua tab **Biên bản họp lớp**: thử nhập `Số SV có mặt + Số SV vắng mặt` khác sĩ số lớp (`45`) → Web báo lỗi (RB11). Nhập đúng tổng `= 45` và tỷ lệ đồng thuận `> 50%` (VD: `93.3%`) rồi lưu, sau đó quay lại duyệt phiếu cấp lớp.

5. **Test 5 — Khiếu nại ở lớp vs. Chuyển lên Khoa:**
   - Đăng nhập **SV** (`50.01.104.160`), vào tab **Khiếu nại & Phản hồi**, chọn tiêu chí, đính kèm file minh chứng bổ sung và gửi đơn.
   - Đăng nhập **CVHT** (`CB_CVHT_01`), vào tab **Xử lý phản hồi lớp**:
     - Nếu CVHT chọn **Chấp nhận** hoặc **Từ chối** ngay tại lớp thì đơn kết thúc ở đây, **không hiện lên bên Khoa**.
     - Nếu chọn **Chuyển lên Hội đồng Khoa**, đơn sẽ chuyển qua trang của Khoa (`CB_KHOA_01`) để Khoa vào xử lý và cập nhật lại điểm.

6. **Test 6 — Khoa duyệt & Trường chốt công bố (RB12):**
   - Đăng nhập **Hội đồng Khoa** (`CB_KHOA_01`) → tab **Thẩm định & Duyệt cấp Khoa** → duyệt lớp.
   - Đăng nhập **Admin** (`CB_ADMIN_01`) → tab **Xét duyệt cấp Trường & Công bố** → nhập số Quyết định và bấm chốt công bố → Qua lại tài khoản SV vào tab **Tra cứu kết quả** sẽ thấy điểm chính thức và xếp loại.

> **Mẹo khi test xong muốn reset lại từ đầu:** Đăng nhập tài khoản Admin (`CB_ADMIN_01`), vào tab **Thống kê & Nhật ký** rồi bấm nút **Khôi phục dữ liệu mẫu ban đầu**.

---

## 4. Trong thư mục code có gì?

- `Program.cs`: Backend API (xử lý đăng nhập, chấm điểm 4 cấp, kiểm tra ràng buộc RB1–RB12).
- `Models/Entities.cs`: Các class dữ liệu (11 bảng nghiệp vụ + bảng nhật ký).
- `Services/DatabaseService.cs`: Đọc/ghi file JSON, tính điểm theo cây tiêu chí và tạo dữ liệu mẫu.
- `data/hcmue_drl_db.json`: File lưu dữ liệu mẫu (tự cập nhật khi bạn thao tác trên web).
- `database/hcmue_drl_sqlserver.sql`: Script tạo bảng SQL Server (dùng để import vào SSMS nếu cần chạy trên SQL Server).
- `wwwroot/`: Code giao diện web (`index.html`, `css/app.css`, `js/app.js`, `images/logo-hcmue.png`).
- `run.bat` & `REQUIREMENTS.md`: File chạy nhanh trên Windows và ghi chú phần mềm cần cài.
