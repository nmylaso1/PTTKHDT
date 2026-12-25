using System.Text.Json;
using HcmueDrl.Models;
using HcmueDrl.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DatabaseService>();
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// ============================================================================
// AUTH & DEMO ACCOUNTS (Không cần đăng ký - DB sẵn sàng)
// ============================================================================
app.MapGet("/api/auth/demo-accounts", (DatabaseService db) =>
{
    return db.Read(d => new
    {
        sinhViens = d.SinhViens.Select(s => new { s.MaSV, s.HoTen, s.MaLop, s.IsBCS, s.ChucVuLop }),
        canBos = d.CanBos.Select(c => new { c.MaCB, c.HoTen, c.VaiTro, c.MaKhoa, c.ChucDanh })
    });
});

app.MapPost("/api/auth/login", (LoginRequest req, DatabaseService db) =>
{
    return db.Read<IResult>(d =>
    {
        IResult BuildSvResult(SinhVien sv, string? forceUserType = null)
        {
            var lop = d.Lops.FirstOrDefault(l => l.MaLop == sv.MaLop);
            var khoa = d.Khoas.FirstOrDefault(k => k.MaKhoa == lop?.MaKhoa);
            return Results.Ok(new
            {
                userType = forceUserType ?? (sv.IsBCS ? "BCS" : "SINH_VIEN"),
                id = sv.MaSV,
                hoTen = sv.HoTen,
                maLop = sv.MaLop,
                tenLop = lop?.TenLop ?? sv.MaLop,
                maKhoa = lop?.MaKhoa ?? "",
                tenKhoa = khoa?.TenKhoa ?? "",
                isBCS = sv.IsBCS,
                chucVu = sv.ChucVuLop
            });
        }

        IResult BuildCbResult(CanBo cb)
        {
            var khoa = d.Khoas.FirstOrDefault(k => k.MaKhoa == cb.MaKhoa);
            var lops = d.Lops.Where(l => l.MaCVHT == cb.MaCB).ToList();
            return Results.Ok(new
            {
                userType = cb.VaiTro, // CVHT, KHOA, ADMIN_CTSV
                id = cb.MaCB,
                hoTen = cb.HoTen,
                maKhoa = cb.MaKhoa ?? "",
                tenKhoa = khoa?.TenKhoa ?? "Phòng CTCT-HSSV",
                chucDanh = cb.ChucDanh,
                assignedLops = lops.Select(l => l.MaLop).ToList()
            });
        }

        if (req.RoleType == "SV")
        {
            var sv = d.SinhViens.FirstOrDefault(s =>
                (s.MaSV.Equals(req.Username, StringComparison.OrdinalIgnoreCase) ||
                 s.Email.Equals(req.Username, StringComparison.OrdinalIgnoreCase)) &&
                DatabaseService.VerifyPassword(req.Password, s.MatKhau));
            if (sv == null)
                return Results.BadRequest(new { message = "Tài khoản sinh viên hoặc mật khẩu chưa chính xác." });
            return BuildSvResult(sv, "SINH_VIEN");
        }

        if (req.RoleType == "BCS_CVHT")
        {
            var svBcs = d.SinhViens.FirstOrDefault(s =>
                s.IsBCS &&
                (s.MaSV.Equals(req.Username, StringComparison.OrdinalIgnoreCase) ||
                 s.Email.Equals(req.Username, StringComparison.OrdinalIgnoreCase)) &&
                DatabaseService.VerifyPassword(req.Password, s.MatKhau));
            if (svBcs != null) return BuildSvResult(svBcs, "BCS");

            var cvht = d.CanBos.FirstOrDefault(c =>
                c.VaiTro == "CVHT" &&
                (c.MaCB.Equals(req.Username, StringComparison.OrdinalIgnoreCase) ||
                 c.Email.Equals(req.Username, StringComparison.OrdinalIgnoreCase)) &&
                DatabaseService.VerifyPassword(req.Password, c.MatKhau));
            if (cvht != null) return BuildCbResult(cvht);

            return Results.BadRequest(new { message = "Tài khoản không thuộc quyền Ban cán sự lớp / Cố vấn học tập hoặc sai mật khẩu." });
        }

        if (req.RoleType is not ("KHOA" or "ADMIN_CTSV"))
            return Results.BadRequest(new { message = "Vai trò đăng nhập không hợp lệ." });

        var cb = d.CanBos.FirstOrDefault(c =>
            c.VaiTro == req.RoleType &&
            (c.MaCB.Equals(req.Username, StringComparison.OrdinalIgnoreCase) ||
             c.Email.Equals(req.Username, StringComparison.OrdinalIgnoreCase)) &&
            DatabaseService.VerifyPassword(req.Password, c.MatKhau));
        if (cb == null)
            return Results.BadRequest(new { message = "Tài khoản không thuộc vai trò đã chọn hoặc sai mật khẩu." });

        return BuildCbResult(cb);
    });
});

// ============================================================================
// OVERVIEW / COMMON DATA
// ============================================================================
app.MapGet("/api/overview", (DatabaseService db) =>
{
    return db.Read(d => new
    {
        khoas = d.Khoas,
        lops = d.Lops,
        dots = d.DotDanhGias.OrderByDescending(x => x.MaDot).ToList(),
        tieuChis = DatabaseService.GetOrderedTieuChis(d.TieuChis),
        leafIds = DatabaseService.GetLeafTieuChiIds(d.TieuChis)
    });
});

// ============================================================================
// SINH VIÊN: TỰ ĐÁNH GIÁ, MINH CHỨNG, KHIẾU NẠI, TRA CỨU
// ============================================================================
app.MapGet("/api/sv/phieu", (string maSV, string maDot, DatabaseService db) =>
{
    var existing = db.Read<IResult?>(d =>
    {
        var sv = d.SinhViens.FirstOrDefault(s => s.MaSV == maSV);
        var dot = d.DotDanhGias.FirstOrDefault(x => x.MaDot == maDot);
        if (sv == null || dot == null) return Results.NotFound(new { message = "Không tìm thấy sinh viên hoặc đợt đánh giá." });

        var phieu = d.PhieuDanhGias.FirstOrDefault(p => p.MaSV == maSV && p.MaDot == maDot);
        if (phieu == null) return null;

        var chiTiets = d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToList();
        var ctIds = chiTiets.Select(c => c.MaChiTiet).ToHashSet();
        var minhChungs = d.MinhChungs.Where(m => ctIds.Contains(m.MaChiTiet)).ToList();
        return Results.Ok(new { phieu, chiTiets, minhChungs, dot });
    });
    if (existing != null) return existing;

    return db.Write<IResult>(d =>
    {
        var sv = d.SinhViens.FirstOrDefault(s => s.MaSV == maSV);
        var dot = d.DotDanhGias.FirstOrDefault(x => x.MaDot == maDot);
        if (sv == null || dot == null) return Results.NotFound(new { message = "Không tìm thấy sinh viên hoặc đợt đánh giá." });

        var phieu = d.PhieuDanhGias.FirstOrDefault(p => p.MaSV == maSV && p.MaDot == maDot);
        var leafIds = DatabaseService.GetLeafTieuChiIds(d.TieuChis);

        if (phieu == null)
        {
            phieu = new PhieuDanhGiaRenLuyen
            {
                MaPhieu = $"PH_{maDot}_{maSV.Replace(".", "")}",
                MaSV = maSV,
                MaDot = maDot,
                TrangThai = "DA_TAO",
                TongDiemSV = 0
            };
            d.PhieuDanhGias.Add(phieu);

            foreach (var tc in d.TieuChis.Where(t => leafIds.Contains(t.MaTieuChi)))
            {
                d.ChiTietPhieus.Add(new ChiTietPhieuDanhGia
                {
                    MaChiTiet = $"CT_{phieu.MaPhieu}_{tc.MaTieuChi}",
                    MaPhieu = phieu.MaPhieu,
                    MaTieuChi = tc.MaTieuChi,
                    DiemSV = tc.DiemMacDinh
                });
            }
            phieu.TongDiemSV = DatabaseService.ComputeTotalScore(d.TieuChis,
                d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToDictionary(c => c.MaTieuChi, c => c.DiemSV));
        }

        var chiTiets = d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToList();
        var ctIds = chiTiets.Select(c => c.MaChiTiet).ToHashSet();
        var minhChungs = d.MinhChungs.Where(m => ctIds.Contains(m.MaChiTiet)).ToList();

        return Results.Ok(new { phieu, chiTiets, minhChungs, dot });
    });
});

app.MapPost("/api/sv/phieu/save", (SavePhieuRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var phieu = d.PhieuDanhGias.FirstOrDefault(p => p.MaPhieu == req.MaPhieu);
        if (phieu == null) return Results.NotFound(new { message = "Không tìm thấy phiếu đánh giá." });

        var dot = d.DotDanhGias.FirstOrDefault(x => x.MaDot == phieu.MaDot);
        if (dot == null || dot.TrangThai != "DANG_MO")
            return Results.BadRequest(new { message = "Đợt đánh giá đã đóng, không thể chỉnh sửa hoặc nộp phiếu (QN02)." });

        // QN08 / Vấn đề 2: Chống ghi nhận trùng hoặc sửa khi đã chốt
        if (phieu.TrangThai is "DA_DUYET_LOP" or "DA_DUYET_KHOA" or "DA_CHOT_CTSV")
            return Results.BadRequest(new { message = $"Phiếu đang ở trạng thái '{phieu.TrangThai}', không thể tự chỉnh sửa (YP01)." });

        if (req.Submit && phieu.TrangThai == "DA_NOP" && !req.AllowResubmit)
        {
            return Results.Ok(new
            {
                alreadySubmitted = true,
                message = "Phiếu đã được nộp trước đó. Hệ thống đã bỏ qua thao tác gửi lặp để tránh trùng dữ liệu (QN08).",
                phieu
            });
        }

        // RB7: Kiểm tra thời hạn nộp phiếu SV (ngayBD_SV <= ngayNop <= ngayKT_SV)
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        if (req.Submit && (string.Compare(today, dot.NgayBD_SV, StringComparison.Ordinal) < 0 ||
                           string.Compare(today, dot.NgayKT_SV, StringComparison.Ordinal) > 0))
            return Results.BadRequest(new { message = $"Thời gian tự đánh giá hợp lệ từ {dot.NgayBD_SV} đến {dot.NgayKT_SV} theo quy định RB7." });

        var leafIds = DatabaseService.GetLeafTieuChiIds(d.TieuChis);
        var tcMap = d.TieuChis.ToDictionary(t => t.MaTieuChi);
        var chiTiets = d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToList();

        // RB3, RB4: Kiểm tra điểm từng tiêu chí lá (cho phép điểm cộng hoặc điểm trừ theo tiêu chí)
        foreach (var item in req.Scores)
        {
            if (!leafIds.Contains(item.MaTieuChi))
                return Results.BadRequest(new { message = $"Tiêu chí {item.MaTieuChi} là tiêu chí nhóm, không được chấm trực tiếp (RB3)." });

            if (!tcMap.TryGetValue(item.MaTieuChi, out var tc))
                return Results.BadRequest(new { message = $"Không tìm thấy tiêu chí {item.MaTieuChi}." });

            var minAllowed = Math.Min(0, tc.DiemToiDa);
            var maxAllowed = Math.Max(0, tc.DiemToiDa);
            if (item.DiemSV < minAllowed || item.DiemSV > maxAllowed)
                return Results.BadRequest(new { message = $"Điểm tiêu chí {tc.MaTieuChi} phải nằm trong khoảng [{minAllowed}, {maxAllowed}] (RB4).", field = tc.MaTieuChi });
        }

        // Cập nhật điểm
        foreach (var item in req.Scores)
        {
            var ct = chiTiets.FirstOrDefault(c => c.MaTieuChi == item.MaTieuChi);
            if (ct != null) ct.DiemSV = item.DiemSV;
        }

        // Tính tổng điểm có giới hạn trần từng mục (20/25/20/25/10) và [0, 100]
        var tong = DatabaseService.ComputeTotalScore(d.TieuChis, chiTiets.ToDictionary(c => c.MaTieuChi, c => c.DiemSV));

        // RB9: Nếu gửi phiếu (Submit), mọi tiêu chí yêu cầu minh chứng có diemSV > 0 phải có ít nhất 1 minh chứng hợp lệ
        if (req.Submit)
        {
            var missing = new List<string>();
            foreach (var ct in chiTiets)
            {
                var tc = tcMap[ct.MaTieuChi];
                if (tc.YeuCauMinhChung && ct.DiemSV > 0)
                {
                    var hasMc = d.MinhChungs.Any(m => m.MaChiTiet == ct.MaChiTiet && m.TrangThaiDuyet != -1);
                    if (!hasMc) missing.Add($"{tc.MaTieuChi} ({tc.TenTieuChi})");
                }
            }
            if (missing.Count > 0)
            {
                return Results.BadRequest(new
                {
                    message = "Chưa thể gửi phiếu do thiếu minh chứng bắt buộc (RB9) ở các mục sau:",
                    missingCriteria = missing
                });
            }

            phieu.TrangThai = "DA_NOP";
            phieu.NgayNop = today;
        }

        phieu.TongDiemSV = tong;

        d.NhatKys.Insert(0, new NhatKyThaoTac
        {
            Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
            ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            NguoiThucHien = phieu.MaSV,
            VaiTro = "SINH_VIEN",
            HanhDong = req.Submit ? "Gửi phiếu tự đánh giá" : "Lưu nháp phiếu",
            ChiTiet = $"Phiếu {phieu.MaPhieu} - Tổng điểm SV: {phieu.TongDiemSV}/100"
        });

        return Results.Ok(new
        {
            alreadySubmitted = false,
            message = req.Submit ? "Đã gửi phiếu tự đánh giá thành công!" : "Đã lưu bản nháp phiếu đánh giá.",
            phieu
        });
    });
});

app.MapPost("/api/sv/minhchung", (AddMinhChungRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var ct = d.ChiTietPhieus.FirstOrDefault(c => c.MaChiTiet == req.MaChiTiet);
        if (ct == null) return Results.NotFound(new { message = "Không tìm thấy chi tiết tiêu chí." });

        // RB8: Định dạng PDF, JPG, JPEG, PNG và dung lượng <= 5 MB
        var ext = Path.GetExtension(req.TenTapTin).TrimStart('.').ToLowerInvariant();
        if (ext is not ("pdf" or "jpg" or "jpeg" or "png"))
            return Results.BadRequest(new { message = $"Định dạng '.{ext}' không hợp lệ. Chỉ chấp nhận PDF, JPG, JPEG, PNG (RB8)." });

        if (req.DungLuongMB <= 0 || req.DungLuongMB > 5.0)
            return Results.BadRequest(new { message = $"Dung lượng tệp ({req.DungLuongMB:0.##} MB) vượt quá giới hạn tối đa 5.0 MB (RB8)." });

        var mc = new MinhChung
        {
            MaMinhChung = $"MC_{DateTime.Now:yyyyMMddHHmmssfff}",
            MaChiTiet = req.MaChiTiet,
            TenMinhChung = string.IsNullOrWhiteSpace(req.TenMinhChung) ? req.TenTapTin : req.TenMinhChung.Trim(),
            TenTapTin = req.TenTapTin.Trim(),
            DinhDang = ext,
            DungLuongMB = Math.Round(req.DungLuongMB, 2),
            NgayTaiLen = DateTime.Now.ToString("yyyy-MM-dd"),
            TrangThaiDuyet = 1
        };
        d.MinhChungs.Add(mc);
        return Results.Ok(mc);
    });
});

app.MapDelete("/api/sv/minhchung/{id}", (string id, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var mc = d.MinhChungs.FirstOrDefault(m => m.MaMinhChung == id);
        if (mc == null) return Results.NotFound();
        d.MinhChungs.Remove(mc);
        return Results.Ok(new { deleted = id });
    });
});

app.MapGet("/api/sv/history", (string maSV, DatabaseService db) =>
{
    return db.Read(d =>
    {
        var phieus = d.PhieuDanhGias.Where(p => p.MaSV == maSV)
            .OrderByDescending(p => p.MaDot)
            .Select(p =>
            {
                var dot = d.DotDanhGias.FirstOrDefault(x => x.MaDot == p.MaDot);
                var cts = d.ChiTietPhieus.Where(c => c.MaPhieu == p.MaPhieu).ToList();
                var roots = d.TieuChis.Where(t => t.MaTieuChiCha == null).OrderBy(t => t.ThuTu).Select(r =>
                {
                    var prefix = r.MaTieuChi;
                    var matching = cts.Where(c => c.MaTieuChi.StartsWith(prefix)).ToList();
                    return new
                    {
                        r.MaTieuChi,
                        r.TenTieuChi,
                        r.DiemToiDa,
                        diemSV = Math.Clamp(matching.Sum(m => m.DiemSV), 0, r.DiemToiDa),
                        diemLop = matching.Any(m => m.DiemLop.HasValue) ? Math.Clamp(matching.Sum(m => m.DiemLop ?? 0), 0, r.DiemToiDa) : (double?)null,
                        diemKhoa = matching.Any(m => m.DiemKhoa.HasValue) ? Math.Clamp(matching.Sum(m => m.DiemKhoa ?? 0), 0, r.DiemToiDa) : (double?)null,
                        diemChot = matching.Any(m => m.DiemChot.HasValue) ? Math.Clamp(matching.Sum(m => m.DiemChot ?? 0), 0, r.DiemToiDa) : (double?)null
                    };
                }).ToList();

                return new { phieu = p, dot, nhomDiem = roots };
            }).ToList();
        return phieus;
    });
});

app.MapGet("/api/sv/khieunai", (string maSV, DatabaseService db) =>
{
    return db.Read(d => d.DonKhieuNais.Where(k => k.MaSV == maSV).OrderByDescending(k => k.NgayGui).ToList());
});

app.MapPost("/api/sv/khieunai", (CreateKhieuNaiRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        if (string.IsNullOrWhiteSpace(req.NoiDung))
            return Results.BadRequest(new { message = "Vui lòng nhập lý do/nội dung phản hồi." });

        var don = new DonKhieuNai
        {
            MaDon = $"KN{DateTime.Now:yyyyMMddHHmmss}",
            MaPhieu = req.MaPhieu,
            MaSV = req.MaSV,
            MaTieuChi = req.MaTieuChi,
            NoiDung = req.NoiDung.Trim(),
            FileDinhKem = string.IsNullOrWhiteSpace(req.FileDinhKem) ? null : req.FileDinhKem.Trim(),
            NgayGui = DateTime.Now.ToString("yyyy-MM-dd"),
            TrangThai = "CHO_XU_LY"
        };
        d.DonKhieuNais.Add(don);
        return Results.Ok(don);
    });
});

// ============================================================================
// CẤP LỚP (BCS / CVHT): ĐỐI SOÁT, CHẤM ĐIỂM, LẬP BIÊN BẢN, XỬ LÝ PHẢN HỒI
// ============================================================================
app.MapGet("/api/lop/danhsach", (string maLop, string maDot, DatabaseService db) =>
{
    return db.Read<IResult>(d =>
    {
        var lop = d.Lops.FirstOrDefault(l => l.MaLop == maLop);
        if (lop == null) return Results.NotFound(new { message = "Không tìm thấy lớp." });

        var svs = d.SinhViens.Where(s => s.MaLop == maLop).OrderBy(s => s.MaSV).ToList();
        var rows = svs.Select(sv =>
        {
            var phieu = d.PhieuDanhGias.FirstOrDefault(p => p.MaSV == sv.MaSV && p.MaDot == maDot);
            var cts = phieu != null ? d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToList() : new();
            var ctIds = cts.Select(c => c.MaChiTiet).ToHashSet();
            var mcs = d.MinhChungs.Where(m => ctIds.Contains(m.MaChiTiet)).ToList();
            return new { sinhVien = sv, phieu, chiTiets = cts, minhChungs = mcs };
        }).ToList();

        var bienBan = d.BienBanHopLops.FirstOrDefault(b => b.MaLop == maLop && b.MaDot == maDot);
        return Results.Ok(new { lop, rows, bienBan });
    });
});

app.MapPost("/api/lop/cham", (LopChamRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var phieu = d.PhieuDanhGias.FirstOrDefault(p => p.MaPhieu == req.MaPhieu);
        if (phieu == null) return Results.NotFound(new { message = "Không tìm thấy phiếu." });

        var sv = d.SinhViens.FirstOrDefault(s => s.MaSV == phieu.MaSV);
        if (sv == null) return Results.NotFound();

        if (req.RequestSupplement)
        {
            phieu.TrangThai = "YEU_CAU_BO_SUNG";
            d.NhatKys.Insert(0, new NhatKyThaoTac
            {
                Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
                ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                NguoiThucHien = req.NguoiCham,
                VaiTro = "CAP_LOP",
                HanhDong = "Yêu cầu bổ sung minh chứng",
                ChiTiet = $"Phiếu {phieu.MaPhieu} ({sv.HoTen})"
            });
            return Results.Ok(new { message = "Đã gửi yêu cầu sinh viên bổ sung minh chứng.", phieu });
        }

        // RB7 & RB11: Kiểm tra hạn duyệt cấp lớp và biên bản họp lớp (> 50% đồng thuận)
        if (req.Approve)
        {
            var dot = d.DotDanhGias.FirstOrDefault(x => x.MaDot == phieu.MaDot);
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            if (dot != null && string.Compare(today, dot.NgayKT_Lop, StringComparison.Ordinal) > 0)
                return Results.BadRequest(new { message = $"Đã quá hạn xét duyệt cấp Lớp ({dot.NgayKT_Lop}) theo quy định RB7." });

            var bb = d.BienBanHopLops.FirstOrDefault(b => b.MaLop == sv.MaLop && b.MaDot == phieu.MaDot);
            if (bb == null || bb.TyLeDongThuan <= 50)
            {
                return Results.BadRequest(new
                {
                    message = "Chưa đủ điều kiện duyệt cấp lớp (RB11): Lớp phải có Biên bản họp lớp với tỷ lệ đồng thuận > 50% trước khi duyệt phiếu."
                });
            }
        }

        var tcMap = d.TieuChis.ToDictionary(t => t.MaTieuChi);
        var chiTiets = d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToList();

        foreach (var item in req.Scores)
        {
            var ct = chiTiets.FirstOrDefault(c => c.MaTieuChi == item.MaTieuChi);
            if (ct == null) continue;
            var tc = tcMap[ct.MaTieuChi];

            var minAllowed = Math.Min(0, tc.DiemToiDa);
            var maxAllowed = Math.Max(0, tc.DiemToiDa);
            if (item.DiemLop < minAllowed || item.DiemLop > maxAllowed)
                return Results.BadRequest(new { message = $"Điểm lớp ở mục {tc.MaTieuChi} phải trong [{minAllowed}, {maxAllowed}] (RB4)." });

            // RB10: Khi điểm lớp khác điểm SV thì bắt buộc phải có ghi chú điều chỉnh
            if (item.DiemLop != ct.DiemSV && string.IsNullOrWhiteSpace(item.GhiChu))
                return Results.BadRequest(new { message = $"Tiêu chí {tc.MaTieuChi}: Điểm lớp ({item.DiemLop}) khác điểm SV ({ct.DiemSV}) nên bắt buộc phải nhập lý do điều chỉnh (RB10)." });

            ct.DiemLop = item.DiemLop;
            if (!string.IsNullOrWhiteSpace(item.GhiChu)) ct.GhiChuDieuChinh = item.GhiChu.Trim();
        }

        phieu.TongDiemLop = DatabaseService.ComputeTotalScore(d.TieuChis, chiTiets.ToDictionary(c => c.MaTieuChi, c => c.DiemLop ?? c.DiemSV));
        if (req.Approve) phieu.TrangThai = "DA_DUYET_LOP";

        d.NhatKys.Insert(0, new NhatKyThaoTac
        {
            Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
            ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            NguoiThucHien = req.NguoiCham,
            VaiTro = "CAP_LOP",
            HanhDong = req.Approve ? "Duyệt phiếu cấp lớp" : "Lưu điểm chấm cấp lớp",
            ChiTiet = $"Phiếu {phieu.MaPhieu} ({sv.HoTen}) - Tổng điểm lớp: {phieu.TongDiemLop}/100"
        });

        return Results.Ok(new { message = req.Approve ? "Đã xác nhận & duyệt phiếu cấp lớp!" : "Đã lưu điểm chấm cấp lớp.", phieu });
    });
});

app.MapPost("/api/lop/bienban", (SaveBienBanRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var lop = d.Lops.FirstOrDefault(l => l.MaLop == req.MaLop);
        if (lop == null) return Results.NotFound(new { message = "Không tìm thấy lớp." });

        // RB11: siSoCoMat >= 0, siSoVang >= 0, siSoCoMat + siSoVang == lop.SiSo, 0 <= tyLeDongThuan <= 100
        if (req.SiSoCoMat < 0 || req.SiSoVang < 0)
            return Results.BadRequest(new { message = "Sĩ số có mặt và vắng mặt không được âm (RB11)." });

        if (req.SiSoCoMat + req.SiSoVang != lop.SiSo)
            return Results.BadRequest(new { message = $"Tổng sĩ số có mặt ({req.SiSoCoMat}) + vắng ({req.SiSoVang}) = {req.SiSoCoMat + req.SiSoVang} phải bằng sĩ số lớp ({lop.SiSo}) (RB11)." });

        if (req.TyLeDongThuan < 0 || req.TyLeDongThuan > 100)
            return Results.BadRequest(new { message = "Tỷ lệ đồng thuận phải nằm trong khoảng [0, 100]% (RB11)." });

        var bb = d.BienBanHopLops.FirstOrDefault(b => b.MaLop == req.MaLop && b.MaDot == req.MaDot);
        if (bb == null)
        {
            bb = new BienBanHopLop
            {
                MaBienBan = $"BB_{req.MaDot}_{req.MaLop.Replace(".", "")}",
                MaLop = req.MaLop,
                MaDot = req.MaDot
            };
            d.BienBanHopLops.Add(bb);
        }

        bb.ThoiGianHop = req.ThoiGianHop;
        bb.DiaDiem = req.DiaDiem;
        bb.SiSoCoMat = req.SiSoCoMat;
        bb.SiSoVang = req.SiSoVang;
        bb.TyLeDongThuan = Math.Round(req.TyLeDongThuan, 1);
        bb.YKienNhanXet = req.YKienNhanXet;
        bb.FileBienBanURL = string.IsNullOrWhiteSpace(req.FileBienBanURL) ? $"BienBan_{req.MaLop}_{req.MaDot}.pdf" : req.FileBienBanURL;
        bb.NgayLap = DateTime.Now.ToString("yyyy-MM-dd");

        return Results.Ok(new { message = "Đã lưu biên bản họp lớp thành công!", bienBan = bb });
    });
});

app.MapGet("/api/lop/khieunai", (string maLop, DatabaseService db) =>
{
    return db.Read(d =>
    {
        var svMap = d.SinhViens.Where(s => s.MaLop == maLop).ToDictionary(s => s.MaSV);
        // Khoa chỉ xem các đơn vượt thẩm quyền được CVHT chuyển lên (CapXuLy == KHOA hoặc CHUYEN_KHOA)
        return d.DonKhieuNais.Where(k => svMap.ContainsKey(k.MaSV) && (k.CapXuLy == "KHOA" || k.TrangThai == "CHUYEN_KHOA"))
            .OrderByDescending(k => k.NgayGui)
            .Select(k => new { don = k, sinhVien = svMap[k.MaSV] })
            .ToList();
    });
});

// ============================================================================
// CẤP KHOA (HỘI ĐỒNG KHOA)
// ============================================================================
app.MapGet("/api/khoa/danhsach", (string maKhoa, string maDot, DatabaseService db) =>
{
    return db.Read(d =>
    {
        var lops = d.Lops.Where(l => string.IsNullOrEmpty(maKhoa) || l.MaKhoa == maKhoa).ToList();
        var data = lops.Select(lop =>
        {
            var svs = d.SinhViens.Where(s => s.MaLop == lop.MaLop).ToList();
            var phieus = svs.Select(sv =>
            {
                var p = d.PhieuDanhGias.FirstOrDefault(x => x.MaSV == sv.MaSV && x.MaDot == maDot);
                return new { sinhVien = sv, phieu = p };
            }).ToList();
            var bb = d.BienBanHopLops.FirstOrDefault(b => b.MaLop == lop.MaLop && b.MaDot == maDot);
            var cvht = d.CanBos.FirstOrDefault(c => c.MaCB == lop.MaCVHT);
            return new { lop, cvht = cvht?.HoTen ?? "", bienBan = bb, phieus };
        }).ToList();
        return data;
    });
});

app.MapPost("/api/khoa/duyet-lop", (KhoaDuyetRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var dot = d.DotDanhGias.FirstOrDefault(x => x.MaDot == req.MaDot);
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        if (dot != null && string.Compare(today, dot.NgayKT_Khoa, StringComparison.Ordinal) > 0)
            return Results.BadRequest(new { message = $"Đã quá hạn xét duyệt cấp Khoa ({dot.NgayKT_Khoa}) theo quy định RB7." });

        var svIds = d.SinhViens.Where(s => s.MaLop == req.MaLop).Select(s => s.MaSV).ToHashSet();
        var phieus = d.PhieuDanhGias.Where(p => svIds.Contains(p.MaSV) && p.MaDot == req.MaDot).ToList();
        var approvedCount = 0;

        foreach (var p in phieus)
        {
            if (p.TrangThai == "DA_DUYET_LOP" || p.TrangThai == "DA_DUYET_KHOA")
            {
                var cts = d.ChiTietPhieus.Where(c => c.MaPhieu == p.MaPhieu).ToList();
                foreach (var c in cts)
                {
                    if (!c.DiemKhoa.HasValue) c.DiemKhoa = c.DiemLop ?? c.DiemSV;
                }
                p.TongDiemKhoa = DatabaseService.ComputeTotalScore(d.TieuChis, cts.ToDictionary(c => c.MaTieuChi, c => c.DiemKhoa ?? 0));
                p.XepLoai = DatabaseService.TinhXepLoai(p.TongDiemKhoa.Value);
                p.TrangThai = "DA_DUYET_KHOA";
                approvedCount++;
            }
        }

        d.NhatKys.Insert(0, new NhatKyThaoTac
        {
            Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
            ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            NguoiThucHien = req.NguoiDuyet,
            VaiTro = "KHOA",
            HanhDong = "Thẩm định & duyệt cấp Khoa",
            ChiTiet = $"Lớp {req.MaLop} ({approvedCount} phiếu) chuyển lên Hội đồng Trường"
        });

        return Results.Ok(new { message = $"Đã thẩm định và phê duyệt {approvedCount} phiếu của lớp {req.MaLop} chuyển lên cấp Trường.", approvedCount });
    });
});

app.MapGet("/api/khoa/khieunai", (string maKhoa, DatabaseService db) =>
{
    return db.Read(d =>
    {
        var lopIds = d.Lops.Where(l => string.IsNullOrEmpty(maKhoa) || l.MaKhoa == maKhoa).Select(l => l.MaLop).ToHashSet();
        var svMap = d.SinhViens.Where(s => lopIds.Contains(s.MaLop)).ToDictionary(s => s.MaSV);
        // Khoa chỉ xem các đơn vượt thẩm quyền được CVHT chuyển lên (CapXuLy == KHOA hoặc CHUYEN_KHOA)
        return d.DonKhieuNais.Where(k => svMap.ContainsKey(k.MaSV) && (k.CapXuLy == "KHOA" || k.TrangThai == "CHUYEN_KHOA"))
            .OrderByDescending(k => k.NgayGui)
            .Select(k => new { don = k, sinhVien = svMap[k.MaSV] })
            .ToList();
    });
});

app.MapPost("/api/khieunai/{id}/xuly", (string id, XuLyKhieuNaiRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var don = d.DonKhieuNais.FirstOrDefault(k => k.MaDon == id);
        if (don == null) return Results.NotFound(new { message = "Không tìm thấy đơn khiếu nại." });
        if (string.IsNullOrWhiteSpace(req.KetQuaPhanHoi))
            return Results.BadRequest(new { message = "Vui lòng nhập nội dung phản hồi cho sinh viên." });

        if (req.ChuyenKhoa)
        {
            don.TrangThai = "CHUYEN_KHOA";
            don.CapXuLy = "KHOA";
            don.KetQuaPhanHoi = $"Chuyển Hội đồng Khoa: {req.KetQuaPhanHoi.Trim()}";
            don.NguoiXuLy = req.NguoiXuLy;
            don.NgayGiaiQuyet = DateTime.Now.ToString("yyyy-MM-dd");
            return Results.Ok(don);
        }

        don.TrangThai = req.ChapNhan ? "CHAP_NHAN" : "TU_CHOI";
        don.KetQuaPhanHoi = req.KetQuaPhanHoi.Trim();
        don.NguoiXuLy = req.NguoiXuLy;
        don.NgayGiaiQuyet = DateTime.Now.ToString("yyyy-MM-dd");

        if (req.ChapNhan && req.DiemMoi.HasValue)
        {
            var tc = d.TieuChis.FirstOrDefault(t => t.MaTieuChi == don.MaTieuChi);
            var minAllowed = tc != null ? Math.Min(0, tc.DiemToiDa) : 0;
            var maxAllowed = tc != null ? Math.Max(0, tc.DiemToiDa) : 100;
            if (tc != null && (req.DiemMoi.Value < minAllowed || req.DiemMoi.Value > maxAllowed))
                return Results.BadRequest(new { message = $"Điểm mới phải nằm trong [{minAllowed}, {maxAllowed}] (RB4)." });

            don.DiemSauXuLy = req.DiemMoi.Value;
            var ct = d.ChiTietPhieus.FirstOrDefault(c => c.MaPhieu == don.MaPhieu && c.MaTieuChi == don.MaTieuChi);
            var phieu = d.PhieuDanhGias.FirstOrDefault(p => p.MaPhieu == don.MaPhieu);
            if (ct != null && phieu != null)
            {
                ct.DiemLop = req.DiemMoi.Value;
                if (phieu.TrangThai is "DA_DUYET_KHOA" or "DA_CHOT_CTSV") ct.DiemKhoa = req.DiemMoi.Value;
                ct.GhiChuDieuChinh = $"Giải quyết khiếu nại {don.MaDon}: {req.KetQuaPhanHoi}";
                var allCt = d.ChiTietPhieus.Where(c => c.MaPhieu == phieu.MaPhieu).ToList();
                phieu.TongDiemLop = DatabaseService.ComputeTotalScore(d.TieuChis, allCt.ToDictionary(c => c.MaTieuChi, c => c.DiemLop ?? c.DiemSV));
                if (phieu.TongDiemKhoa.HasValue)
                    phieu.TongDiemKhoa = DatabaseService.ComputeTotalScore(d.TieuChis, allCt.ToDictionary(c => c.MaTieuChi, c => c.DiemKhoa ?? c.DiemLop ?? c.DiemSV));
            }
        }

        return Results.Ok(new { message = "Đã cập nhật kết quả giải quyết khiếu nại.", don });
    });
});

// ============================================================================
// ADMIN / PHÒNG CTCT-HSSV / HỘI ĐỒNG TRƯỜNG
// ============================================================================
app.MapPost("/api/admin/dot", (DotDanhGia req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        // RB1: ngayBD_SV <= ngayKT_SV <= ngayKT_Lop <= ngayKT_Khoa <= ngayCongBo
        if (string.Compare(req.NgayBD_SV, req.NgayKT_SV, StringComparison.Ordinal) > 0 ||
            string.Compare(req.NgayKT_SV, req.NgayKT_Lop, StringComparison.Ordinal) > 0 ||
            string.Compare(req.NgayKT_Lop, req.NgayKT_Khoa, StringComparison.Ordinal) > 0 ||
            string.Compare(req.NgayKT_Khoa, req.NgayCongBo, StringComparison.Ordinal) > 0)
        {
            return Results.BadRequest(new { message = "Thứ tự mốc thời gian không hợp lệ (RB1): Ngày BĐ SV ≤ Hạn SV ≤ Hạn Lớp ≤ Hạn Khoa ≤ Ngày Công bố." });
        }

        var existing = d.DotDanhGias.FirstOrDefault(x => x.MaDot == req.MaDot);
        if (existing == null)
        {
            d.DotDanhGias.Add(req);
        }
        else
        {
            existing.TenDot = req.TenDot;
            existing.HocKy = req.HocKy;
            existing.NamHoc = req.NamHoc;
            existing.NgayBD_SV = req.NgayBD_SV;
            existing.NgayKT_SV = req.NgayKT_SV;
            existing.NgayKT_Lop = req.NgayKT_Lop;
            existing.NgayKT_Khoa = req.NgayKT_Khoa;
            existing.NgayCongBo = req.NgayCongBo;
            existing.TrangThai = req.TrangThai;
        }
        return Results.Ok(req);
    });
});

app.MapPost("/api/admin/tieuchi", (TieuChi req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        if (req.MaTieuChiCha == req.MaTieuChi)
            return Results.BadRequest(new { message = "Tiêu chí không thể tự làm cha của chính nó (RB6)." });

        var existing = d.TieuChis.FirstOrDefault(t => t.MaTieuChi == req.MaTieuChi);
        if (existing == null) d.TieuChis.Add(req);
        else
        {
            existing.TenTieuChi = req.TenTieuChi;
            existing.DiemToiDa = req.DiemToiDa;
            existing.DiemMacDinh = req.DiemMacDinh;
            existing.YeuCauMinhChung = req.YeuCauMinhChung;
            existing.ThuTu = req.ThuTu;
        }
        return Results.Ok(req);
    });
});

app.MapDelete("/api/admin/tieuchi/{id}", (string id, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        if (d.TieuChis.Any(t => t.MaTieuChiCha == id))
            return Results.BadRequest(new { message = "Không thể xóa tiêu chí nhóm đang có tiêu chí con (RB6)." });

        if (d.ChiTietPhieus.Any(c => c.MaTieuChi == id))
            return Results.BadRequest(new { message = "Không thể xóa tiêu chí đã có dữ liệu chấm điểm (RB3)." });

        var removed = d.TieuChis.RemoveAll(t => t.MaTieuChi == id);
        return removed > 0 ? Results.Ok(new { message = "Đã xóa tiêu chí." }) : Results.NotFound();
    });
});

app.MapPost("/api/admin/chot-congbo", (ChotCongBoRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        var phieus = d.PhieuDanhGias.Where(p => p.MaDot == req.MaDot && p.TrangThai == "DA_DUYET_KHOA").ToList();
        foreach (var p in phieus)
        {
            var cts = d.ChiTietPhieus.Where(c => c.MaPhieu == p.MaPhieu).ToList();
            foreach (var c in cts) c.DiemChot = c.DiemKhoa ?? c.DiemLop ?? c.DiemSV;
            p.TongDiemChinhThuc = DatabaseService.ComputeTotalScore(d.TieuChis, cts.ToDictionary(c => c.MaTieuChi, c => c.DiemChot ?? 0));
            p.XepLoai = DatabaseService.TinhXepLoai(p.TongDiemChinhThuc.Value);
            p.SoQuyetDinh = req.SoQuyetDinh;
            p.TrangThai = "DA_CHOT_CTSV";
        }

        d.NhatKys.Insert(0, new NhatKyThaoTac
        {
            Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
            ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            NguoiThucHien = req.NguoiChot,
            VaiTro = "ADMIN_CTSV",
            HanhDong = "Ban hành Quyết định & Công bố kết quả",
            ChiTiet = $"Đợt {req.MaDot} ({phieus.Count} phiếu) - {req.SoQuyetDinh}"
        });

        return Results.Ok(new { message = $"Đã chốt và công bố chính thức {phieus.Count} phiếu với {req.SoQuyetDinh}.", count = phieus.Count });
    });
});

app.MapGet("/api/admin/thongke", (string maDot, string? maKhoa, DatabaseService db) =>
{
    return db.Read(d =>
    {
        var lops = d.Lops.Where(l => string.IsNullOrEmpty(maKhoa) || l.MaKhoa == maKhoa).ToList();
        var lopIds = lops.Select(l => l.MaLop).ToHashSet();
        var svs = d.SinhViens.Where(s => lopIds.Contains(s.MaLop)).ToList();
        var svIds = svs.Select(s => s.MaSV).ToHashSet();

        var phieus = d.PhieuDanhGias.Where(p => p.MaDot == maDot && svIds.Contains(p.MaSV)).ToList();
        double getScore(PhieuDanhGiaRenLuyen p) => p.TongDiemChinhThuc ?? p.TongDiemKhoa ?? p.TongDiemLop ?? p.TongDiemSV;

        var scores = phieus.Select(p => new { phieu = p, score = getScore(p), xepLoai = DatabaseService.TinhXepLoai(getScore(p)) }).ToList();
        var dist = new
        {
            xuatSac = scores.Count(x => x.score >= 90),
            tot = scores.Count(x => x.score >= 80 && x.score < 90),
            kha = scores.Count(x => x.score >= 65 && x.score < 80),
            trungBinh = scores.Count(x => x.score >= 50 && x.score < 65),
            yeuKem = scores.Count(x => x.score < 50)
        };

        var lopStats = lops.Select(l =>
        {
            var lSvIds = svs.Where(s => s.MaLop == l.MaLop).Select(s => s.MaSV).ToHashSet();
            var lPhieus = scores.Where(x => lSvIds.Contains(x.phieu.MaSV)).ToList();
            return new
            {
                l.MaLop,
                l.SiSo,
                daDanhGia = lPhieus.Count,
                xuatSac = lPhieus.Count(x => x.score >= 90),
                tot = lPhieus.Count(x => x.score >= 80 && x.score < 90),
                kha = lPhieus.Count(x => x.score >= 65 && x.score < 80),
                tbYeu = lPhieus.Count(x => x.score < 65),
                diemTB = lPhieus.Count > 0 ? Math.Round(lPhieus.Average(x => x.score), 1) : 0
            };
        }).ToList();

        return new
        {
            tongPhieu = scores.Count,
            tongSinhVien = svs.Count,
            diemTrungBinh = scores.Count > 0 ? Math.Round(scores.Average(x => x.score), 1) : 0,
            tyLeXuatSacTot = scores.Count > 0 ? Math.Round(100.0 * (dist.xuatSac + dist.tot) / scores.Count, 1) : 0,
            tyLeYeuKem = scores.Count > 0 ? Math.Round(100.0 * dist.yeuKem / scores.Count, 1) : 0,
            dist,
            lopStats
        };
    });
});

app.MapGet("/api/admin/accounts", (DatabaseService db) =>
{
    return db.Read(d => new
    {
        canBos = d.CanBos.Select(c => new { c.MaCB, c.HoTen, c.Email, c.VaiTro, c.MaKhoa, c.ChucDanh }).ToList(),
        sinhViens = d.SinhViens.Select(s => new { s.MaSV, s.HoTen, s.Email, s.MaLop, s.IsBCS, s.ChucVuLop }).ToList()
    });
});

app.MapPost("/api/admin/accounts/canbo", (SaveCanBoRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        if (string.IsNullOrWhiteSpace(req.MaCB) || string.IsNullOrWhiteSpace(req.HoTen) || string.IsNullOrWhiteSpace(req.Email))
            return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ Mã cán bộ, Họ tên và Email." });

        if (req.VaiTro is not ("CVHT" or "KHOA" or "ADMIN_CTSV"))
            return Results.BadRequest(new { message = "Vai trò cán bộ không hợp lệ." });

        var existing = d.CanBos.FirstOrDefault(c => c.MaCB.Equals(req.MaCB.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing == null)
        {
            if (d.CanBos.Any(c => c.Email.Equals(req.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Results.BadRequest(new { message = "Email cán bộ đã tồn tại." });

            d.CanBos.Add(new CanBo
            {
                MaCB = req.MaCB.Trim(),
                HoTen = req.HoTen.Trim(),
                Email = req.Email.Trim(),
                MatKhau = DatabaseService.HashPassword(string.IsNullOrWhiteSpace(req.MatKhau) ? "123456" : req.MatKhau),
                VaiTro = req.VaiTro,
                MaKhoa = string.IsNullOrWhiteSpace(req.MaKhoa) ? null : req.MaKhoa,
                ChucDanh = req.ChucDanh?.Trim() ?? ""
            });
        }
        else
        {
            existing.HoTen = req.HoTen.Trim();
            existing.Email = req.Email.Trim();
            existing.VaiTro = req.VaiTro;
            existing.MaKhoa = string.IsNullOrWhiteSpace(req.MaKhoa) ? null : req.MaKhoa;
            existing.ChucDanh = req.ChucDanh?.Trim() ?? "";
            if (!string.IsNullOrWhiteSpace(req.MatKhau))
                existing.MatKhau = DatabaseService.HashPassword(req.MatKhau);
        }

        d.NhatKys.Insert(0, new NhatKyThaoTac
        {
            Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
            ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            NguoiThucHien = req.NguoiThucHien ?? "ADMIN_CTSV",
            VaiTro = "ADMIN_CTSV",
            HanhDong = existing == null ? "Thêm tài khoản cán bộ" : "Cập nhật phân quyền cán bộ",
            ChiTiet = $"{req.MaCB.Trim()} ({req.HoTen.Trim()}) -> Vai trò: {req.VaiTro}"
        });

        return Results.Ok(new { message = existing == null ? "Đã thêm tài khoản cán bộ." : "Đã cập nhật tài khoản & phân quyền cán bộ." });
    });
});

app.MapPost("/api/admin/accounts/sinhvien", (SaveSinhVienRequest req, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        if (string.IsNullOrWhiteSpace(req.MaSV) || string.IsNullOrWhiteSpace(req.HoTen) || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.MaLop))
            return Results.BadRequest(new { message = "Vui lòng nhập đầy đủ MSSV, Họ tên, Email và Lớp." });

        var existing = d.SinhViens.FirstOrDefault(s => s.MaSV.Equals(req.MaSV.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing == null)
        {
            if (d.SinhViens.Any(s => s.Email.Equals(req.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Results.BadRequest(new { message = "Email sinh viên đã tồn tại." });

            d.SinhViens.Add(new SinhVien
            {
                MaSV = req.MaSV.Trim(),
                HoTen = req.HoTen.Trim(),
                Email = req.Email.Trim(),
                MatKhau = DatabaseService.HashPassword(string.IsNullOrWhiteSpace(req.MatKhau) ? "123456" : req.MatKhau),
                MaLop = req.MaLop,
                IsBCS = req.IsBCS,
                ChucVuLop = string.IsNullOrWhiteSpace(req.ChucVuLop) ? (req.IsBCS ? "Ban cán sự lớp" : "Sinh viên") : req.ChucVuLop.Trim()
            });
        }
        else
        {
            existing.HoTen = req.HoTen.Trim();
            existing.Email = req.Email.Trim();
            existing.MaLop = req.MaLop;
            existing.IsBCS = req.IsBCS;
            existing.ChucVuLop = string.IsNullOrWhiteSpace(req.ChucVuLop) ? (req.IsBCS ? "Ban cán sự lớp" : "Sinh viên") : req.ChucVuLop.Trim();
            if (!string.IsNullOrWhiteSpace(req.MatKhau))
                existing.MatKhau = DatabaseService.HashPassword(req.MatKhau);
        }

        d.NhatKys.Insert(0, new NhatKyThaoTac
        {
            Id = $"NK{DateTime.Now:yyyyMMddHHmmssfff}",
            ThoiGian = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            NguoiThucHien = req.NguoiThucHien ?? "ADMIN_CTSV",
            VaiTro = "ADMIN_CTSV",
            HanhDong = existing == null ? "Thêm tài khoản sinh viên" : "Cập nhật phân quyền sinh viên",
            ChiTiet = $"{req.MaSV.Trim()} ({req.HoTen.Trim()}) -> {(req.IsBCS ? "BCS Lớp" : "Sinh viên")}"
        });

        return Results.Ok(new { message = existing == null ? "Đã thêm tài khoản sinh viên." : "Đã cập nhật tài khoản & quyền sinh viên." });
    });
});

app.MapDelete("/api/admin/accounts/{type}/{id}", (string type, string id, DatabaseService db) =>
{
    return db.Write<IResult>(d =>
    {
        if (type == "canbo")
        {
            if (d.Lops.Any(l => l.MaCVHT == id))
                return Results.BadRequest(new { message = "Không thể xóa cán bộ đang phụ trách lớp (CVHT)." });
            var removed = d.CanBos.RemoveAll(c => c.MaCB == id);
            return removed > 0 ? Results.Ok(new { message = "Đã xóa tài khoản cán bộ." }) : Results.NotFound();
        }
        if (type == "sinhvien")
        {
            if (d.PhieuDanhGias.Any(p => p.MaSV == id) || d.DonKhieuNais.Any(k => k.MaSV == id))
                return Results.BadRequest(new { message = "Không thể xóa sinh viên đã có phiếu đánh giá hoặc đơn khiếu nại." });
            var removed = d.SinhViens.RemoveAll(s => s.MaSV == id);
            return removed > 0 ? Results.Ok(new { message = "Đã xóa tài khoản sinh viên." }) : Results.NotFound();
        }
        return Results.BadRequest(new { message = "Loại tài khoản không hợp lệ." });
    });
});

app.MapGet("/api/admin/nhatky", (DatabaseService db) => db.Read(d => d.NhatKys));
app.MapPost("/api/admin/reset-db", (DatabaseService db) => { db.ResetToSeed(); return Results.Ok(new { message = "Đã khôi phục dữ liệu mẫu ban đầu." }); });

app.Run();

// Request DTOs
public record LoginRequest(string RoleType, string Username, string Password);
public record ScoreItem(string MaTieuChi, double DiemSV);
public record SavePhieuRequest(string MaPhieu, List<ScoreItem> Scores, bool Submit, bool AllowResubmit = false);
public record AddMinhChungRequest(string MaChiTiet, string TenMinhChung, string TenTapTin, double DungLuongMB);
public record CreateKhieuNaiRequest(string MaPhieu, string MaSV, string MaTieuChi, string NoiDung, string? FileDinhKem);
public record LopScoreItem(string MaTieuChi, double DiemLop, string? GhiChu);
public record LopChamRequest(string MaPhieu, string NguoiCham, List<LopScoreItem> Scores, bool Approve, bool RequestSupplement = false);
public record SaveBienBanRequest(string MaLop, string MaDot, string ThoiGianHop, string DiaDiem, int SiSoCoMat, int SiSoVang, double TyLeDongThuan, string YKienNhanXet, string FileBienBanURL);
public record KhoaDuyetRequest(string MaLop, string MaDot, string NguoiDuyet);
public record XuLyKhieuNaiRequest(bool ChapNhan, double? DiemMoi, string KetQuaPhanHoi, string NguoiXuLy, bool ChuyenKhoa = false);
public record ChotCongBoRequest(string MaDot, string SoQuyetDinh, string NguoiChot);
public record SaveCanBoRequest(string MaCB, string HoTen, string Email, string? MatKhau, string VaiTro, string? MaKhoa, string? ChucDanh, string? NguoiThucHien);
public record SaveSinhVienRequest(string MaSV, string HoTen, string Email, string? MatKhau, string MaLop, bool IsBCS, string? ChucVuLop, string? NguoiThucHien);
