using System.Text.Json;
using HcmueDrl.Models;

namespace HcmueDrl.Services;

public class DatabaseService
{
    private readonly string _dbPath;
    private readonly object _lock = new();
    private DrlDatabase _db;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public DatabaseService(IWebHostEnvironment env)
    {
        var dataDir = Path.Combine(env.ContentRootPath, "data");
        Directory.CreateDirectory(dataDir);
        _dbPath = Path.Combine(dataDir, "hcmue_drl_db.json");

        if (File.Exists(_dbPath))
        {
            var json = File.ReadAllText(_dbPath);
            _db = JsonSerializer.Deserialize<DrlDatabase>(json, JsonOpts) ?? SeedDatabase();
        }
        else
        {
            _db = SeedDatabase();
            Save();
        }
    }

    public T Read<T>(Func<DrlDatabase, T> action)
    {
        lock (_lock)
        {
            return action(_db);
        }
    }

    public T Write<T>(Func<DrlDatabase, T> action)
    {
        lock (_lock)
        {
            var result = action(_db);
            Save();
            return result;
        }
    }

    public void ResetToSeed()
    {
        lock (_lock)
        {
            _db = SeedDatabase();
            Save();
        }
    }

    private void Save()
    {
        var json = JsonSerializer.Serialize(_db, JsonOpts);
        File.WriteAllText(_dbPath, json);
    }

    public static string TinhXepLoai(int diem)
    {
        if (diem >= 90) return "Xuất sắc";
        if (diem >= 80) return "Tốt";
        if (diem >= 65) return "Khá";
        if (diem >= 50) return "Trung bình";
        if (diem >= 35) return "Yếu";
        return "Kém";
    }

    public static HashSet<string> GetLeafTieuChiIds(IEnumerable<TieuChi> all)
    {
        var list = all.ToList();
        var parentIds = list.Where(t => !string.IsNullOrEmpty(t.MaTieuChiCha))
                            .Select(t => t.MaTieuChiCha!)
                            .ToHashSet();
        return list.Where(t => !parentIds.Contains(t.MaTieuChi))
                   .Select(t => t.MaTieuChi)
                   .ToHashSet();
    }

    private static DrlDatabase SeedDatabase()
    {
        var db = new DrlDatabase();

        // 1. Khoa
        db.Khoas.AddRange(new[]
        {
            new Khoa { MaKhoa = "CNTT", TenKhoa = "Khoa Công nghệ Thông tin" },
            new Khoa { MaKhoa = "TOAN", TenKhoa = "Khoa Toán - Tin học" },
            new Khoa { MaKhoa = "NGUVAN", TenKhoa = "Khoa Ngữ văn" }
        });

        // 2. Cán bộ
        db.CanBos.AddRange(new[]
        {
            new CanBo
            {
                MaCB = "CB_CVHT_01", HoTen = "TS. Trần Văn A", Email = "tranvana@hcmue.edu.vn",
                MatKhau = "123456", VaiTro = "CVHT", MaKhoa = "CNTT", ChucDanh = "Cố vấn học tập"
            },
            new CanBo
            {
                MaCB = "CB_CVHT_02", HoTen = "ThS. Lê Thị C", Email = "lethic@hcmue.edu.vn",
                MatKhau = "123456", VaiTro = "CVHT", MaKhoa = "CNTT", ChucDanh = "Cố vấn học tập"
            },
            new CanBo
            {
                MaCB = "CB_KHOA_01", HoTen = "PGS.TS. Nguyễn Văn An", Email = "nguyenvanan@hcmue.edu.vn",
                MatKhau = "123456", VaiTro = "KHOA", MaKhoa = "CNTT", ChucDanh = "Phó Chủ tịch Hội đồng Khoa CNTT"
            },
            new CanBo
            {
                MaCB = "CB_ADMIN_01", HoTen = "TS. Nguyễn Quốc Bảo", Email = "ctcthssv@hcmue.edu.vn",
                MatKhau = "123456", VaiTro = "ADMIN_CTSV", MaKhoa = null, ChucDanh = "Chuyên viên Phòng CTCT-HSSV / Thường trực HĐ Trường"
            }
        });

        // 3. Lớp
        db.Lops.AddRange(new[]
        {
            new Lop { MaLop = "50.01.CNTT.C", TenLop = "50.01.CNTT.C", Nganh = "Công nghệ Thông tin", SiSo = 45, MaKhoa = "CNTT", MaCVHT = "CB_CVHT_01" },
            new Lop { MaLop = "50.01.SPTIN.A", TenLop = "50.01.SPTIN.A", Nganh = "Sư phạm Tin học", SiSo = 42, MaKhoa = "CNTT", MaCVHT = "CB_CVHT_02" }
        });

        // 4. Sinh viên
        db.SinhViens.AddRange(new[]
        {
            new SinhVien { MaSV = "50.01.104.160", HoTen = "Nguyễn Thanh Thủy", Email = "5001104160@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.027", HoTen = "Nguyễn Tiến Đạt", Email = "5001104027@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.CNTT.C", IsBCS = true, ChucVuLop = "Lớp trưởng (BCS)" },
            new SinhVien { MaSV = "50.01.104.092", HoTen = "Lý Ngọc My", Email = "5001104092@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.045", HoTen = "Nguyễn Ngọc Minh Hiển", Email = "5001104045@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.012", HoTen = "Trần Minh Khôi", Email = "5001104012@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.201", HoTen = "Phạm Quỳnh Anh", Email = "5001104201@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.SPTIN.A", IsBCS = true, ChucVuLop = "Lớp trưởng (BCS)" },
            new SinhVien { MaSV = "50.01.104.202", HoTen = "Lê Minh Hoàng", Email = "5001104202@student.hcmue.edu.vn", MatKhau = "123456", MaLop = "50.01.SPTIN.A", IsBCS = false, ChucVuLop = "Sinh viên" }
        });

        // 5. Đợt đánh giá (RB1: NgayBD_SV <= NgayKT_SV <= NgayKT_Lop <= NgayKT_Khoa <= NgayCongBo)
        db.DotDanhGias.AddRange(new[]
        {
            new DotDanhGia
            {
                MaDot = "DOT2026_1",
                TenDot = "Đánh giá kết quả rèn luyện Học kỳ 1 năm học 2026-2027",
                HocKy = "Học kỳ 1", NamHoc = "2026-2027",
                NgayBD_SV = "2026-11-01", NgayKT_SV = "2026-12-22",
                NgayKT_Lop = "2026-12-26", NgayKT_Khoa = "2026-12-29", NgayCongBo = "2027-01-05",
                TrangThai = "DANG_MO"
            },
            new DotDanhGia
            {
                MaDot = "DOT2025_2",
                TenDot = "Đánh giá kết quả rèn luyện Học kỳ 2 năm học 2025-2026",
                HocKy = "Học kỳ 2", NamHoc = "2025-2026",
                NgayBD_SV = "2026-05-05", NgayKT_SV = "2026-05-20",
                NgayKT_Lop = "2026-05-30", NgayKT_Khoa = "2026-06-10", NgayCongBo = "2026-06-20",
                TrangThai = "DA_DONG"
            },
            new DotDanhGia
            {
                MaDot = "DOT2025_1",
                TenDot = "Đánh giá kết quả rèn luyện Học kỳ 1 năm học 2025-2026",
                HocKy = "Học kỳ 1", NamHoc = "2025-2026",
                NgayBD_SV = "2025-11-03", NgayKT_SV = "2025-11-18",
                NgayKT_Lop = "2025-11-28", NgayKT_Khoa = "2025-12-08", NgayCongBo = "2025-12-18",
                TrangThai = "DA_DONG"
            }
        });

        // 6. Bộ tiêu chí (RB6: tổng điểm tối đa các nhóm gốc = 100; nhóm cha = tổng con)
        db.TieuChis.AddRange(new[]
        {
            // Nhóm 1: 20đ
            new TieuChi { MaTieuChi = "TC01", TenTieuChi = "I. Đánh giá về ý thức tham gia học tập", MaTieuChiCha = null, DiemToiDa = 20, DiemMacDinh = 0, YeuCauMinhChung = false, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.1", TenTieuChi = "1.1. Tinh thần và thái độ trong học tập (đi học đầy đủ, đúng giờ, chuẩn bị bài tốt)", MaTieuChiCha = "TC01", DiemToiDa = 4, DiemMacDinh = 0, YeuCauMinhChung = false, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.1.1", TenTieuChi = "Vào lớp học đúng giờ, tham gia các giờ học đầy đủ", MaTieuChiCha = "TC01.1", DiemToiDa = 2, DiemMacDinh = 2, YeuCauMinhChung = false, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.1.2", TenTieuChi = "Chuẩn bị bài tốt, ý thức nghiêm túc trong giờ học và thi cử", MaTieuChiCha = "TC01.1", DiemToiDa = 2, DiemMacDinh = 2, YeuCauMinhChung = false, ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.2", TenTieuChi = "1.2. Tham gia các hoạt động học thuật, CLB học thuật, nghiên cứu khoa học (NCKH)", MaTieuChiCha = "TC01", DiemToiDa = 6, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.3", TenTieuChi = "1.3. Kết quả học tập học kỳ (Xuất sắc: 10đ, Giỏi: 8đ, Khá: 6đ, TB: 4đ, Yếu: 0đ)", MaTieuChiCha = "TC01", DiemToiDa = 10, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 3 },

            // Nhóm 2: 25đ
            new TieuChi { MaTieuChi = "TC02", TenTieuChi = "II. Đánh giá về ý thức chấp hành nội quy, quy chế, quy định trong Nhà trường", MaTieuChiCha = null, DiemToiDa = 25, DiemMacDinh = 0, YeuCauMinhChung = false, ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC02.1", TenTieuChi = "2.1. Chấp hành nội quy học tập, quy chế thi cử, quy định thư viện và ký túc xá", MaTieuChiCha = "TC02", DiemToiDa = 15, DiemMacDinh = 15, YeuCauMinhChung = false, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC02.2", TenTieuChi = "2.2. Tham gia đầy đủ Tuần sinh hoạt công dân - Sinh viên đầu năm/đầu khóa", MaTieuChiCha = "TC02", DiemToiDa = 10, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 2 },

            // Nhóm 3: 20đ
            new TieuChi { MaTieuChi = "TC03", TenTieuChi = "III. Đánh giá về ý thức tham gia các hoạt động chính trị, xã hội, văn hóa, văn nghệ, thể thao", MaTieuChiCha = null, DiemToiDa = 20, DiemMacDinh = 0, YeuCauMinhChung = false, ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC03.1", TenTieuChi = "3.1. Tham gia hoạt động Đoàn - Hội, văn nghệ, thể thao cấp Khoa/Trường", MaTieuChiCha = "TC03", DiemToiDa = 10, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC03.2", TenTieuChi = "3.2. Tham gia hoạt động tình nguyện (Mùa hè xanh, Xuân tình nguyện, Hiến máu...)", MaTieuChiCha = "TC03", DiemToiDa = 10, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 2 },

            // Nhóm 4: 25đ
            new TieuChi { MaTieuChi = "TC04", TenTieuChi = "IV. Đánh giá về ý thức công dân trong quan hệ cộng đồng", MaTieuChiCha = null, DiemToiDa = 25, DiemMacDinh = 0, YeuCauMinhChung = false, ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC04.1", TenTieuChi = "4.1. Chấp hành tốt chủ trương của Đảng, chính sách pháp luật của Nhà nước và địa phương", MaTieuChiCha = "TC04", DiemToiDa = 15, DiemMacDinh = 15, YeuCauMinhChung = false, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC04.2", TenTieuChi = "4.2. Tham gia tuyên truyền phòng chống tệ nạn xã hội, an toàn giao thông, bảo vệ môi trường", MaTieuChiCha = "TC04", DiemToiDa = 10, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 2 },

            // Nhóm 5: 10đ
            new TieuChi { MaTieuChi = "TC05", TenTieuChi = "V. Đánh giá về ý thức và kết quả tham gia công tác phụ trách lớp, các đoàn thể hoặc đạt thành tích xuất sắc", MaTieuChiCha = null, DiemToiDa = 10, DiemMacDinh = 0, YeuCauMinhChung = false, ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC05.1", TenTieuChi = "5.1. Hoàn thành tốt nhiệm vụ Ban cán sự lớp, BCH Chi đoàn, Chi hội, CLB/Đội/Nhóm", MaTieuChiCha = "TC05", DiemToiDa = 6, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC05.2", TenTieuChi = "5.2. Đạt danh hiệu Sinh viên 5 tốt, giấy khen, bằng khen cấp Trường trở lên", MaTieuChiCha = "TC05", DiemToiDa = 4, DiemMacDinh = 0, YeuCauMinhChung = true, ThuTu = 2 }
        });

        var leafIds = GetLeafTieuChiIds(db.TieuChis).ToList();

        // Helper to seed a Phieu with ChiTiet
        void AddPhieu(string maPhieu, string maSV, string maDot, string? ngayNop, string trangThai,
            Dictionary<string, int> svScores, Dictionary<string, int>? lopScores = null,
            Dictionary<string, int>? khoaScores = null, Dictionary<string, int>? chotScores = null,
            Dictionary<string, string>? notes = null, string? soQuyetDinh = null)
        {
            int tSV = svScores.Values.Sum();
            int? tLop = lopScores?.Values.Sum();
            int? tKhoa = khoaScores?.Values.Sum();
            int? tChot = chotScores?.Values.Sum();
            string? xepLoai = tChot.HasValue ? TinhXepLoai(tChot.Value) : (tKhoa.HasValue ? TinhXepLoai(tKhoa.Value) : null);

            db.PhieuDanhGias.Add(new PhieuDanhGiaRenLuyen
            {
                MaPhieu = maPhieu, MaSV = maSV, MaDot = maDot, NgayNop = ngayNop,
                TrangThai = trangThai, TongDiemSV = tSV, TongDiemLop = tLop,
                TongDiemKhoa = tKhoa, TongDiemChinhThuc = tChot, XepLoai = xepLoai,
                SoQuyetDinh = soQuyetDinh
            });

            foreach (var tc in leafIds)
            {
                db.ChiTietPhieus.Add(new ChiTietPhieuDanhGia
                {
                    MaChiTiet = $"CT_{maPhieu}_{tc}",
                    MaPhieu = maPhieu,
                    MaTieuChi = tc,
                    DiemSV = svScores.GetValueOrDefault(tc, 0),
                    DiemLop = lopScores != null ? lopScores.GetValueOrDefault(tc, 0) : null,
                    DiemKhoa = khoaScores != null ? khoaScores.GetValueOrDefault(tc, 0) : null,
                    DiemChot = chotScores != null ? chotScores.GetValueOrDefault(tc, 0) : null,
                    GhiChuDieuChinh = notes != null && notes.TryGetValue(tc, out var n) ? n : null
                });
            }
        }

        // Phiếu 1: Nguyễn Thanh Thủy (50.01.104.160) - DOT2026_1 - Đã nộp, đang chờ lớp chấm
        AddPhieu("PH20261_160", "50.01.104.160", "DOT2026_1", "2026-12-10", "DA_NOP",
            new Dictionary<string, int>
            {
                ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 5, ["TC01.3"] = 8,
                ["TC02.1"] = 15, ["TC02.2"] = 10,
                ["TC03.1"] = 8, ["TC03.2"] = 10,
                ["TC04.1"] = 15, ["TC04.2"] = 6,
                ["TC05.1"] = 0, ["TC05.2"] = 4
            });

        // Minh chứng cho Nguyễn Thanh Thủy
        db.MinhChungs.AddRange(new[]
        {
            new MinhChung { MaMinhChung = "MC_160_1", MaChiTiet = "CT_PH20261_160_TC01.2", TenMinhChung = "Giấy chứng nhận tham gia Hội thảo NCKH Khoa CNTT", TenTapTin = "hoi_thao_nckh.pdf", DinhDang = "pdf", DungLuongMB = 1.24, NgayTaiLen = "2026-12-08", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_2", MaChiTiet = "CT_PH20261_160_TC01.3", TenMinhChung = "Bảng điểm học kỳ (GPA 3.45/4.0)", TenTapTin = "bang_diem_hk.pdf", DinhDang = "pdf", DungLuongMB = 0.85, NgayTaiLen = "2026-12-08", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_3", MaChiTiet = "CT_PH20261_160_TC02.2", TenMinhChung = "Xác nhận hoàn thành Tuần SHCD đầu năm 2026", TenTapTin = "shcd_2026.png", DinhDang = "png", DungLuongMB = 1.60, NgayTaiLen = "2026-12-09", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_4", MaChiTiet = "CT_PH20261_160_TC03.1", TenMinhChung = "Giấy xác nhận hội thao cấp Khoa", TenTapTin = "hoi_thao_the_thao.jpg", DinhDang = "jpg", DungLuongMB = 2.10, NgayTaiLen = "2026-12-09", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_5", MaChiTiet = "CT_PH20261_160_TC03.2", TenMinhChung = "Giấy chứng nhận Chiến dịch Xuân tình nguyện 2026", TenTapTin = "xuan_tinh_nguyen.pdf", DinhDang = "pdf", DungLuongMB = 1.95, NgayTaiLen = "2026-12-10", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_6", MaChiTiet = "CT_PH20261_160_TC04.2", TenMinhChung = "Xác nhận tham gia Ngày Chủ nhật Xanh", TenTapTin = "chu_nhat_xanh.jpg", DinhDang = "jpg", DungLuongMB = 1.40, NgayTaiLen = "2026-12-10", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_7", MaChiTiet = "CT_PH20261_160_TC05.2", TenMinhChung = "Giấy khen Đoàn Trường năm học 2025-2026", TenTapTin = "giay_khen_doan_truong.png", DinhDang = "png", DungLuongMB = 2.80, NgayTaiLen = "2026-12-10", TrangThaiDuyet = 1 }
        });

        // Phiếu 2: Nguyễn Tiến Đạt (50.01.104.027) - DOT2026_1 - Lớp đã duyệt
        var datSv = new Dictionary<string, int>
        {
            ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 6, ["TC01.3"] = 8,
            ["TC02.1"] = 15, ["TC02.2"] = 10,
            ["TC03.1"] = 10, ["TC03.2"] = 8,
            ["TC04.1"] = 15, ["TC04.2"] = 8,
            ["TC05.1"] = 6, ["TC05.2"] = 4
        };
        var datLop = new Dictionary<string, int>(datSv) { ["TC03.2"] = 6 };
        AddPhieu("PH20261_027", "50.01.104.027", "DOT2026_1", "2026-12-09", "DA_DUYET_LOP",
            datSv, datLop, notes: new() { ["TC03.2"] = "Chỉ tham gia 1 buổi hoạt động tình nguyện cấp Khoa (-2đ)" });

        // Phiếu 3: Lý Ngọc My (50.01.104.092) - DOT2026_1 - Lớp đã duyệt
        var mySv = new Dictionary<string, int>
        {
            ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 4, ["TC01.3"] = 8,
            ["TC02.1"] = 15, ["TC02.2"] = 10,
            ["TC03.1"] = 8, ["TC03.2"] = 8,
            ["TC04.1"] = 15, ["TC04.2"] = 8,
            ["TC05.1"] = 4, ["TC05.2"] = 0
        };
        AddPhieu("PH20261_092", "50.01.104.092", "DOT2026_1", "2026-12-09", "DA_DUYET_LOP", mySv, new Dictionary<string, int>(mySv));

        // Phiếu 4: Nguyễn Ngọc Minh Hiển (50.01.104.045) - DOT2026_1 - Bản nháp (DA_TAO)
        AddPhieu("PH20261_045", "50.01.104.045", "DOT2026_1", null, "DA_TAO",
            new Dictionary<string, int>
            {
                ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 3, ["TC01.3"] = 6,
                ["TC02.1"] = 15, ["TC02.2"] = 10,
                ["TC03.1"] = 6, ["TC03.2"] = 6,
                ["TC04.1"] = 15, ["TC04.2"] = 5,
                ["TC05.1"] = 0, ["TC05.2"] = 0
            });

        // Phiếu 5: Trần Minh Khôi (50.01.104.012) - DOT2026_1 - Đã nộp
        AddPhieu("PH20261_012", "50.01.104.012", "DOT2026_1", "2026-12-11", "DA_NOP",
            new Dictionary<string, int>
            {
                ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 6, ["TC01.3"] = 10,
                ["TC02.1"] = 15, ["TC02.2"] = 10,
                ["TC03.1"] = 8, ["TC03.2"] = 8,
                ["TC04.1"] = 15, ["TC04.2"] = 8,
                ["TC05.1"] = 0, ["TC05.2"] = 4
            });

        // Phiếu 6 & 7: Lớp 50.01.SPTIN.A - Đã duyệt Khoa để HĐ Trường xem xét
        var qaSv = new Dictionary<string, int>
        {
            ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 5, ["TC01.3"] = 8,
            ["TC02.1"] = 15, ["TC02.2"] = 10,
            ["TC03.1"] = 8, ["TC03.2"] = 10,
            ["TC04.1"] = 15, ["TC04.2"] = 8,
            ["TC05.1"] = 6, ["TC05.2"] = 0
        };
        AddPhieu("PH20261_201", "50.01.104.201", "DOT2026_1", "2026-12-07", "DA_DUYET_KHOA", qaSv, qaSv, qaSv);

        var mhSv = new Dictionary<string, int>
        {
            ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 4, ["TC01.3"] = 6,
            ["TC02.1"] = 15, ["TC02.2"] = 10,
            ["TC03.1"] = 6, ["TC03.2"] = 6,
            ["TC04.1"] = 15, ["TC04.2"] = 6,
            ["TC05.1"] = 0, ["TC05.2"] = 0
        };
        AddPhieu("PH20261_202", "50.01.104.202", "DOT2026_1", "2026-12-08", "DA_DUYET_KHOA", mhSv, mhSv, mhSv);

        // Lịch sử các học kỳ trước cho Nguyễn Thanh Thủy (DOT2025_2, DOT2025_1) - Đã chốt chính thức
        var thuy252 = new Dictionary<string, int>
        {
            ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 6, ["TC01.3"] = 8,
            ["TC02.1"] = 15, ["TC02.2"] = 10,
            ["TC03.1"] = 10, ["TC03.2"] = 10,
            ["TC04.1"] = 15, ["TC04.2"] = 9,
            ["TC05.1"] = 0, ["TC05.2"] = 4
        };
        AddPhieu("PH20252_160", "50.01.104.160", "DOT2025_2", "2026-05-12", "DA_CHOT_CTSV",
            thuy252, thuy252, thuy252, thuy252, soQuyetDinh: "QĐ số 1420/QĐ-ĐHSP ngày 25/06/2026");

        var thuy251 = new Dictionary<string, int>
        {
            ["TC01.1.1"] = 2, ["TC01.1.2"] = 2, ["TC01.2"] = 4, ["TC01.3"] = 8,
            ["TC02.1"] = 15, ["TC02.2"] = 10,
            ["TC03.1"] = 8, ["TC03.2"] = 8,
            ["TC04.1"] = 15, ["TC04.2"] = 8,
            ["TC05.1"] = 0, ["TC05.2"] = 4
        };
        AddPhieu("PH20251_160", "50.01.104.160", "DOT2025_1", "2025-11-10", "DA_CHOT_CTSV",
            thuy251, thuy251, thuy251, thuy251, soQuyetDinh: "QĐ số 215/QĐ-ĐHSP ngày 20/01/2026");

        // Biên bản họp lớp mẫu cho 50.01.SPTIN.A (RB11 hợp lệ: 40 + 2 = 42, tỷ lệ 95.2% > 50%)
        db.BienBanHopLops.Add(new BienBanHopLop
        {
            MaBienBan = "BB_DOT20261_5001SPTINA",
            MaLop = "50.01.SPTIN.A",
            MaDot = "DOT2026_1",
            ThoiGianHop = "2026-12-12 14:00",
            DiaDiem = "Phòng B.204 - Cơ sở 280 An Dương Vương",
            SiSoCoMat = 40,
            SiSoVang = 2,
            TyLeDongThuan = 95.2,
            YKienNhanXet = "Tập thể lớp 50.01.SPTIN.A đã đối soát minh chứng công khai, thống nhất bảng điểm rèn luyện 42 sinh viên và chuyển Hội đồng Khoa CNTT xét duyệt.",
            FileBienBanURL = "BienBan_HopLop_5001SPTINA_HK1.pdf",
            NgayLap = "2026-12-12"
        });

        // Đơn khiếu nại mẫu
        db.DonKhieuNais.AddRange(new[]
        {
            new DonKhieuNai
            {
                MaDon = "KN2026_012",
                MaPhieu = "PH20261_027",
                MaSV = "50.01.104.027",
                MaTieuChi = "TC03.2",
                NoiDung = "Em có tham gia đầy đủ chiến dịch Xuân tình nguyện cấp Trường (2 đợt) và có giấy chứng nhận bổ sung của BCH Đoàn Trường đính kèm. Kính đề nghị lớp và Khoa xem xét cập nhật lại mức điểm 8/10 cho mục 3.2.",
                FileDinhKem = "chung_nhan_xtn_bo_sung.pdf",
                NgayGui = "2026-12-13",
                TrangThai = "CHO_XU_LY"
            },
            new DonKhieuNai
            {
                MaDon = "KN2025_009",
                MaPhieu = "PH20252_160",
                MaSV = "50.01.104.160",
                MaTieuChi = "TC01.2",
                NoiDung = "Cập nhật điểm cộng thành viên CLB Học thuật Khoa CNTT học kỳ 2.",
                FileDinhKem = "xac_nhan_clb.jpg",
                NgayGui = "2026-06-02",
                TrangThai = "CHAP_NHAN",
                KetQuaPhanHoi = "Đã đối chiếu danh sách BCH Đoàn Khoa, cộng bổ sung +2 điểm mục 1.2.",
                DiemSauXuLy = 6,
                NguoiXuLy = "PGS.TS. Nguyễn Văn An",
                NgayGiaiQuyet = "2026-06-05"
            }
        });

        // Nhật ký thao tác mẫu
        db.NhatKys.AddRange(new[]
        {
            new NhatKyThaoTac { Id = "NK001", ThoiGian = "2026-11-01 08:00", NguoiThucHien = "TS. Nguyễn Quốc Bảo", VaiTro = "ADMIN_CTSV", HanhDong = "Mở đợt đánh giá", ChiTiet = "Kích hoạt đợt DOT2026_1 (HK1 2026-2027)" },
            new NhatKyThaoTac { Id = "NK002", ThoiGian = "2026-12-10 15:22", NguoiThucHien = "Nguyễn Thanh Thủy (50.01.104.160)", VaiTro = "SINH_VIEN", HanhDong = "Nộp phiếu tự đánh giá", ChiTiet = "Nộp phiếu PH20261_160 với tổng điểm tự chấm 85/100" },
            new NhatKyThaoTac { Id = "NK003", ThoiGian = "2026-12-12 16:05", NguoiThucHien = "Phạm Quỳnh Anh (50.01.104.201)", VaiTro = "BCS", HanhDong = "Lập biên bản & duyệt lớp", ChiTiet = "Lập biên bản BB_DOT20261_5001SPTINA (đồng thuận 95.2%), chuyển Khoa CNTT" }
        });

        return db;
    }
}
