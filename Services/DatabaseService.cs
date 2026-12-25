using System.Data;
using System.Security.Cryptography;
using System.Text;
using HcmueDrl.Models;
using Microsoft.Data.SqlClient;

namespace HcmueDrl.Services;

public class DatabaseService
{
    private readonly string _connectionString;
    private readonly object _lock = new();
    private DrlDatabase _db;

    public DatabaseService(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? @"Server=(localdb)\MSSQLLocalDB;Database=HCMUE_DRL;Trusted_Connection=True;TrustServerCertificate=True;";

        EnsureDatabaseAndSchema();
        _db = LoadOrSeedFromSqlServer();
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
            try
            {
                SaveToSqlServer(_db);
            }
            catch
            {
                _db = LoadFromSqlServer();
                throw;
            }
            return result;
        }
    }

    public void ResetToSeed()
    {
        lock (_lock)
        {
            _db = SeedDatabase();
            SaveToSqlServer(_db);
        }
    }

    private void EnsureDatabaseAndSchema()
    {
        var csb = new SqlConnectionStringBuilder(_connectionString);
        var dbName = string.IsNullOrWhiteSpace(csb.InitialCatalog) ? "HCMUE_DRL" : csb.InitialCatalog;
        var masterCsb = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };

        using (var masterConn = new SqlConnection(masterCsb.ConnectionString))
        {
            masterConn.Open();
            using var cmd = masterConn.CreateCommand();
            cmd.CommandText = $"IF DB_ID(@dbName) IS NULL CREATE DATABASE [{dbName.Replace("]", "]]")}]";
            cmd.Parameters.AddWithValue("@dbName", dbName);
            cmd.ExecuteNonQuery();
        }

        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var schemaCmd = conn.CreateCommand();
        schemaCmd.CommandText = @"
IF OBJECT_ID('dbo.Khoa', 'U') IS NULL
CREATE TABLE Khoa (
    maKhoa VARCHAR(20) PRIMARY KEY,
    tenKhoa NVARCHAR(150) NOT NULL
);

IF OBJECT_ID('dbo.CanBo', 'U') IS NULL
CREATE TABLE CanBo (
    maCB VARCHAR(20) PRIMARY KEY,
    hoTen NVARCHAR(120) NOT NULL,
    email VARCHAR(120) NOT NULL UNIQUE,
    matKhau VARCHAR(255) NOT NULL,
    vaiTro VARCHAR(20) NOT NULL CHECK (vaiTro IN ('CVHT', 'KHOA', 'ADMIN_CTSV')),
    maKhoa VARCHAR(20) NULL REFERENCES Khoa(maKhoa),
    chucDanh NVARCHAR(150) NULL
);

IF OBJECT_ID('dbo.Lop', 'U') IS NULL
CREATE TABLE Lop (
    maLop VARCHAR(30) PRIMARY KEY,
    tenLop NVARCHAR(100) NOT NULL,
    nganh NVARCHAR(120) NULL,
    siSo INT NOT NULL CHECK (siSo > 0),
    maKhoa VARCHAR(20) NOT NULL REFERENCES Khoa(maKhoa),
    maCVHT VARCHAR(20) NOT NULL REFERENCES CanBo(maCB)
);

IF OBJECT_ID('dbo.SinhVien', 'U') IS NULL
CREATE TABLE SinhVien (
    maSV VARCHAR(20) PRIMARY KEY,
    hoTen NVARCHAR(120) NOT NULL,
    email VARCHAR(120) NOT NULL UNIQUE,
    matKhau VARCHAR(255) NOT NULL,
    maLop VARCHAR(30) NOT NULL REFERENCES Lop(maLop),
    isBCS BIT NOT NULL DEFAULT 0,
    chucVuLop NVARCHAR(50) NULL
);

IF OBJECT_ID('dbo.DotDanhGia', 'U') IS NULL
CREATE TABLE DotDanhGia (
    maDot VARCHAR(20) PRIMARY KEY,
    tenDot NVARCHAR(200) NOT NULL,
    hocKy NVARCHAR(30) NOT NULL,
    namHoc VARCHAR(20) NOT NULL,
    ngayBD_SV DATE NOT NULL,
    ngayKT_SV DATE NOT NULL,
    ngayKT_Lop DATE NOT NULL,
    ngayKT_Khoa DATE NOT NULL,
    ngayCongBo DATE NOT NULL,
    trangThai VARCHAR(20) NOT NULL CHECK (trangThai IN ('DANG_MO', 'DA_DONG')),
    CONSTRAINT CK_RB1_MocThoiGian CHECK (
        ngayBD_SV <= ngayKT_SV AND
        ngayKT_SV <= ngayKT_Lop AND
        ngayKT_Lop <= ngayKT_Khoa AND
        ngayKT_Khoa <= ngayCongBo
    )
);

IF OBJECT_ID('dbo.TieuChi', 'U') IS NULL
CREATE TABLE TieuChi (
    maTieuChi VARCHAR(20) PRIMARY KEY,
    tenTieuChi NVARCHAR(300) NOT NULL,
    maTieuChiCha VARCHAR(20) NULL REFERENCES TieuChi(maTieuChi),
    diemToiDa FLOAT NOT NULL CHECK (diemToiDa >= -100 AND diemToiDa <= 100),
    diemMacDinh FLOAT NOT NULL DEFAULT 0 CHECK (diemMacDinh >= -100 AND diemMacDinh <= 100),
    yeuCauMinhChung BIT NOT NULL DEFAULT 0,
    thuTu INT NOT NULL DEFAULT 1,
    loaiNhap VARCHAR(20) NOT NULL DEFAULT 'NUMBER' CHECK (loaiNhap IN ('GROUP', 'CHECKBOX', 'RADIO', 'NUMBER')),
    nhomRadio VARCHAR(30) NULL,
    ghiChu NVARCHAR(200) NULL,
    CONSTRAINT CK_RB6_KhongTuThamChieu CHECK (maTieuChiCha <> maTieuChi)
);

IF OBJECT_ID('dbo.PhieuDanhGiaRenLuyen', 'U') IS NULL
CREATE TABLE PhieuDanhGiaRenLuyen (
    maPhieu VARCHAR(30) PRIMARY KEY,
    maSV VARCHAR(20) NOT NULL REFERENCES SinhVien(maSV),
    maDot VARCHAR(20) NOT NULL REFERENCES DotDanhGia(maDot),
    ngayNop DATE NULL,
    trangThai VARCHAR(30) NOT NULL CHECK (trangThai IN (
        'DA_TAO', 'DA_NOP', 'YEU_CAU_BO_SUNG', 'DA_DUYET_LOP', 'DA_DUYET_KHOA', 'DA_CHOT_CTSV'
    )),
    tongDiemSV FLOAT NOT NULL DEFAULT 0 CHECK (tongDiemSV BETWEEN 0 AND 100),
    tongDiemLop FLOAT NULL CHECK (tongDiemLop BETWEEN 0 AND 100),
    tongDiemKhoa FLOAT NULL CHECK (tongDiemKhoa BETWEEN 0 AND 100),
    tongDiemChinhThuc FLOAT NULL CHECK (tongDiemChinhThuc BETWEEN 0 AND 100),
    xepLoai NVARCHAR(30) NULL,
    soQuyetDinh NVARCHAR(100) NULL,
    CONSTRAINT UQ_RB2_SinhVien_Dot UNIQUE (maSV, maDot)
);

IF OBJECT_ID('dbo.ChiTietPhieuDanhGia', 'U') IS NULL
CREATE TABLE ChiTietPhieuDanhGia (
    maChiTiet VARCHAR(50) PRIMARY KEY,
    maPhieu VARCHAR(30) NOT NULL REFERENCES PhieuDanhGiaRenLuyen(maPhieu),
    maTieuChi VARCHAR(20) NOT NULL REFERENCES TieuChi(maTieuChi),
    diemSV FLOAT NOT NULL DEFAULT 0 CHECK (diemSV BETWEEN -100 AND 100),
    diemLop FLOAT NULL CHECK (diemLop BETWEEN -100 AND 100),
    diemKhoa FLOAT NULL CHECK (diemKhoa BETWEEN -100 AND 100),
    diemChot FLOAT NULL CHECK (diemChot BETWEEN -100 AND 100),
    ghiChuDieuChinh NVARCHAR(300) NULL,
    CONSTRAINT UQ_RB3_Phieu_TieuChi UNIQUE (maPhieu, maTieuChi),
    CONSTRAINT CK_RB10_GhiChuDieuChinh CHECK (
        NOT (
            (
                (diemLop IS NOT NULL AND diemLop <> diemSV) OR
                (diemKhoa IS NOT NULL AND diemLop IS NOT NULL AND diemKhoa <> diemLop) OR
                (diemChot IS NOT NULL AND diemKhoa IS NOT NULL AND diemChot <> diemKhoa)
            ) AND (ghiChuDieuChinh IS NULL OR LTRIM(RTRIM(ghiChuDieuChinh)) = '')
        )
    )
);

IF OBJECT_ID('dbo.MinhChung', 'U') IS NULL
CREATE TABLE MinhChung (
    maMinhChung VARCHAR(30) PRIMARY KEY,
    maChiTiet VARCHAR(50) NOT NULL REFERENCES ChiTietPhieuDanhGia(maChiTiet),
    tenMinhChung NVARCHAR(200) NOT NULL,
    tenTapTin NVARCHAR(200) NOT NULL,
    dinhDang VARCHAR(10) NOT NULL CHECK (LOWER(dinhDang) IN ('pdf', 'jpg', 'jpeg', 'png')),
    dungLuongMB FLOAT NOT NULL CHECK (dungLuongMB > 0 AND dungLuongMB <= 5.0),
    ngayTaiLen DATE NOT NULL,
    trangThaiDuyet INT NOT NULL DEFAULT 1,
    ghiChu NVARCHAR(250) NULL
);

IF OBJECT_ID('dbo.BienBanHopLop', 'U') IS NULL
CREATE TABLE BienBanHopLop (
    maBienBan VARCHAR(40) PRIMARY KEY,
    maLop VARCHAR(30) NOT NULL REFERENCES Lop(maLop),
    maDot VARCHAR(20) NOT NULL REFERENCES DotDanhGia(maDot),
    thoiGianHop DATETIME NOT NULL,
    diaDiem NVARCHAR(150) NOT NULL,
    siSoCoMat INT NOT NULL CHECK (siSoCoMat >= 0),
    siSoVang INT NOT NULL CHECK (siSoVang >= 0),
    tyLeDongThuan FLOAT NOT NULL CHECK (tyLeDongThuan BETWEEN 0 AND 100),
    yKienNhanXet NVARCHAR(500) NULL,
    fileBienBanURL NVARCHAR(255) NULL,
    ngayLap DATE NOT NULL,
    CONSTRAINT UQ_RB11_Lop_Dot UNIQUE (maLop, maDot)
);

IF OBJECT_ID('dbo.DonKhieuNai', 'U') IS NULL
CREATE TABLE DonKhieuNai (
    maDon VARCHAR(30) PRIMARY KEY,
    maPhieu VARCHAR(30) NOT NULL REFERENCES PhieuDanhGiaRenLuyen(maPhieu),
    maSV VARCHAR(20) NOT NULL REFERENCES SinhVien(maSV),
    maTieuChi VARCHAR(20) NOT NULL REFERENCES TieuChi(maTieuChi),
    noiDung NVARCHAR(1000) NOT NULL,
    fileDinhKem NVARCHAR(255) NULL,
    ngayGui DATE NOT NULL,
    trangThai VARCHAR(20) NOT NULL CHECK (trangThai IN ('CHO_XU_LY', 'CHUYEN_KHOA', 'CHAP_NHAN', 'TU_CHOI')),
    capXuLy VARCHAR(20) NOT NULL DEFAULT 'LOP' CHECK (capXuLy IN ('LOP', 'KHOA')),
    ketQuaPhanHoi NVARCHAR(500) NULL,
    diemSauXuLy FLOAT NULL,
    nguoiXuLy NVARCHAR(120) NULL,
    ngayGiaiQuyet DATE NULL
);

IF OBJECT_ID('dbo.NhatKyThaoTac', 'U') IS NULL
CREATE TABLE NhatKyThaoTac (
    id VARCHAR(30) PRIMARY KEY,
    thoiGian VARCHAR(30) NOT NULL,
    nguoiThucHien NVARCHAR(120) NOT NULL,
    vaiTro VARCHAR(30) NOT NULL,
    hanhDong NVARCHAR(150) NOT NULL,
    chiTiet NVARCHAR(500) NULL
);";
        schemaCmd.ExecuteNonQuery();
    }

    private DrlDatabase LoadOrSeedFromSqlServer()
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM TieuChi WHERE maTieuChi = 'TC05.3.14'";
        var hasLatestCriteria = Convert.ToInt32(cmd.ExecuteScalar()) > 0;

        if (!hasLatestCriteria)
        {
            var seeded = SeedDatabase();
            SaveToSqlServer(seeded);
            return seeded;
        }

        var loaded = LoadFromSqlServer();
        if (EnsurePasswordsHashed(loaded))
        {
            SaveToSqlServer(loaded);
        }
        return loaded;
    }

    private DrlDatabase LoadFromSqlServer()
    {
        var db = new DrlDatabase();
        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        void Query(string sql, Action<SqlDataReader> readRow)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            using var r = cmd.ExecuteReader();
            while (r.Read()) readRow(r);
        }

        Query("SELECT maKhoa, tenKhoa FROM Khoa", r =>
            db.Khoas.Add(new Khoa { MaKhoa = r.GetString(0), TenKhoa = r.GetString(1) }));

        Query("SELECT maCB, hoTen, email, matKhau, vaiTro, maKhoa, chucDanh FROM CanBo", r =>
            db.CanBos.Add(new CanBo
            {
                MaCB = r.GetString(0), HoTen = r.GetString(1), Email = r.GetString(2),
                MatKhau = r.GetString(3), VaiTro = r.GetString(4),
                MaKhoa = r.IsDBNull(5) ? null : r.GetString(5),
                ChucDanh = r.IsDBNull(6) ? "" : r.GetString(6)
            }));

        Query("SELECT maLop, tenLop, nganh, siSo, maKhoa, maCVHT FROM Lop", r =>
            db.Lops.Add(new Lop
            {
                MaLop = r.GetString(0), TenLop = r.GetString(1),
                Nganh = r.IsDBNull(2) ? "" : r.GetString(2),
                SiSo = r.GetInt32(3), MaKhoa = r.GetString(4), MaCVHT = r.GetString(5)
            }));

        Query("SELECT maSV, hoTen, email, matKhau, maLop, isBCS, chucVuLop FROM SinhVien", r =>
            db.SinhViens.Add(new SinhVien
            {
                MaSV = r.GetString(0), HoTen = r.GetString(1), Email = r.GetString(2),
                MatKhau = r.GetString(3), MaLop = r.GetString(4), IsBCS = r.GetBoolean(5),
                ChucVuLop = r.IsDBNull(6) ? "Sinh viên" : r.GetString(6)
            }));

        Query("SELECT maDot, tenDot, hocKy, namHoc, ngayBD_SV, ngayKT_SV, ngayKT_Lop, ngayKT_Khoa, ngayCongBo, trangThai FROM DotDanhGia", r =>
            db.DotDanhGias.Add(new DotDanhGia
            {
                MaDot = r.GetString(0), TenDot = r.GetString(1), HocKy = r.GetString(2), NamHoc = r.GetString(3),
                NgayBD_SV = r.GetDateTime(4).ToString("yyyy-MM-dd"),
                NgayKT_SV = r.GetDateTime(5).ToString("yyyy-MM-dd"),
                NgayKT_Lop = r.GetDateTime(6).ToString("yyyy-MM-dd"),
                NgayKT_Khoa = r.GetDateTime(7).ToString("yyyy-MM-dd"),
                NgayCongBo = r.GetDateTime(8).ToString("yyyy-MM-dd"),
                TrangThai = r.GetString(9)
            }));

        Query("SELECT maTieuChi, tenTieuChi, maTieuChiCha, diemToiDa, diemMacDinh, yeuCauMinhChung, thuTu, loaiNhap, nhomRadio, ghiChu FROM TieuChi", r =>
            db.TieuChis.Add(new TieuChi
            {
                MaTieuChi = r.GetString(0), TenTieuChi = r.GetString(1),
                MaTieuChiCha = r.IsDBNull(2) ? null : r.GetString(2),
                DiemToiDa = r.GetDouble(3), DiemMacDinh = r.GetDouble(4),
                YeuCauMinhChung = r.GetBoolean(5), ThuTu = r.GetInt32(6),
                LoaiNhap = r.GetString(7),
                NhomRadio = r.IsDBNull(8) ? null : r.GetString(8),
                GhiChu = r.IsDBNull(9) ? null : r.GetString(9)
            }));

        Query("SELECT maPhieu, maSV, maDot, ngayNop, trangThai, tongDiemSV, tongDiemLop, tongDiemKhoa, tongDiemChinhThuc, xepLoai, soQuyetDinh FROM PhieuDanhGiaRenLuyen", r =>
            db.PhieuDanhGias.Add(new PhieuDanhGiaRenLuyen
            {
                MaPhieu = r.GetString(0), MaSV = r.GetString(1), MaDot = r.GetString(2),
                NgayNop = r.IsDBNull(3) ? null : r.GetDateTime(3).ToString("yyyy-MM-dd"),
                TrangThai = r.GetString(4), TongDiemSV = r.GetDouble(5),
                TongDiemLop = r.IsDBNull(6) ? null : r.GetDouble(6),
                TongDiemKhoa = r.IsDBNull(7) ? null : r.GetDouble(7),
                TongDiemChinhThuc = r.IsDBNull(8) ? null : r.GetDouble(8),
                XepLoai = r.IsDBNull(9) ? null : r.GetString(9),
                SoQuyetDinh = r.IsDBNull(10) ? null : r.GetString(10)
            }));

        Query("SELECT maChiTiet, maPhieu, maTieuChi, diemSV, diemLop, diemKhoa, diemChot, ghiChuDieuChinh FROM ChiTietPhieuDanhGia", r =>
            db.ChiTietPhieus.Add(new ChiTietPhieuDanhGia
            {
                MaChiTiet = r.GetString(0), MaPhieu = r.GetString(1), MaTieuChi = r.GetString(2),
                DiemSV = r.GetDouble(3),
                DiemLop = r.IsDBNull(4) ? null : r.GetDouble(4),
                DiemKhoa = r.IsDBNull(5) ? null : r.GetDouble(5),
                DiemChot = r.IsDBNull(6) ? null : r.GetDouble(6),
                GhiChuDieuChinh = r.IsDBNull(7) ? null : r.GetString(7)
            }));

        Query("SELECT maMinhChung, maChiTiet, tenMinhChung, tenTapTin, dinhDang, dungLuongMB, ngayTaiLen, trangThaiDuyet, ghiChu FROM MinhChung", r =>
            db.MinhChungs.Add(new MinhChung
            {
                MaMinhChung = r.GetString(0), MaChiTiet = r.GetString(1),
                TenMinhChung = r.GetString(2), TenTapTin = r.GetString(3),
                DinhDang = r.GetString(4), DungLuongMB = r.GetDouble(5),
                NgayTaiLen = r.GetDateTime(6).ToString("yyyy-MM-dd"),
                TrangThaiDuyet = r.GetInt32(7),
                GhiChu = r.IsDBNull(8) ? null : r.GetString(8)
            }));

        Query("SELECT maBienBan, maLop, maDot, thoiGianHop, diaDiem, siSoCoMat, siSoVang, tyLeDongThuan, yKienNhanXet, fileBienBanURL, ngayLap FROM BienBanHopLop", r =>
            db.BienBanHopLops.Add(new BienBanHopLop
            {
                MaBienBan = r.GetString(0), MaLop = r.GetString(1), MaDot = r.GetString(2),
                ThoiGianHop = r.GetDateTime(3).ToString("yyyy-MM-dd HH:mm"),
                DiaDiem = r.GetString(4), SiSoCoMat = r.GetInt32(5), SiSoVang = r.GetInt32(6),
                TyLeDongThuan = r.GetDouble(7),
                YKienNhanXet = r.IsDBNull(8) ? "" : r.GetString(8),
                FileBienBanURL = r.IsDBNull(9) ? "" : r.GetString(9),
                NgayLap = r.GetDateTime(10).ToString("yyyy-MM-dd")
            }));

        Query("SELECT maDon, maPhieu, maSV, maTieuChi, noiDung, fileDinhKem, ngayGui, trangThai, capXuLy, ketQuaPhanHoi, diemSauXuLy, nguoiXuLy, ngayGiaiQuyet FROM DonKhieuNai", r =>
            db.DonKhieuNais.Add(new DonKhieuNai
            {
                MaDon = r.GetString(0), MaPhieu = r.GetString(1), MaSV = r.GetString(2),
                MaTieuChi = r.GetString(3), NoiDung = r.GetString(4),
                FileDinhKem = r.IsDBNull(5) ? null : r.GetString(5),
                NgayGui = r.GetDateTime(6).ToString("yyyy-MM-dd"),
                TrangThai = r.GetString(7), CapXuLy = r.GetString(8),
                KetQuaPhanHoi = r.IsDBNull(9) ? null : r.GetString(9),
                DiemSauXuLy = r.IsDBNull(10) ? null : r.GetDouble(10),
                NguoiXuLy = r.IsDBNull(11) ? null : r.GetString(11),
                NgayGiaiQuyet = r.IsDBNull(12) ? null : r.GetDateTime(12).ToString("yyyy-MM-dd")
            }));

        Query("SELECT id, thoiGian, nguoiThucHien, vaiTro, hanhDong, chiTiet FROM NhatKyThaoTac ORDER BY thoiGian DESC, id DESC", r =>
            db.NhatKys.Add(new NhatKyThaoTac
            {
                Id = r.GetString(0), ThoiGian = r.GetString(1), NguoiThucHien = r.GetString(2),
                VaiTro = r.GetString(3), HanhDong = r.GetString(4),
                ChiTiet = r.IsDBNull(5) ? "" : r.GetString(5)
            }));

        return db;
    }

    private void SaveToSqlServer(DrlDatabase db)
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        void Exec(string sql, params (string Name, object? Value)[] parameters)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            foreach (var (name, val) in parameters)
                cmd.Parameters.AddWithValue(name, val ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        Exec(@"
DELETE FROM NhatKyThaoTac;
DELETE FROM DonKhieuNai;
DELETE FROM BienBanHopLop;
DELETE FROM MinhChung;
DELETE FROM ChiTietPhieuDanhGia;
DELETE FROM PhieuDanhGiaRenLuyen;
DELETE FROM TieuChi;
DELETE FROM DotDanhGia;
DELETE FROM SinhVien;
DELETE FROM Lop;
DELETE FROM CanBo;
DELETE FROM Khoa;");

        foreach (var k in db.Khoas)
            Exec("INSERT INTO Khoa (maKhoa, tenKhoa) VALUES (@id, @ten)", ("@id", k.MaKhoa), ("@ten", k.TenKhoa));

        foreach (var c in db.CanBos)
            Exec("INSERT INTO CanBo (maCB, hoTen, email, matKhau, vaiTro, maKhoa, chucDanh) VALUES (@id, @ten, @email, @mk, @vt, @khoa, @cd)",
                ("@id", c.MaCB), ("@ten", c.HoTen), ("@email", c.Email), ("@mk", c.MatKhau),
                ("@vt", c.VaiTro), ("@khoa", c.MaKhoa), ("@cd", c.ChucDanh));

        foreach (var l in db.Lops)
            Exec("INSERT INTO Lop (maLop, tenLop, nganh, siSo, maKhoa, maCVHT) VALUES (@id, @ten, @nganh, @siso, @khoa, @cvht)",
                ("@id", l.MaLop), ("@ten", l.TenLop), ("@nganh", l.Nganh), ("@siso", l.SiSo), ("@khoa", l.MaKhoa), ("@cvht", l.MaCVHT));

        foreach (var s in db.SinhViens)
            Exec("INSERT INTO SinhVien (maSV, hoTen, email, matKhau, maLop, isBCS, chucVuLop) VALUES (@id, @ten, @email, @mk, @lop, @bcs, @cv)",
                ("@id", s.MaSV), ("@ten", s.HoTen), ("@email", s.Email), ("@mk", s.MatKhau),
                ("@lop", s.MaLop), ("@bcs", s.IsBCS), ("@cv", s.ChucVuLop));

        foreach (var d in db.DotDanhGias)
            Exec("INSERT INTO DotDanhGia (maDot, tenDot, hocKy, namHoc, ngayBD_SV, ngayKT_SV, ngayKT_Lop, ngayKT_Khoa, ngayCongBo, trangThai) VALUES (@id, @ten, @hk, @nh, @bd, @ktsv, @ktl, @ktk, @cb, @tt)",
                ("@id", d.MaDot), ("@ten", d.TenDot), ("@hk", d.HocKy), ("@nh", d.NamHoc),
                ("@bd", DateTime.Parse(d.NgayBD_SV)), ("@ktsv", DateTime.Parse(d.NgayKT_SV)),
                ("@ktl", DateTime.Parse(d.NgayKT_Lop)), ("@ktk", DateTime.Parse(d.NgayKT_Khoa)),
                ("@cb", DateTime.Parse(d.NgayCongBo)), ("@tt", d.TrangThai));

        foreach (var t in GetOrderedTieuChis(db.TieuChis))
            Exec("INSERT INTO TieuChi (maTieuChi, tenTieuChi, maTieuChiCha, diemToiDa, diemMacDinh, yeuCauMinhChung, thuTu, loaiNhap, nhomRadio, ghiChu) VALUES (@id, @ten, @cha, @max, @def, @mc, @tt, @loai, @rad, @gc)",
                ("@id", t.MaTieuChi), ("@ten", t.TenTieuChi), ("@cha", t.MaTieuChiCha),
                ("@max", t.DiemToiDa), ("@def", t.DiemMacDinh), ("@mc", t.YeuCauMinhChung),
                ("@tt", t.ThuTu), ("@loai", t.LoaiNhap), ("@rad", t.NhomRadio), ("@gc", t.GhiChu));

        foreach (var p in db.PhieuDanhGias)
            Exec("INSERT INTO PhieuDanhGiaRenLuyen (maPhieu, maSV, maDot, ngayNop, trangThai, tongDiemSV, tongDiemLop, tongDiemKhoa, tongDiemChinhThuc, xepLoai, soQuyetDinh) VALUES (@id, @sv, @dot, @nn, @tt, @tsv, @tl, @tk, @tc, @xl, @qd)",
                ("@id", p.MaPhieu), ("@sv", p.MaSV), ("@dot", p.MaDot),
                ("@nn", string.IsNullOrWhiteSpace(p.NgayNop) ? null : DateTime.Parse(p.NgayNop)),
                ("@tt", p.TrangThai), ("@tsv", p.TongDiemSV), ("@tl", p.TongDiemLop),
                ("@tk", p.TongDiemKhoa), ("@tc", p.TongDiemChinhThuc), ("@xl", p.XepLoai), ("@qd", p.SoQuyetDinh));

        foreach (var c in db.ChiTietPhieus)
            Exec("INSERT INTO ChiTietPhieuDanhGia (maChiTiet, maPhieu, maTieuChi, diemSV, diemLop, diemKhoa, diemChot, ghiChuDieuChinh) VALUES (@id, @ph, @tc, @sv, @lop, @kh, @ch, @gc)",
                ("@id", c.MaChiTiet), ("@ph", c.MaPhieu), ("@tc", c.MaTieuChi),
                ("@sv", c.DiemSV), ("@lop", c.DiemLop), ("@kh", c.DiemKhoa), ("@ch", c.DiemChot), ("@gc", c.GhiChuDieuChinh));

        foreach (var m in db.MinhChungs)
            Exec("INSERT INTO MinhChung (maMinhChung, maChiTiet, tenMinhChung, tenTapTin, dinhDang, dungLuongMB, ngayTaiLen, trangThaiDuyet, ghiChu) VALUES (@id, @ct, @ten, @file, @ext, @mb, @ngay, @tt, @gc)",
                ("@id", m.MaMinhChung), ("@ct", m.MaChiTiet), ("@ten", m.TenMinhChung), ("@file", m.TenTapTin),
                ("@ext", m.DinhDang), ("@mb", m.DungLuongMB), ("@ngay", DateTime.Parse(m.NgayTaiLen)),
                ("@tt", m.TrangThaiDuyet), ("@gc", m.GhiChu));

        foreach (var b in db.BienBanHopLops)
            Exec("INSERT INTO BienBanHopLop (maBienBan, maLop, maDot, thoiGianHop, diaDiem, siSoCoMat, siSoVang, tyLeDongThuan, yKienNhanXet, fileBienBanURL, ngayLap) VALUES (@id, @lop, @dot, @tg, @dd, @cm, @vm, @tl, @yk, @file, @nl)",
                ("@id", b.MaBienBan), ("@lop", b.MaLop), ("@dot", b.MaDot),
                ("@tg", DateTime.TryParse(b.ThoiGianHop, out var tgDt) ? tgDt : DateTime.Now),
                ("@dd", b.DiaDiem), ("@cm", b.SiSoCoMat), ("@vm", b.SiSoVang), ("@tl", b.TyLeDongThuan),
                ("@yk", b.YKienNhanXet), ("@file", b.FileBienBanURL), ("@nl", DateTime.Parse(b.NgayLap)));

        foreach (var k in db.DonKhieuNais)
            Exec("INSERT INTO DonKhieuNai (maDon, maPhieu, maSV, maTieuChi, noiDung, fileDinhKem, ngayGui, trangThai, capXuLy, ketQuaPhanHoi, diemSauXuLy, nguoiXuLy, ngayGiaiQuyet) VALUES (@id, @ph, @sv, @tc, @nd, @file, @ng, @tt, @cap, @kq, @d, @nx, @ngq)",
                ("@id", k.MaDon), ("@ph", k.MaPhieu), ("@sv", k.MaSV), ("@tc", k.MaTieuChi), ("@nd", k.NoiDung),
                ("@file", k.FileDinhKem), ("@ng", DateTime.Parse(k.NgayGui)), ("@tt", k.TrangThai),
                ("@cap", k.CapXuLy), ("@kq", k.KetQuaPhanHoi), ("@d", k.DiemSauXuLy), ("@nx", k.NguoiXuLy),
                ("@ngq", string.IsNullOrWhiteSpace(k.NgayGiaiQuyet) ? null : DateTime.Parse(k.NgayGiaiQuyet)));

        foreach (var n in db.NhatKys)
            Exec("INSERT INTO NhatKyThaoTac (id, thoiGian, nguoiThucHien, vaiTro, hanhDong, chiTiet) VALUES (@id, @tg, @ng, @vt, @hd, @ct)",
                ("@id", n.Id), ("@tg", n.ThoiGian), ("@ng", n.NguoiThucHien), ("@vt", n.VaiTro), ("@hd", n.HanhDong), ("@ct", n.ChiTiet));

        tx.Commit();
    }

    public static string HashPassword(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static bool VerifyPassword(string raw, string stored)
    {
        if (string.IsNullOrEmpty(stored)) return false;
        return stored.Length == 64
            ? string.Equals(HashPassword(raw), stored, StringComparison.OrdinalIgnoreCase)
            : string.Equals(raw, stored, StringComparison.Ordinal);
    }

    private static bool EnsurePasswordsHashed(DrlDatabase db)
    {
        var changed = false;
        foreach (var cb in db.CanBos)
        {
            if (cb.MatKhau.Length != 64) { cb.MatKhau = HashPassword(cb.MatKhau); changed = true; }
        }
        foreach (var sv in db.SinhViens)
        {
            if (sv.MatKhau.Length != 64) { sv.MatKhau = HashPassword(sv.MatKhau); changed = true; }
        }
        return changed;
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

        // 2. Cán bộ (mật khẩu mặc định "123456" được băm SHA-256 theo YP01)
        var defaultHash = HashPassword("123456");
        db.CanBos.AddRange(new[]
        {
            new CanBo
            {
                MaCB = "CB_CVHT_01", HoTen = "TS. Trần Văn A", Email = "tranvana@hcmue.edu.vn",
                MatKhau = defaultHash, VaiTro = "CVHT", MaKhoa = "CNTT", ChucDanh = "Cố vấn học tập"
            },
            new CanBo
            {
                MaCB = "CB_CVHT_02", HoTen = "ThS. Lê Thị C", Email = "lethic@hcmue.edu.vn",
                MatKhau = defaultHash, VaiTro = "CVHT", MaKhoa = "CNTT", ChucDanh = "Cố vấn học tập"
            },
            new CanBo
            {
                MaCB = "CB_KHOA_01", HoTen = "PGS.TS. Nguyễn Văn An", Email = "nguyenvanan@hcmue.edu.vn",
                MatKhau = defaultHash, VaiTro = "KHOA", MaKhoa = "CNTT", ChucDanh = "Phó Chủ tịch Hội đồng Khoa CNTT"
            },
            new CanBo
            {
                MaCB = "CB_ADMIN_01", HoTen = "TS. Nguyễn Quốc Bảo", Email = "ctcthssv@hcmue.edu.vn",
                MatKhau = defaultHash, VaiTro = "ADMIN_CTSV", MaKhoa = null, ChucDanh = "Chuyên viên Phòng CTCT-HSSV / Thường trực HĐ Trường"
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
            new SinhVien { MaSV = "50.01.104.160", HoTen = "Nguyễn Thanh Thủy", Email = "5001104160@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.027", HoTen = "Nguyễn Tiến Đạt", Email = "5001104027@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.CNTT.C", IsBCS = true, ChucVuLop = "Lớp trưởng (BCS)" },
            new SinhVien { MaSV = "50.01.104.092", HoTen = "Lý Ngọc My", Email = "5001104092@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.045", HoTen = "Nguyễn Ngọc Minh Hiển", Email = "5001104045@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.012", HoTen = "Trần Minh Khôi", Email = "5001104012@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.CNTT.C", IsBCS = false, ChucVuLop = "Sinh viên" },
            new SinhVien { MaSV = "50.01.104.201", HoTen = "Phạm Quỳnh Anh", Email = "5001104201@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.SPTIN.A", IsBCS = true, ChucVuLop = "Lớp trưởng (BCS)" },
            new SinhVien { MaSV = "50.01.104.202", HoTen = "Lê Minh Hoàng", Email = "5001104202@student.hcmue.edu.vn", MatKhau = defaultHash, MaLop = "50.01.SPTIN.A", IsBCS = false, ChucVuLop = "Sinh viên" }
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
