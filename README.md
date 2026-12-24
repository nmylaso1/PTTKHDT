HỆ THỐNG QUẢN LÝ & ĐÁNH GIÁ KẾT QUẢ RÈN LUYỆN SINH VIÊN - HCMUE
Link GitHub dự án: https://github.com/nmylaso1/PTTTKHDT

1. HƯỚNG DẪN TẢI VỀ VÀ CHẠY (CHO BẠN NÀO CHƯA CÀI GÌ)

Bước 1: Tải code về máy
Bạn chọn 1 trong 2 cách sau:
- Cách 1 (Tải file nén): Vào link GitHub https://github.com/nmylaso1/PTTTKHDT bấm nút Code -> Download ZIP (hoặc tải file .zip nhóm gửi), xong chuột phải vào file đó chọn Extract All để giải nén ra một thư mục (ví dụ D:\PTTTKHDT).
- Cách 2 (Dùng Git): Mở PowerShell gõ:
  git clone https://github.com/nmylaso1/PTTTKHDT.git
  cd PTTTKHDT

Bước 2: Cài .NET 11 SDK trước khi chạy
Project này chỉ cần cài duy nhất .NET 11 SDK (chi tiết xem thêm trong file REQUIREMENTS.md).

1) Mở Terminal hoặc PowerShell lên gõ thử xem máy có sẵn chưa:
   dotnet --version
   Nếu thấy hiện 11.x.x là máy có sẵn rồi, qua thẳng Bước 3 luôn.

2) Nếu máy báo chưa có lệnh dotnet (hoặc bản cũ hơn 11), cài .NET 11 SDK theo 1 trong 2 cách:
   - Cài nhanh bằng lệnh (dán vào PowerShell):
     winget install Microsoft.DotNet.SDK.11
   - Hoặc tải file cài đặt trực tiếp từ Microsoft:
     Vào link https://dotnet.microsoft.com/download/dotnet/11.0 rồi tải bản SDK x64 cho Windows về cài bình thường.

3) Lưu ý: Cài xong nhớ tắt hẳn PowerShell / VS Code rồi mở lại thì máy mới nhận lệnh dotnet.

(Không cần cài thêm Node.js. Mặc định dự án kết nối SQL Server LocalDB theo chuỗi cấu hình trong appsettings.json; khi chạy lên hệ thống tự tạo database HCMUE_DRL và nạp dữ liệu mẫu. Nếu dùng SQL Server / SSMS riêng chỉ cần sửa lại Server=... trong appsettings.json.)

Bước 3: Mở thư mục dự án
Bạn có thể mở thư mục PTTTKHDT vừa giải nén bằng:
- Visual Studio Code (dễ dùng nhất): Mở VS Code -> File -> Open Folder -> chọn thư mục PTTTKHDT -> bấm Ctrl + ~ để mở Terminal.
- Visual Studio: Mở file HcmueDrl.csproj.
- Hoặc không cần mở phần mềm gì hết: vào thẳng thư mục PTTTKHDT ngoài File Explorer, lát nhấp đúp file run.bat là chạy.

Bước 4: Chạy web lên xem
- Cách 1 (Nhanh nhất): Nhấp đúp vào file run.bat trong thư mục dự án. Nó sẽ tự chạy server và mở trình duyệt lên ở địa chỉ http://localhost:5099.
- Cách 2 (Chạy bằng lệnh trong Terminal): Gõ lệnh:
  dotnet run --urls http://localhost:5099
  Xong mở trình duyệt (Chrome, Edge, Cốc Cốc...) vào địa chỉ: http://localhost:5099

Muốn tắt server thì bấm Ctrl + C trong cửa sổ đang chạy hoặc tắt cửa sổ run.bat đi là được.


2. TÀI KHOẢN MẪU ĐỂ ĐĂNG NHẬP TEST

Mật khẩu chung của tất cả tài khoản đều là: 123456
Bạn chọn đúng vai trò ở màn hình đăng nhập rồi nhập mã đăng nhập (hoặc email) tương ứng bên dưới:

- Sinh viên: 50.01.104.160 (Nguyễn Thanh Thủy) -> Dùng để test SV tự chấm điểm, up minh chứng, gửi khiếu nại, xem điểm.
- Sinh viên chưa nộp: 50.01.104.045 (Nguyễn Ngọc Minh Hiển) -> Phiếu đang là bản nháp, dùng để test lúc SV tự điền và nộp phiếu.
- Ban cán sự lớp: 50.01.104.027 (Nguyễn Tiến Đạt) -> Chấm điểm cấp lớp, lập biên bản họp lớp, xử lý phản hồi.
- Cố vấn học tập: CB_CVHT_01 (TS. Trần Văn A) -> Kiểm tra minh chứng, duyệt điểm lớp 50.01.CNTT.C, xử lý hoặc chuyển đơn khiếu nại lên Khoa.
- Hội đồng Khoa: CB_KHOA_01 (PGS.TS. Nguyễn Văn An) -> Duyệt hồ sơ các lớp Khoa CNTT, giải quyết đơn khiếu nại Khoa.
- Phòng CTCT-HSSV / Admin: CB_ADMIN_01 (TS. Nguyễn Quốc Bảo) -> Mở/đóng đợt, xem bộ tiêu chí, chốt và công bố QĐ, xem thống kê.


3. MỘT SỐ TRƯỜNG HỢP (TEST CASE) ĐỂ CHẠY THỬ

Nhóm mình có thể chạy lần lượt mấy case dưới đây để kiểm tra xem các ràng buộc trong báo cáo chạy đúng chưa:

Test 1: Đăng nhập và F5 không bị mất trang
- Thử nhập sai mật khẩu (ví dụ 111111) xem web có báo lỗi không.
- Đăng nhập đúng bằng 50.01.104.045 / 123456, bấm qua tab Quản lý minh chứng rồi nhấn F5 -> Web vẫn giữ nguyên ở tab đó chứ không bị văng về tab đầu.

Test 2: Tự chấm điểm và Bắt buộc minh chứng (RB8, RB9)
- Dùng tài khoản Nguyễn Ngọc Minh Hiển (50.01.104.045).
- Ở tab Tự đánh giá rèn luyện, nhập điểm > 0 cho một mục có chữ Bắt buộc MC (ví dụ TC01.2.1) mà chưa đính kèm file, xong bấm Gửi phiếu đánh giá -> Web sẽ chặn lại và báo đang thiếu minh chứng ở mục đó.
- Bấm Đính kèm, thử chọn file .txt hoặc file nặng hơn 5 MB -> Web báo lỗi định dạng/dung lượng. Chọn lại file .pdf / .jpg / .png từ 5 MB trở xuống rồi nộp lại là qua.

Test 3: Giới hạn trần điểm từng mục và Điểm trừ
- Trong bảng chấm của SV, thử nhập nhiều mục con trong Mục 1 cộng lại lớn hơn 20 (ví dụ TC01.2.1 = 15 và TC01.3.2 = 10) -> Dòng tổng của Mục 1 tự động giữ tối đa là 20.00 chứ không bị lố.
- Thử tích thêm một mục bị trừ điểm (ví dụ Vi phạm nội quy học đường -3) -> Tổng điểm tự trừ theo đúng quy định.

Test 4: Cấp lớp chấm, ghi lý do và lập biên bản họp lớp (RB10, RB11)
- Đăng nhập tài khoản CVHT (CB_CVHT_01).
- Qua tab Chấm & Duyệt cấp lớp, sửa điểm của SV 50.01.104.160 khác với điểm SV tự chấm nhưng bỏ trống ô Ghi chú điều chỉnh, bấm Lưu điểm tạm -> Web báo lỗi bắt nhập lý do (RB10).
- Qua tab Biên bản họp lớp: thử nhập (Số SV có mặt + Số SV vắng mặt) khác sĩ số lớp (45) -> Web báo lỗi (RB11). Nhập đúng tổng = 45 và tỷ lệ đồng thuận > 50% (ví dụ 93.3%) rồi lưu, sau đó quay lại duyệt phiếu cấp lớp.

Test 5: Khiếu nại ở lớp vs. Chuyển lên Khoa
- Đăng nhập SV (50.01.104.160), vào tab Khiếu nại & Phản hồi, chọn tiêu chí, đính kèm file minh chứng bổ sung và gửi đơn.
- Đăng nhập CVHT (CB_CVHT_01), vào tab Xử lý phản hồi lớp:
  + Nếu CVHT chọn Chấp nhận hoặc Từ chối ngay tại lớp thì đơn kết thúc ở đây, không hiện lên bên Khoa.
  + Nếu chọn Chuyển lên Hội đồng Khoa, đơn sẽ chuyển qua trang của Khoa (CB_KHOA_01) để Khoa vào xử lý và cập nhật lại điểm.

Test 6: Khoa duyệt và Trường chốt công bố (RB12)
- Đăng nhập Hội đồng Khoa (CB_KHOA_01) -> tab Thẩm định & Duyệt cấp Khoa -> duyệt lớp.
- Đăng nhập Admin (CB_ADMIN_01) -> tab Xét duyệt cấp Trường & Công bố -> nhập số Quyết định và bấm chốt công bố -> Qua lại tài khoản SV vào tab Tra cứu kết quả sẽ thấy điểm chính thức và xếp loại.

Mẹo: Khi test xong muốn reset dữ liệu lại từ đầu thì đăng nhập tài khoản Admin (CB_ADMIN_01), vào tab Thống kê & Nhật ký rồi bấm nút Khôi phục dữ liệu mẫu ban đầu.


4. TRONG THƯ MỤC CODE CÓ GÌ?

- Program.cs: Backend API (xử lý đăng nhập, chấm điểm 4 cấp, kiểm tra ràng buộc RB1 - RB12).
- Models/Entities.cs: Các class dữ liệu (11 bảng nghiệp vụ + bảng nhật ký).
- Services/DatabaseService.cs: Kết nối SQL Server (tự tạo 12 bảng, nạp dữ liệu mẫu và đồng bộ dữ liệu qua Microsoft.Data.SqlClient).
- appsettings.json: Cấu hình chuỗi kết nối SQL Server (ConnectionStrings:DefaultConnection).
- database/hcmue_drl_sqlserver.sql: Script tạo 12 bảng SQL Server (dùng để import vào SSMS nếu muốn tự tạo thủ công).
- wwwroot/: Code giao diện web (index.html, css/app.css, js/app.js, images/logo-hcmue.png).
- run.bat và REQUIREMENTS.md: File chạy nhanh trên Windows và ghi chú phần mềm cần cài.
