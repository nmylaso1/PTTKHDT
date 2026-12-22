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
            var loaded = JsonSerializer.Deserialize<DrlDatabase>(json, JsonOpts);
            if (loaded != null && loaded.TieuChis.Any(t => t.MaTieuChi == "TC05.3.14"))
            {
                _db = loaded;
            }
            else
            {
                _db = SeedDatabase();
                Save();
            }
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

    public static string TinhXepLoai(double diem)
    {
        if (diem >= 90) return "Xuất sắc";
        if (diem >= 80) return "Tốt";
        if (diem >= 65) return "Khá";
        if (diem >= 50) return "Trung bình";
        if (diem >= 35) return "Yếu";
        return "Kém";
    }

    public static double ComputeTotalScore(IEnumerable<TieuChi> all, Dictionary<string, double> leafScores)
    {
        var list = all.ToList();
        var childrenMap = list.Where(t => !string.IsNullOrEmpty(t.MaTieuChiCha))
                              .GroupBy(t => t.MaTieuChiCha!)
                              .ToDictionary(g => g.Key, g => g.OrderBy(x => x.ThuTu).ToList());

        double EvalNode(TieuChi node)
        {
            if (!childrenMap.TryGetValue(node.MaTieuChi, out var children) || children.Count == 0)
                return leafScores.GetValueOrDefault(node.MaTieuChi, 0);

            var sum = children.Sum(EvalNode);
            if (node.DiemToiDa > 0) return Math.Clamp(sum, 0, node.DiemToiDa);
            if (node.DiemToiDa < 0) return Math.Clamp(sum, node.DiemToiDa, 0);
            return sum;
        }

        var roots = list.Where(t => string.IsNullOrEmpty(t.MaTieuChiCha)).OrderBy(x => x.ThuTu);
        return Math.Round(Math.Clamp(roots.Sum(EvalNode), 0, 100), 2);
    }

    public static List<TieuChi> GetOrderedTieuChis(IEnumerable<TieuChi> all)
    {
        var list = all.ToList();
        var childrenMap = list.Where(t => !string.IsNullOrEmpty(t.MaTieuChiCha))
                              .GroupBy(t => t.MaTieuChiCha!)
                              .ToDictionary(g => g.Key, g => g.OrderBy(x => x.ThuTu).ThenBy(x => x.MaTieuChi).ToList());
        var result = new List<TieuChi>(list.Count);
        void Visit(TieuChi node)
        {
            result.Add(node);
            if (childrenMap.TryGetValue(node.MaTieuChi, out var children))
                foreach (var c in children) Visit(c);
        }
        foreach (var root in list.Where(t => string.IsNullOrEmpty(t.MaTieuChiCha)).OrderBy(x => x.ThuTu).ThenBy(x => x.MaTieuChi))
            Visit(root);
        return result;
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

        // 6. Bộ tiêu chí chính thức HCMUE (5 mục chính: 20 + 25 + 20 + 25 + 10 = 100 điểm)
        db.TieuChis.AddRange(new[]
        {
            // MỤC 1 (20 điểm)
            new TieuChi { MaTieuChi = "TC01", TenTieuChi = "1. ĐÁNH GIÁ VỀ Ý THỨC THAM GIA HỌC TẬP", MaTieuChiCha = null, DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.1", TenTieuChi = "Tinh thần và thái độ trong học tập (3 điểm)", MaTieuChiCha = "TC01", DiemToiDa = 3, LoaiNhap = "GROUP", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.1.1", TenTieuChi = "Vào lớp học đúng giờ, tham gia các giờ học đầy đủ", MaTieuChiCha = "TC01.1", DiemToiDa = 1.5, DiemMacDinh = 1.5, LoaiNhap = "CHECKBOX", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.1.2", TenTieuChi = "Chuẩn bị bài tốt, ý thức trong giờ học nghiêm túc", MaTieuChiCha = "TC01.1", DiemToiDa = 1.5, DiemMacDinh = 1.5, LoaiNhap = "CHECKBOX", ThuTu = 2 },

            new TieuChi { MaTieuChi = "TC01.2", TenTieuChi = "Tham gia các hoạt động học thuật, hoạt động nghiên cứu khoa học (NCKH) (20 điểm)", MaTieuChiCha = "TC01", DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.2.1", TenTieuChi = "Tham gia các hoạt động học thuật: Hội thảo, tọa đàm, lớp hướng dẫn NCKH, hoạt động khảo sát của Trường…", MaTieuChiCha = "TC01.2", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm/ hoạt động", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.2.2", TenTieuChi = "Tham gia hoạt động NCKH: Có bài báo khoa học, tham luận được đăng tải trên tạp chí uy tín; thực hiện đề tài NCKH…", MaTieuChiCha = "TC01.2", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "5 điểm/ nghiên cứu", ThuTu = 2 },

            new TieuChi { MaTieuChi = "TC01.3", TenTieuChi = "Tham gia các kỳ thi, cuộc thi (20 điểm)", MaTieuChiCha = "TC01", DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC01.3.1", TenTieuChi = "Tham gia cổ vũ các kỳ thi, cuộc thi học thuật", MaTieuChiCha = "TC01.3", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "1 điểm/hoạt động", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.3.2", TenTieuChi = "Tham gia các cuộc thi học thuật cấp Khoa (tương đương)", MaTieuChiCha = "TC01.3", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm/hoạt động", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.3.3", TenTieuChi = "Tham gia các cuộc thi học thuật cấp Trường (tương đương)", MaTieuChiCha = "TC01.3", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm/hoạt động", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC01.3.4", TenTieuChi = "Tham gia các cuộc thi học thuật cấp Tỉnh/Thành (tương đương) trở lên", MaTieuChiCha = "TC01.3", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "5 điểm/hoạt động", ThuTu = 4 },

            new TieuChi { MaTieuChi = "TC01.4", TenTieuChi = "Kết quả học tập (10 điểm)", MaTieuChiCha = "TC01", DiemToiDa = 10, LoaiNhap = "GROUP", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC01.4.1", TenTieuChi = "+ Xuất sắc", MaTieuChiCha = "TC01.4", DiemToiDa = 10, LoaiNhap = "RADIO", NhomRadio = "KQHT", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.4.2", TenTieuChi = "+ Giỏi", MaTieuChiCha = "TC01.4", DiemToiDa = 8, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "KQHT", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.4.3", TenTieuChi = "+ Khá", MaTieuChiCha = "TC01.4", DiemToiDa = 6, LoaiNhap = "RADIO", NhomRadio = "KQHT", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC01.4.4", TenTieuChi = "+ Trung bình", MaTieuChiCha = "TC01.4", DiemToiDa = 5, LoaiNhap = "RADIO", NhomRadio = "KQHT", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC01.4.5", TenTieuChi = "+ Yếu", MaTieuChiCha = "TC01.4", DiemToiDa = 3, LoaiNhap = "RADIO", NhomRadio = "KQHT", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC01.4.6", TenTieuChi = "+ Kém", MaTieuChiCha = "TC01.4", DiemToiDa = 0, LoaiNhap = "RADIO", NhomRadio = "KQHT", ThuTu = 6 },

            new TieuChi { MaTieuChi = "TC01.5", TenTieuChi = "Tinh thần vượt khó, phấn đấu vươn lên trong học tập (3 điểm)", MaTieuChiCha = "TC01", DiemToiDa = 3, LoaiNhap = "NUMBER", ThuTu = 5 },

            new TieuChi { MaTieuChi = "TC01.6", TenTieuChi = "Khen thưởng – kỷ luật (20 điểm)", MaTieuChiCha = "TC01", DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 6 },
            new TieuChi { MaTieuChi = "TC01.6.1", TenTieuChi = "- Khen thưởng sinh viên đạt thành tích học thuật (20 điểm)", MaTieuChiCha = "TC01.6", DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.6.1.1", TenTieuChi = "+ Cấp Khoa (tương đương)", MaTieuChiCha = "TC01.6.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm/thành tích", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.6.1.2", TenTieuChi = "+ Cấp Trường (tương đương)", MaTieuChiCha = "TC01.6.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm/thành tích", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.6.1.3", TenTieuChi = "+ Cấp Tỉnh/Thành phố (tương đương)", MaTieuChiCha = "TC01.6.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "5 điểm/thành tích", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC01.6.1.4", TenTieuChi = "+ Cấp Trung ương", MaTieuChiCha = "TC01.6.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "6 điểm/thành tích", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC01.6.2", TenTieuChi = "- Kỷ luật (-20 điểm)", MaTieuChiCha = "TC01.6", DiemToiDa = -20, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.6.2.1", TenTieuChi = "+ Không thực hiện các hoạt động hoặc không thực hiện tròn vẹn các bài khảo sát", MaTieuChiCha = "TC01.6.2", DiemToiDa = -20, LoaiNhap = "NUMBER", GhiChu = "-3 điểm/lần", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC01.6.2.2", TenTieuChi = "* Vi phạm quy định thi: Khiển trách (lần đầu)", MaTieuChiCha = "TC01.6.2", DiemToiDa = -2, LoaiNhap = "CHECKBOX", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC01.6.2.3", TenTieuChi = "* Vi phạm quy định thi: Khiển trách (lần 2 trở lên)", MaTieuChiCha = "TC01.6.2", DiemToiDa = -20, LoaiNhap = "NUMBER", GhiChu = "-4 điểm/lần", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC01.6.2.4", TenTieuChi = "* Vi phạm quy định thi: Cảnh cáo (lần đầu)", MaTieuChiCha = "TC01.6.2", DiemToiDa = -3, LoaiNhap = "CHECKBOX", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC01.6.2.5", TenTieuChi = "* Vi phạm quy định thi: Cảnh cáo (lần 2 trở lên)", MaTieuChiCha = "TC01.6.2", DiemToiDa = -20, LoaiNhap = "NUMBER", GhiChu = "-6 điểm/lần", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC01.6.2.6", TenTieuChi = "* Vi phạm quy định thi: Đình chỉ thi (lần đầu)", MaTieuChiCha = "TC01.6.2", DiemToiDa = -4, LoaiNhap = "CHECKBOX", ThuTu = 6 },
            new TieuChi { MaTieuChi = "TC01.6.2.7", TenTieuChi = "* Vi phạm quy định thi: Đình chỉ thi (lần 2 trở lên)", MaTieuChiCha = "TC01.6.2", DiemToiDa = -20, LoaiNhap = "NUMBER", GhiChu = "-8 điểm/lần", ThuTu = 7 },

            // MỤC 2 (25 điểm)
            new TieuChi { MaTieuChi = "TC02", TenTieuChi = "2. ĐÁNH GIÁ VỀ Ý THỨC CHẤP HÀNH NỘI QUY, QUY CHẾ, QUY ĐỊNH TRONG TRƯỜNG", MaTieuChiCha = null, DiemToiDa = 25, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC02.1", TenTieuChi = "Ý thức chấp hành các văn bản chỉ đạo của ngành, các nội quy, quy chế và quy định trong Trường (25 điểm)", MaTieuChiCha = "TC02", DiemToiDa = 25, LoaiNhap = "GROUP", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC02.1.1", TenTieuChi = "Không vi phạm quy chế, quy định", MaTieuChiCha = "TC02.1", DiemToiDa = 2, DiemMacDinh = 2, LoaiNhap = "CHECKBOX", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC02.1.2", TenTieuChi = "Vi phạm nội quy học đường (thời gian học tập, không mang thẻ sinh viên,…)", MaTieuChiCha = "TC02.1", DiemToiDa = -3, LoaiNhap = "CHECKBOX", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC02.1.3", TenTieuChi = "Không thực hiện đúng quy định thời hạn các loại hồ sơ, giấy tờ của Trường", MaTieuChiCha = "TC02.1", DiemToiDa = -25, LoaiNhap = "NUMBER", GhiChu = "-3 điểm/ lần", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC02.1.4", TenTieuChi = "+ Chấp hành tốt nội quy, quy định của Ký túc xá", MaTieuChiCha = "TC02.1", DiemToiDa = 3, LoaiNhap = "CHECKBOX", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC02.1.5", TenTieuChi = "+ Chấp hành tốt nội quy, quy định của Khu ngoại trú", MaTieuChiCha = "TC02.1", DiemToiDa = 3, DiemMacDinh = 3, LoaiNhap = "CHECKBOX", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC02.1.6", TenTieuChi = "Tham gia bảo hiểm y tế đúng hạn theo quy định", MaTieuChiCha = "TC02.1", DiemToiDa = 2, DiemMacDinh = 2, LoaiNhap = "CHECKBOX", ThuTu = 6 },
            new TieuChi { MaTieuChi = "TC02.1.7", TenTieuChi = "Không tham gia BHYT theo quy định", MaTieuChiCha = "TC02.1", DiemToiDa = -5, LoaiNhap = "CHECKBOX", ThuTu = 7 },
            new TieuChi { MaTieuChi = "TC02.1.8", TenTieuChi = "Đóng lệ phí, học phí đúng thời gian quy định", MaTieuChiCha = "TC02.1", DiemToiDa = 3, DiemMacDinh = 3, LoaiNhap = "CHECKBOX", ThuTu = 8 },
            new TieuChi { MaTieuChi = "TC02.1.9", TenTieuChi = "Đăng ký tham gia hoạt động cấp Khoa mà không tham gia", MaTieuChiCha = "TC02.1", DiemToiDa = -25, LoaiNhap = "NUMBER", GhiChu = "-3 điểm/ lần", ThuTu = 9 },
            new TieuChi { MaTieuChi = "TC02.1.10", TenTieuChi = "Đăng ký tham gia hoạt động cấp Trường mà không tham gia", MaTieuChiCha = "TC02.1", DiemToiDa = -25, LoaiNhap = "NUMBER", GhiChu = "-4 điểm/ lần", ThuTu = 10 },
            new TieuChi { MaTieuChi = "TC02.1.11", TenTieuChi = "Vi phạm Quy chế CTSV đến mức kỷ luật: Khiển trách", MaTieuChiCha = "TC02.1", DiemToiDa = -5, LoaiNhap = "CHECKBOX", ThuTu = 11 },
            new TieuChi { MaTieuChi = "TC02.1.12", TenTieuChi = "Vi phạm Quy chế CTSV đến mức kỷ luật: Cảnh cáo", MaTieuChiCha = "TC02.1", DiemToiDa = -10, LoaiNhap = "CHECKBOX", ThuTu = 12 },
            new TieuChi { MaTieuChi = "TC02.1.13", TenTieuChi = "Vi phạm Quy chế CTSV đến mức kỷ luật: Đình chỉ học tập 1 năm học", MaTieuChiCha = "TC02.1", DiemToiDa = -100, LoaiNhap = "CHECKBOX", GhiChu = "Rèn luyện Kém", ThuTu = 13 },

            new TieuChi { MaTieuChi = "TC02.2", TenTieuChi = "Tham gia Tuần Sinh hoạt công dân – Sinh viên (10 điểm)", MaTieuChiCha = "TC02", DiemToiDa = 10, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC02.2.1", TenTieuChi = "+ Đạt", MaTieuChiCha = "TC02.2", DiemToiDa = 10, DiemMacDinh = 10, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "SHCD", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC02.2.2", TenTieuChi = "+ Không đạt", MaTieuChiCha = "TC02.2", DiemToiDa = 0, LoaiNhap = "RADIO", NhomRadio = "SHCD", ThuTu = 2 },

            new TieuChi { MaTieuChi = "TC02.3", TenTieuChi = "Đánh giá kết quả rèn luyện sinh viên (2 điểm)", MaTieuChiCha = "TC02", DiemToiDa = 2, LoaiNhap = "GROUP", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC02.3.1", TenTieuChi = "Đánh giá đúng tiến độ, thời gian quy định", MaTieuChiCha = "TC02.3", DiemToiDa = 2, DiemMacDinh = 2, LoaiNhap = "CHECKBOX", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC02.3.2", TenTieuChi = "Đánh giá chậm tiến độ, sai quy định, không trung thực", MaTieuChiCha = "TC02.3", DiemToiDa = -3, LoaiNhap = "CHECKBOX", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC02.3.3", TenTieuChi = "Không đánh giá kết quả rèn luyện sinh viên", MaTieuChiCha = "TC02.3", DiemToiDa = -100, LoaiNhap = "CHECKBOX", GhiChu = "Rèn luyện Kém", ThuTu = 3 },

            new TieuChi { MaTieuChi = "TC02.4", TenTieuChi = "Tham gia sinh hoạt lớp định kỳ (5 điểm)", MaTieuChiCha = "TC02", DiemToiDa = 5, LoaiNhap = "NUMBER", ThuTu = 4 },

            // MỤC 3 (20 điểm)
            new TieuChi { MaTieuChi = "TC03", TenTieuChi = "3. ĐÁNH GIÁ VỀ Ý THỨC THAM GIA CÁC HOẠT ĐỘNG CHÍNH TRỊ, XÃ HỘI, VĂN HÓA, VĂN NGHỆ, THỂ THAO, PHÒNG CHỐNG TỘI PHẠM VÀ CÁC TỆ NẠN XÃ HỘI", MaTieuChiCha = null, DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC03.1", TenTieuChi = "Tham gia các hoạt động rèn luyện về chính trị, xã hội, văn hóa, văn nghệ, thể thao (20 điểm)", MaTieuChiCha = "TC03", DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC03.1.1", TenTieuChi = "Thành viên các CLB", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm/CLB", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC03.1.2", TenTieuChi = "Tham gia cổ vũ các hoạt động", MaTieuChiCha = "TC03.1", DiemToiDa = 20, LoaiNhap = "NUMBER", GhiChu = "2 điểm / hoạt động", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC03.1.3", TenTieuChi = "Tham gia các hoạt động, hội nghị, đại hội do Trường, tổ chức Đoàn – Hội tổ chức, triệu tập", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm / hoạt động", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC03.1.4", TenTieuChi = "Không tham gia (không có lý do chính đáng khi được triệu tập)", MaTieuChiCha = "TC03.1", DiemToiDa = -20, LoaiNhap = "NUMBER", GhiChu = "-4 điểm / hoạt động", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC03.1.5", TenTieuChi = "Tham gia hoạt động văn hóa, văn nghệ, TDTT: Cấp lớp (tương đương)", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "1 điểm / hoạt động", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC03.1.6", TenTieuChi = "Tham gia hoạt động văn hóa, văn nghệ, TDTT: Cấp khoa (tương đương)", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "2 điểm / hoạt động", ThuTu = 6 },
            new TieuChi { MaTieuChi = "TC03.1.7", TenTieuChi = "Tham gia hoạt động văn hóa, văn nghệ, TDTT: Cấp Trường (tương đương)", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm / hoạt động", ThuTu = 7 },
            new TieuChi { MaTieuChi = "TC03.1.8", TenTieuChi = "Tham gia hoạt động văn hóa, văn nghệ, TDTT: Cấp Tỉnh/Thành (tương đương) trở lên", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm / hoạt động", ThuTu = 8 },
            new TieuChi { MaTieuChi = "TC03.1.9", TenTieuChi = "Tham gia các hoạt động hiến máu, công ích hoặc các hoạt động an sinh xã hội", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm / hoạt động", ThuTu = 9 },
            new TieuChi { MaTieuChi = "TC03.1.10", TenTieuChi = "Tham gia tuyên truyền phòng chống tội phạm và tệ nạn xã hội", MaTieuChiCha = "TC03.1", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm / hoạt động", ThuTu = 10 },
            new TieuChi { MaTieuChi = "TC03.1.11", TenTieuChi = "Sinh viên được kết nạp Đoàn Thanh niên Cộng sản Hồ Chí Minh (2 điểm)", MaTieuChiCha = "TC03.1", DiemToiDa = 2, DiemMacDinh = 2, LoaiNhap = "CHECKBOX", ThuTu = 11 },
            new TieuChi { MaTieuChi = "TC03.1.12", TenTieuChi = "Sinh viên được kết nạp vào Đảng Cộng sản Việt Nam (3 điểm)", MaTieuChiCha = "TC03.1", DiemToiDa = 3, LoaiNhap = "CHECKBOX", ThuTu = 12 },

            new TieuChi { MaTieuChi = "TC03.2", TenTieuChi = "Khen thưởng sinh viên đạt thành tích hoạt động chính trị, xã hội, văn hóa, văn nghệ, thể thao (20 điểm)", MaTieuChiCha = "TC03", DiemToiDa = 20, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC03.2.1", TenTieuChi = "Cấp khoa (tương đương)", MaTieuChiCha = "TC03.2", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm / thành tích", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC03.2.2", TenTieuChi = "Cấp Trường (tương đương) trở lên", MaTieuChiCha = "TC03.2", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm / thành tích", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC03.2.3", TenTieuChi = "Cấp Tỉnh/Thành phố (tương đương)", MaTieuChiCha = "TC03.2", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "5 điểm / thành tích", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC03.2.4", TenTieuChi = "Cấp Trung ương", MaTieuChiCha = "TC03.2", DiemToiDa = 20, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "6 điểm / thành tích", ThuTu = 4 },

            // MỤC 4 (25 điểm)
            new TieuChi { MaTieuChi = "TC04", TenTieuChi = "4. ĐÁNH GIÁ VỀ Ý THỨC CÔNG DÂN TRONG QUAN HỆ CỘNG ĐỒNG", MaTieuChiCha = null, DiemToiDa = 25, LoaiNhap = "GROUP", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC04.1", TenTieuChi = "Ý thức chấp hành và tham gia tuyên truyền các chủ trương của Đảng, chính sách pháp luật của Nhà nước (5 điểm)", MaTieuChiCha = "TC04", DiemToiDa = 5, LoaiNhap = "GROUP", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC04.1.1", TenTieuChi = "Tích cực tìm hiểu và chấp hành tốt chủ trương, đường lối của Đảng, chính sách, pháp luật của Nhà nước", MaTieuChiCha = "TC04.1", DiemToiDa = 2.5, DiemMacDinh = 2.5, LoaiNhap = "CHECKBOX", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC04.1.2", TenTieuChi = "Tích cực tham gia hưởng ứng các buổi học tập, triển khai, tuyên truyền chủ trương của Đảng, pháp luật Nhà nước", MaTieuChiCha = "TC04.1", DiemToiDa = 2.5, DiemMacDinh = 2.5, LoaiNhap = "CHECKBOX", ThuTu = 2 },

            new TieuChi { MaTieuChi = "TC04.2", TenTieuChi = "Tham gia các hoạt động tình nguyện vì cộng đồng (25 điểm)", MaTieuChiCha = "TC04", DiemToiDa = 25, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC04.2.1", TenTieuChi = "+ Cấp lớp (tương đương)", MaTieuChiCha = "TC04.2", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "2 điểm / hoạt động", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC04.2.2", TenTieuChi = "+ Cấp khoa (tương đương)", MaTieuChiCha = "TC04.2", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm / hoạt động", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC04.2.3", TenTieuChi = "+ Cấp Trường (tương đương) trở lên", MaTieuChiCha = "TC04.2", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm / hoạt động", ThuTu = 3 },

            new TieuChi { MaTieuChi = "TC04.3", TenTieuChi = "Khen thưởng sinh viên tham gia các hoạt động vì cộng đồng (25 điểm)", MaTieuChiCha = "TC04", DiemToiDa = 25, LoaiNhap = "GROUP", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC04.3.1", TenTieuChi = "+ Cấp khoa (tương đương)", MaTieuChiCha = "TC04.3", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "3 điểm / thành tích", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC04.3.2", TenTieuChi = "+ Cấp Trường (tương đương) trở lên", MaTieuChiCha = "TC04.3", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "4 điểm / thành tích", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC04.3.3", TenTieuChi = "+ Cấp Tỉnh/Thành phố (tương đương)", MaTieuChiCha = "TC04.3", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "5 điểm / thành tích", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC04.3.4", TenTieuChi = "+ Cấp Trung ương", MaTieuChiCha = "TC04.3", DiemToiDa = 25, YeuCauMinhChung = true, LoaiNhap = "NUMBER", GhiChu = "6 điểm / thành tích", ThuTu = 4 },

            // MỤC 5 (10 điểm)
            new TieuChi { MaTieuChi = "TC05", TenTieuChi = "5. ĐÁNH GIÁ VỀ Ý THỨC VÀ KẾT QUẢ THAM GIA CÔNG TÁC PHỤ TRÁCH LỚP, CÁC ĐOÀN THỂ, TỔ CHỨC TRONG TRƯỜNG; ĐẠT THÀNH TÍCH XUẤT SẮC TRONG HỌC TẬP, RÈN LUYỆN", MaTieuChiCha = null, DiemToiDa = 10, LoaiNhap = "GROUP", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC05.1", TenTieuChi = "Hỗ trợ và tham gia tích cực vào các hoạt động chung của lớp, tập thể, của Trường (3 điểm)", MaTieuChiCha = "TC05", DiemToiDa = 3, DiemMacDinh = 3, LoaiNhap = "CHECKBOX", ThuTu = 1 },

            new TieuChi { MaTieuChi = "TC05.2", TenTieuChi = "Đánh giá mức độ hoàn thành nhiệm vụ của sinh viên giữ chức vụ (chọn chức vụ cao nhất) (10 điểm)", MaTieuChiCha = "TC05", DiemToiDa = 10, LoaiNhap = "GROUP", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC05.2.1", TenTieuChi = "BCS lớp / BCH chi đoàn-chi hội / BCN CLB-Đ-N / Ban tự quản KTX: Hoàn thành Xuất sắc nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 3, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC05.2.2", TenTieuChi = "BCS lớp / BCH chi đoàn-chi hội / BCN CLB-Đ-N / Ban tự quản KTX: Hoàn thành Tốt nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 2, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC05.2.3", TenTieuChi = "BCS lớp / BCH chi đoàn-chi hội / BCN CLB-Đ-N / Ban tự quản KTX: Hoàn thành nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 1, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC05.2.4", TenTieuChi = "BCS lớp / BCH chi đoàn-chi hội / BCN CLB-Đ-N / Ban tự quản KTX: Không hoàn thành nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = -3, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC05.2.5", TenTieuChi = "Bí thư/Phó BT Đoàn khoa, LCH trưởng/phó, UV BCH Đoàn-Hội Trường, CN/PCN CLB, Trưởng/Phó BTQ KTX: Hoàn thành Xuất sắc nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 4, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC05.2.6", TenTieuChi = "Bí thư/Phó BT Đoàn khoa, LCH trưởng/phó, UV BCH Đoàn-Hội Trường, CN/PCN CLB, Trưởng/Phó BTQ KTX: Hoàn thành Tốt nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 3, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 6 },
            new TieuChi { MaTieuChi = "TC05.2.7", TenTieuChi = "Bí thư/Phó BT Đoàn khoa, LCH trưởng/phó, UV BCH Đoàn-Hội Trường, CN/PCN CLB, Trưởng/Phó BTQ KTX: Hoàn thành nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 2, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 7 },
            new TieuChi { MaTieuChi = "TC05.2.8", TenTieuChi = "Bí thư/Phó BT Đoàn khoa, LCH trưởng/phó, UV BCH Đoàn-Hội Trường, CN/PCN CLB, Trưởng/Phó BTQ KTX: Không hoàn thành nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = -5, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 8 },
            new TieuChi { MaTieuChi = "TC05.2.9", TenTieuChi = "UV Thường vụ Đoàn Trường – Ban Thư ký HSV Trường; Chi ủy viên Chi bộ SV: Hoàn thành Xuất sắc nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 4, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 9 },
            new TieuChi { MaTieuChi = "TC05.2.10", TenTieuChi = "UV Thường vụ Đoàn Trường – Ban Thư ký HSV Trường; Chi ủy viên Chi bộ SV: Hoàn thành Tốt nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 3, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 10 },
            new TieuChi { MaTieuChi = "TC05.2.11", TenTieuChi = "UV Thường vụ Đoàn Trường – Ban Thư ký HSV Trường; Chi ủy viên Chi bộ SV: Hoàn thành nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = 2, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 11 },
            new TieuChi { MaTieuChi = "TC05.2.12", TenTieuChi = "UV Thường vụ Đoàn Trường – Ban Thư ký HSV Trường; Chi ủy viên Chi bộ SV: Không hoàn thành nhiệm vụ", MaTieuChiCha = "TC05.2", DiemToiDa = -5, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 12 },
            new TieuChi { MaTieuChi = "TC05.2.13", TenTieuChi = "Không giữ chức vụ lớp / đoàn thể", MaTieuChiCha = "TC05.2", DiemToiDa = 0, LoaiNhap = "RADIO", NhomRadio = "CHUCVU", ThuTu = 13 },

            new TieuChi { MaTieuChi = "TC05.3", TenTieuChi = "Sinh viên đạt được các thành tích đặc biệt trong học tập, rèn luyện (chỉ tính mức khen thưởng cao nhất cho 01 nội dung) (10 điểm)", MaTieuChiCha = "TC05", DiemToiDa = 10, LoaiNhap = "GROUP", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC05.3.1", TenTieuChi = "Khen thưởng cấp Trường: Danh hiệu “Sinh viên 5 Tốt”", MaTieuChiCha = "TC05.3", DiemToiDa = 4, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 1 },
            new TieuChi { MaTieuChi = "TC05.3.2", TenTieuChi = "Khen thưởng cấp Trường: Danh hiệu “Thanh niên tiêu biểu làm theo lời Bác”", MaTieuChiCha = "TC05.3", DiemToiDa = 4, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 2 },
            new TieuChi { MaTieuChi = "TC05.3.3", TenTieuChi = "Khen thưởng cấp Trường: Danh hiệu “Cán bộ Đoàn - Hội xuất sắc”, giấy khen hoàn thành xuất sắc công tác Đoàn – Hội", MaTieuChiCha = "TC05.3", DiemToiDa = 4, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 3 },
            new TieuChi { MaTieuChi = "TC05.3.4", TenTieuChi = "Khen thưởng cấp Tỉnh/TP: Danh hiệu “Sinh viên 5 Tốt”", MaTieuChiCha = "TC05.3", DiemToiDa = 5, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 4 },
            new TieuChi { MaTieuChi = "TC05.3.5", TenTieuChi = "Khen thưởng cấp Tỉnh/TP: Đạt giải I, II, III Giải thưởng NCKH cấp Thành", MaTieuChiCha = "TC05.3", DiemToiDa = 5, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 5 },
            new TieuChi { MaTieuChi = "TC05.3.6", TenTieuChi = "Khen thưởng cấp Tỉnh/TP: Giấy khen của Thành Đoàn - Hội Sinh viên Thành phố về hoàn thành xuất sắc công tác Đoàn - Hội (cá nhân)", MaTieuChiCha = "TC05.3", DiemToiDa = 5, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 6 },
            new TieuChi { MaTieuChi = "TC05.3.7", TenTieuChi = "Khen thưởng cấp Tỉnh/TP: Các hình thức khen thưởng tương đương khác (do Hội đồng rèn luyện cấp Trường công nhận)", MaTieuChiCha = "TC05.3", DiemToiDa = 5, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 7 },
            new TieuChi { MaTieuChi = "TC05.3.8", TenTieuChi = "Khen thưởng cấp Trung ương: Danh hiệu “Sinh viên 5 Tốt”", MaTieuChiCha = "TC05.3", DiemToiDa = 7, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 8 },
            new TieuChi { MaTieuChi = "TC05.3.9", TenTieuChi = "Khen thưởng cấp Trung ương: Danh hiệu “Sao Tháng Giêng”", MaTieuChiCha = "TC05.3", DiemToiDa = 7, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 9 },
            new TieuChi { MaTieuChi = "TC05.3.10", TenTieuChi = "Khen thưởng cấp Trung ương: Đạt giải I, II, III Giải thưởng NCKH cấp Bộ", MaTieuChiCha = "TC05.3", DiemToiDa = 7, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 10 },
            new TieuChi { MaTieuChi = "TC05.3.11", TenTieuChi = "Khen thưởng cấp Trung ương: Đạt giải Khuyến khích Giải thưởng NCKH cấp Bộ", MaTieuChiCha = "TC05.3", DiemToiDa = 6, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 11 },
            new TieuChi { MaTieuChi = "TC05.3.12", TenTieuChi = "Khen thưởng cấp Trung ương: Bằng khen của Trung ương Đoàn – Trung ương Hội về hoàn thành xuất sắc công tác Đoàn – Hội (cá nhân)", MaTieuChiCha = "TC05.3", DiemToiDa = 6, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 12 },
            new TieuChi { MaTieuChi = "TC05.3.13", TenTieuChi = "Khen thưởng cấp Trung ương: Bằng khen cấp Trung ương vì thành tích xuất sắc trong công tác xã hội, ANTT, tình nguyện", MaTieuChiCha = "TC05.3", DiemToiDa = 6, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 13 },
            new TieuChi { MaTieuChi = "TC05.3.14", TenTieuChi = "Khen thưởng cấp Trung ương: Các hình thức khen thưởng tương đương khác (do Hội đồng rèn luyện cấp Trường công nhận)", MaTieuChiCha = "TC05.3", DiemToiDa = 6, YeuCauMinhChung = true, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 14 },
            new TieuChi { MaTieuChi = "TC05.3.15", TenTieuChi = "Không có thành tích đặc biệt", MaTieuChiCha = "TC05.3", DiemToiDa = 0, LoaiNhap = "RADIO", NhomRadio = "THANHTICH", ThuTu = 15 }
        });

        var leafIds = GetLeafTieuChiIds(db.TieuChis).ToList();

        // Helper to seed a Phieu with ChiTiet (sử dụng ComputeTotalScore để giới hạn trần từng mục)
        void AddPhieu(string maPhieu, string maSV, string maDot, string? ngayNop, string trangThai,
            Dictionary<string, double> svScores, Dictionary<string, double>? lopScores = null,
            Dictionary<string, double>? khoaScores = null, Dictionary<string, double>? chotScores = null,
            Dictionary<string, string>? notes = null, string? soQuyetDinh = null)
        {
            double tSV = ComputeTotalScore(db.TieuChis, svScores);
            double? tLop = lopScores != null ? ComputeTotalScore(db.TieuChis, lopScores) : null;
            double? tKhoa = khoaScores != null ? ComputeTotalScore(db.TieuChis, khoaScores) : null;
            double? tChot = chotScores != null ? ComputeTotalScore(db.TieuChis, chotScores) : null;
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
            new Dictionary<string, double>
            {
                ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 3, ["TC01.4.2"] = 8,
                ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
                ["TC03.1.3"] = 16, ["TC03.1.11"] = 2,
                ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.1"] = 2,
                ["TC05.1"] = 3, ["TC05.3.1"] = 4
            });

        // Minh chứng cho Nguyễn Thanh Thủy
        db.MinhChungs.AddRange(new[]
        {
            new MinhChung { MaMinhChung = "MC_160_1", MaChiTiet = "CT_PH20261_160_TC01.2.1", TenMinhChung = "Giấy chứng nhận tham gia Hội thảo NCKH Khoa CNTT", TenTapTin = "hoi_thao_nckh.pdf", DinhDang = "pdf", DungLuongMB = 1.24, NgayTaiLen = "2026-12-08", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_2", MaChiTiet = "CT_PH20261_160_TC01.4.2", TenMinhChung = "Bảng điểm học kỳ (GPA 3.45/4.0 - Giỏi)", TenTapTin = "bang_diem_hk.pdf", DinhDang = "pdf", DungLuongMB = 0.85, NgayTaiLen = "2026-12-08", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_3", MaChiTiet = "CT_PH20261_160_TC02.2.1", TenMinhChung = "Xác nhận hoàn thành Tuần SHCD đầu năm 2026", TenTapTin = "shcd_2026.png", DinhDang = "png", DungLuongMB = 1.60, NgayTaiLen = "2026-12-09", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_4", MaChiTiet = "CT_PH20261_160_TC03.1.3", TenMinhChung = "Giấy xác nhận tham gia hoạt động Đoàn - Hội", TenTapTin = "hoat_dong_doan_hoi.jpg", DinhDang = "jpg", DungLuongMB = 2.10, NgayTaiLen = "2026-12-09", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_5", MaChiTiet = "CT_PH20261_160_TC04.2.1", TenMinhChung = "Xác nhận tham gia Ngày Chủ nhật Xanh", TenTapTin = "chu_nhat_xanh.jpg", DinhDang = "jpg", DungLuongMB = 1.40, NgayTaiLen = "2026-12-10", TrangThaiDuyet = 1 },
            new MinhChung { MaMinhChung = "MC_160_6", MaChiTiet = "CT_PH20261_160_TC05.3.1", TenMinhChung = "Giấy khen Đoàn Trường năm học 2025-2026", TenTapTin = "giay_khen_doan_truong.png", DinhDang = "png", DungLuongMB = 2.80, NgayTaiLen = "2026-12-10", TrangThaiDuyet = 1 }
        });

        // Phiếu 2: Nguyễn Tiến Đạt (50.01.104.027) - DOT2026_1 - Lớp đã duyệt
        var datSv = new Dictionary<string, double>
        {
            ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 6, ["TC01.4.2"] = 8,
            ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
            ["TC03.1.3"] = 16, ["TC03.1.11"] = 2,
            ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.3"] = 8,
            ["TC05.1"] = 3, ["TC05.2.1"] = 3, ["TC05.3.1"] = 4
        };
        var datLop = new Dictionary<string, double>(datSv) { ["TC04.2.3"] = 4 };
        AddPhieu("PH20261_027", "50.01.104.027", "DOT2026_1", "2026-12-09", "DA_DUYET_LOP",
            datSv, datLop, notes: new() { ["TC04.2.3"] = "Chỉ xác nhận 1 đợt tình nguyện cấp Trường (-4đ)" });

        // Phiếu 3: Lý Ngọc My (50.01.104.092) - DOT2026_1 - Lớp đã duyệt
        var mySv = new Dictionary<string, double>
        {
            ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 3, ["TC01.4.2"] = 8,
            ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
            ["TC03.1.3"] = 12, ["TC03.1.11"] = 2,
            ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.2"] = 6,
            ["TC05.1"] = 3, ["TC05.2.2"] = 2
        };
        AddPhieu("PH20261_092", "50.01.104.092", "DOT2026_1", "2026-12-09", "DA_DUYET_LOP", mySv, new Dictionary<string, double>(mySv));

        // Phiếu 4: Nguyễn Ngọc Minh Hiển (50.01.104.045) - DOT2026_1 - Bản nháp (DA_TAO)
        AddPhieu("PH20261_045", "50.01.104.045", "DOT2026_1", null, "DA_TAO",
            new Dictionary<string, double>
            {
                ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.4.3"] = 6,
                ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
                ["TC03.1.3"] = 8, ["TC03.1.11"] = 2,
                ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.1"] = 2,
                ["TC05.1"] = 3
            });

        // Phiếu 5: Trần Minh Khôi (50.01.104.012) - DOT2026_1 - Đã nộp
        AddPhieu("PH20261_012", "50.01.104.012", "DOT2026_1", "2026-12-11", "DA_NOP",
            new Dictionary<string, double>
            {
                ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 6, ["TC01.4.1"] = 10,
                ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
                ["TC03.1.3"] = 16, ["TC03.1.11"] = 2,
                ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.2"] = 6,
                ["TC05.1"] = 3, ["TC05.3.1"] = 4
            });

        // Phiếu 6 & 7: Lớp 50.01.SPTIN.A - Đã duyệt Khoa để HĐ Trường xem xét
        var qaSv = new Dictionary<string, double>
        {
            ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 6, ["TC01.4.2"] = 8,
            ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
            ["TC03.1.3"] = 16, ["TC03.1.11"] = 2,
            ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.3"] = 8,
            ["TC05.1"] = 3, ["TC05.2.1"] = 3
        };
        AddPhieu("PH20261_201", "50.01.104.201", "DOT2026_1", "2026-12-07", "DA_DUYET_KHOA", qaSv, qaSv, qaSv);

        var mhSv = new Dictionary<string, double>
        {
            ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 3, ["TC01.4.3"] = 6,
            ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
            ["TC03.1.3"] = 12, ["TC03.1.11"] = 2,
            ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.1"] = 4,
            ["TC05.1"] = 3
        };
        AddPhieu("PH20261_202", "50.01.104.202", "DOT2026_1", "2026-12-08", "DA_DUYET_KHOA", mhSv, mhSv, mhSv);

        // Lịch sử các học kỳ trước cho Nguyễn Thanh Thủy (DOT2025_2, DOT2025_1) - Đã chốt chính thức
        var thuy252 = new Dictionary<string, double>
        {
            ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 6, ["TC01.4.2"] = 8,
            ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
            ["TC03.1.3"] = 16, ["TC03.1.11"] = 2,
            ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.3"] = 8,
            ["TC05.1"] = 3, ["TC05.3.1"] = 4
        };
        AddPhieu("PH20252_160", "50.01.104.160", "DOT2025_2", "2026-05-12", "DA_CHOT_CTSV",
            thuy252, thuy252, thuy252, thuy252, soQuyetDinh: "QĐ số 1420/QĐ-ĐHSP ngày 25/06/2026");

        var thuy251 = new Dictionary<string, double>
        {
            ["TC01.1.1"] = 1.5, ["TC01.1.2"] = 1.5, ["TC01.2.1"] = 3, ["TC01.4.2"] = 8,
            ["TC02.1.1"] = 2, ["TC02.1.5"] = 3, ["TC02.1.6"] = 2, ["TC02.1.8"] = 3, ["TC02.2.1"] = 10, ["TC02.3.1"] = 2,
            ["TC03.1.3"] = 12, ["TC03.1.11"] = 2,
            ["TC04.1.1"] = 2.5, ["TC04.1.2"] = 2.5, ["TC04.2.1"] = 4,
            ["TC05.1"] = 3, ["TC05.3.1"] = 4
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
                MaTieuChi = "TC04.2.3",
                NoiDung = "Em có tham gia đầy đủ chiến dịch Xuân tình nguyện cấp Trường (2 đợt) và có giấy chứng nhận bổ sung của BCH Đoàn Trường đính kèm. Kính đề nghị lớp và Khoa xem xét cập nhật lại mức điểm 8 điểm cho mục 4.2.3.",
                FileDinhKem = "chung_nhan_xtn_bo_sung.pdf",
                NgayGui = "2026-12-13",
                TrangThai = "CHO_XU_LY"
            },
            new DonKhieuNai
            {
                MaDon = "KN2025_009",
                MaPhieu = "PH20252_160",
                MaSV = "50.01.104.160",
                MaTieuChi = "TC03.1.1",
                NoiDung = "Cập nhật điểm cộng thành viên CLB Học thuật Khoa CNTT học kỳ 2.",
                FileDinhKem = "xac_nhan_clb.jpg",
                NgayGui = "2026-06-02",
                TrangThai = "CHAP_NHAN",
                CapXuLy = "KHOA",
                KetQuaPhanHoi = "Đã đối chiếu danh sách BCH Đoàn Khoa, cộng bổ sung +3 điểm thành viên CLB.",
                DiemSauXuLy = 3,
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
