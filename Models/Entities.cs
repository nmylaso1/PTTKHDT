namespace HcmueDrl.Models;

public class Khoa
{
    public string MaKhoa { get; set; } = "";
    public string TenKhoa { get; set; } = "";
}

public class CanBo
{
    public string MaCB { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string MatKhau { get; set; } = "";
    public string VaiTro { get; set; } = ""; // CVHT, KHOA, ADMIN_CTSV
    public string? MaKhoa { get; set; }
    public string ChucDanh { get; set; } = "";
}

public class Lop
{
    public string MaLop { get; set; } = "";
    public string TenLop { get; set; } = "";
    public string Nganh { get; set; } = "";
    public int SiSo { get; set; }
    public string MaKhoa { get; set; } = "";
    public string MaCVHT { get; set; } = "";
}

public class SinhVien
{
    public string MaSV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string MatKhau { get; set; } = "";
    public string MaLop { get; set; } = "";
    public bool IsBCS { get; set; }
    public string ChucVuLop { get; set; } = "Sinh viên";
}

public class DotDanhGia
{
    public string MaDot { get; set; } = "";
    public string TenDot { get; set; } = "";
    public string HocKy { get; set; } = "";
    public string NamHoc { get; set; } = "";
    public string NgayBD_SV { get; set; } = "";
    public string NgayKT_SV { get; set; } = "";
    public string NgayKT_Lop { get; set; } = "";
    public string NgayKT_Khoa { get; set; } = "";
    public string NgayCongBo { get; set; } = "";
    public string TrangThai { get; set; } = "DANG_MO"; // DANG_MO, DA_DONG
}

public class TieuChi
{
    public string MaTieuChi { get; set; } = "";
    public string TenTieuChi { get; set; } = "";
    public string? MaTieuChiCha { get; set; }
    public double DiemToiDa { get; set; }
    public double DiemMacDinh { get; set; }
    public bool YeuCauMinhChung { get; set; }
    public int ThuTu { get; set; }
    public string LoaiNhap { get; set; } = "NUMBER"; // GROUP, CHECKBOX, RADIO, NUMBER
    public string? NhomRadio { get; set; }
    public string? GhiChu { get; set; }
}

public class PhieuDanhGiaRenLuyen
{
    public string MaPhieu { get; set; } = "";
    public string MaSV { get; set; } = "";
    public string MaDot { get; set; } = "";
    public string? NgayNop { get; set; }
    public string TrangThai { get; set; } = "DA_TAO"; // DA_TAO, DA_NOP, YEU_CAU_BO_SUNG, DA_DUYET_LOP, DA_DUYET_KHOA, DA_CHOT_CTSV
    public double TongDiemSV { get; set; }
    public double? TongDiemLop { get; set; }
    public double? TongDiemKhoa { get; set; }
    public double? TongDiemChinhThuc { get; set; }
    public string? XepLoai { get; set; }
    public string? SoQuyetDinh { get; set; }
}

public class ChiTietPhieuDanhGia
{
    public string MaChiTiet { get; set; } = "";
    public string MaPhieu { get; set; } = "";
    public string MaTieuChi { get; set; } = "";
    public double DiemSV { get; set; }
    public double? DiemLop { get; set; }
    public double? DiemKhoa { get; set; }
    public double? DiemChot { get; set; }
    public string? GhiChuDieuChinh { get; set; }
}

public class MinhChung
{
    public string MaMinhChung { get; set; } = "";
    public string MaChiTiet { get; set; } = "";
    public string TenMinhChung { get; set; } = "";
    public string TenTapTin { get; set; } = "";
    public string DinhDang { get; set; } = ""; // pdf, jpg, jpeg, png
    public double DungLuongMB { get; set; }
    public string NgayTaiLen { get; set; } = "";
    public int TrangThaiDuyet { get; set; } = 1; // 1: Hop le, 0: Cho doi soat, -1: Tu choi
    public string? GhiChu { get; set; }
}

public class BienBanHopLop
{
    public string MaBienBan { get; set; } = "";
    public string MaLop { get; set; } = "";
    public string MaDot { get; set; } = "";
    public string ThoiGianHop { get; set; } = "";
    public string DiaDiem { get; set; } = "";
    public int SiSoCoMat { get; set; }
    public int SiSoVang { get; set; }
    public double TyLeDongThuan { get; set; }
    public string YKienNhanXet { get; set; } = "";
    public string FileBienBanURL { get; set; } = "";
    public string NgayLap { get; set; } = "";
}

public class DonKhieuNai
{
    public string MaDon { get; set; } = "";
    public string MaPhieu { get; set; } = "";
    public string MaSV { get; set; } = "";
    public string MaTieuChi { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public string? FileDinhKem { get; set; }
    public string NgayGui { get; set; } = "";
    public string TrangThai { get; set; } = "CHO_XU_LY"; // CHO_XU_LY, CHUYEN_KHOA, CHAP_NHAN, TU_CHOI
    public string CapXuLy { get; set; } = "LOP"; // LOP, KHOA
    public string? KetQuaPhanHoi { get; set; }
    public double? DiemSauXuLy { get; set; }
    public string? NguoiXuLy { get; set; }
    public string? NgayGiaiQuyet { get; set; }
}

public class NhatKyThaoTac
{
    public string Id { get; set; } = "";
    public string ThoiGian { get; set; } = "";
    public string NguoiThucHien { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public string HanhDong { get; set; } = "";
    public string ChiTiet { get; set; } = "";
}

public class DrlDatabase
{
    public List<Khoa> Khoas { get; set; } = new();
    public List<CanBo> CanBos { get; set; } = new();
    public List<Lop> Lops { get; set; } = new();
    public List<SinhVien> SinhViens { get; set; } = new();
    public List<DotDanhGia> DotDanhGias { get; set; } = new();
    public List<TieuChi> TieuChis { get; set; } = new();
    public List<PhieuDanhGiaRenLuyen> PhieuDanhGias { get; set; } = new();
    public List<ChiTietPhieuDanhGia> ChiTietPhieus { get; set; } = new();
    public List<MinhChung> MinhChungs { get; set; } = new();
    public List<BienBanHopLop> BienBanHopLops { get; set; } = new();
    public List<DonKhieuNai> DonKhieuNais { get; set; } = new();
    public List<NhatKyThaoTac> NhatKys { get; set; } = new();
}
