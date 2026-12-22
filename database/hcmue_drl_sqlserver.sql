-- ============================================================================
-- HỆ THỐNG QUẢN LÝ ĐÁNH GIÁ KẾT QUẢ RÈN LUYỆN SINH VIÊN TẠI HCMUE
-- CSDL Quan hệ SQL Server (11 bảng thực thể + Ràng buộc toàn vẹn RB1..RB12)
-- ============================================================================

CREATE DATABASE HCMUE_DRL;
GO
USE HCMUE_DRL;
GO

-- 1. Bảng Khoa
CREATE TABLE Khoa (
    maKhoa VARCHAR(20) PRIMARY KEY,
    tenKhoa NVARCHAR(150) NOT NULL
);

-- 2. Bảng Cán bộ (CVHT, Hội đồng Khoa, Phòng CTCT-HSSV / Admin)
CREATE TABLE CanBo (
    maCB VARCHAR(20) PRIMARY KEY,
    hoTen NVARCHAR(120) NOT NULL,
    email VARCHAR(120) NOT NULL UNIQUE,
    matKhau VARCHAR(255) NOT NULL,
    vaiTro VARCHAR(20) NOT NULL CHECK (vaiTro IN ('CVHT', 'KHOA', 'ADMIN_CTSV')),
    maKhoa VARCHAR(20) NULL REFERENCES Khoa(maKhoa),
    chucDanh NVARCHAR(150) NULL
);

-- 3. Bảng Lớp
CREATE TABLE Lop (
    maLop VARCHAR(30) PRIMARY KEY,
    tenLop NVARCHAR(100) NOT NULL,
    nganh NVARCHAR(120) NULL,
    siSo INT NOT NULL CHECK (siSo > 0),
    maKhoa VARCHAR(20) NOT NULL REFERENCES Khoa(maKhoa),
    maCVHT VARCHAR(20) NOT NULL REFERENCES CanBo(maCB)
);

-- 4. Bảng Sinh viên
CREATE TABLE SinhVien (
    maSV VARCHAR(20) PRIMARY KEY,
    hoTen NVARCHAR(120) NOT NULL,
    email VARCHAR(120) NOT NULL UNIQUE,
    matKhau VARCHAR(255) NOT NULL,
    maLop VARCHAR(30) NOT NULL REFERENCES Lop(maLop),
    isBCS BIT NOT NULL DEFAULT 0,
    chucVuLop NVARCHAR(50) NULL
);

-- 5. Bảng Đợt đánh giá (RB1: Thứ tự các mốc thời gian)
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

-- 6. Bảng Tiêu chí (cây phân cấp, RB6 — hỗ trợ điểm thập phân và điểm trừ theo QĐ 2000)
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

-- 7. Bảng Phiếu đánh giá rèn luyện (RB2, RB5, RB12)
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

-- 8. Bảng Chi tiết phiếu đánh giá (RB3, RB4, RB10)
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

-- 9. Bảng Minh chứng (RB8)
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

-- 10. Bảng Biên bản họp lớp (RB11)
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

-- 11. Bảng Đơn khiếu nại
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

-- 12. Bảng Nhật ký thao tác (Audit Log - UC 2.21)
CREATE TABLE NhatKyThaoTac (
    id VARCHAR(30) PRIMARY KEY,
    thoiGian VARCHAR(30) NOT NULL,
    nguoiThucHien NVARCHAR(120) NOT NULL,
    vaiTro VARCHAR(30) NOT NULL,
    hanhDong NVARCHAR(150) NOT NULL,
    chiTiet NVARCHAR(500) NULL
);
GO
