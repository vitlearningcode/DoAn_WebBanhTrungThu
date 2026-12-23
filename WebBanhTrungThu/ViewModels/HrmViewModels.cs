namespace WebBanhTrungThu.ViewModels
{
    public class LichLamViecTrangViewModel
    {
        public DateOnly NgayMoc { get; set; }
        public DateOnly DauTuan { get; set; }
        public DateOnly CuoiTuan { get; set; }
        public int SoTuanTrongNam { get; set; }
        public int ThangHienThi { get; set; }
        public int NamHienThi { get; set; }
        public string CheDoXem { get; set; } = "NHAN_VIEN"; // NHAN_VIEN | CA_LAM
        public string? TuKhoa { get; set; }
        public decimal TongLuongDuKienTuan { get; set; }
        public int TongSoCaTrongTuan { get; set; }
        public List<NgayTrongTuanItem> DanhSachNgay { get; set; } = new();
        public List<CaLamViecNganGonViewModel> DanhSachCaHoatDong { get; set; } = new();
        public List<NhanVienLuaChonItem> DanhSachNhanVienHoatDong { get; set; } = new();
        public List<DongLichNhanVienViewModel> DongTheoNhanVien { get; set; } = new();
        public List<DongLichTheoCaViewModel> DongTheoCa { get; set; } = new();
    }

    public class NgayTrongTuanItem
    {
        public DateOnly Ngay { get; set; }
        public string TenThuNgan { get; set; } = string.Empty;
        public string TenThuDayDu { get; set; } = string.Empty;
        public bool LaHomNay { get; set; }
        public string ChuoiIso => Ngay.ToString("yyyy-MM-dd");
    }

    public class CaLamViecNganGonViewModel
    {
        public int MaCa { get; set; }
        public string TenCa { get; set; } = string.Empty;
        public string GioBatDau { get; set; } = string.Empty;
        public string GioKetThuc { get; set; } = string.Empty;
        public decimal SoGioCong { get; set; }
        public string MauHienThi { get; set; } = "blue";
        public decimal HeSoLuong { get; set; }
    }

    public class NhanVienLuaChonItem
    {
        public int MaNv { get; set; }
        public string MaCodeNv { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string ChucVu { get; set; } = string.Empty;
    }

    public class OAssignCaItemViewModel
    {
        public int MaLich { get; set; }
        public int MaNv { get; set; }
        public string MaCodeNv { get; set; } = string.Empty;
        public string HoTenNv { get; set; } = string.Empty;
        public int MaCa { get; set; }
        public string TenCa { get; set; } = string.Empty;
        public string KhungGio { get; set; } = string.Empty;
        public string MauHienThi { get; set; } = "blue";
        public decimal HeSoLuong { get; set; } = 1.00m;
        public bool LapLaiHangTuan { get; set; }
        public string? GhiChu { get; set; }
    }

    public class DongLichNhanVienViewModel
    {
        public int MaNv { get; set; }
        public string MaCodeNv { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string ChucVu { get; set; } = string.Empty;
        public bool DaThietLapLuong { get; set; }
        public string LoaiLuong { get; set; } = string.Empty;
        public decimal LuongDuKienTuan { get; set; }
        public int SoCaTrongTuan { get; set; }
        public decimal TongGioTuan { get; set; }
        public Dictionary<DateOnly, List<OAssignCaItemViewModel>> CaTheoNgay { get; set; } = new();
    }

    public class DongLichTheoCaViewModel
    {
        public int MaCa { get; set; }
        public string TenCa { get; set; } = string.Empty;
        public string KhungGio { get; set; } = string.Empty;
        public decimal SoGioCong { get; set; }
        public string MauHienThi { get; set; } = "blue";
        public decimal HeSoLuong { get; set; }
        public int TongLuotPhanCa { get; set; }
        public Dictionary<DateOnly, List<OAssignCaItemViewModel>> NhanVienTheoNgay { get; set; } = new();
    }

    public class ThemLichLamViecRequest
    {
        public int MaNv { get; set; }
        public string NgayLam { get; set; } = string.Empty;
        public List<int> DanhSachMaCa { get; set; } = new();
        public bool LapLaiHangTuan { get; set; }
        public List<int>? DanhSachMaNvKhac { get; set; }
        public string? GhiChu { get; set; }
        public string? NgayMocQuayLai { get; set; }
        public string? CheDoQuayLai { get; set; }
    }

    public class NgayLeItemViewModel
    {
        public string Ngay { get; set; } = string.Empty;
        public string TenNgayLe { get; set; } = string.Empty;
    }

    public class CauHinhNgayLamNghiViewModel
    {
        public List<int> NgayLamTrongTuan { get; set; } = new() { 1, 2, 3, 4, 5, 6, 0 };
        public decimal HeSoCuoiTuan { get; set; } = 1.0m;
        public decimal HeSoNgayLe { get; set; } = 2.0m;
        public List<NgayLeItemViewModel> DanhSachNgayLe { get; set; } = new();
    }

    public class LuuNgayLamNghiRequest
    {
        public List<int>? NgayLamTrongTuan { get; set; }
        public decimal HeSoCuoiTuan { get; set; } = 1.0m;
        public decimal HeSoNgayLe { get; set; } = 2.0m;
        public List<string>? NgayLeDates { get; set; }
        public List<string>? NgayLeNames { get; set; }
    }

    public class ThietLapNhanVienViewModel
    {
        public string MucDangChon { get; set; } = "khoitao"; // khoitao | ca | luong | ngaynghi | chamcong
        public int TongNhanVien { get; set; }
        public int SoNhanVienDangLam { get; set; }
        public int SoCaLamViec { get; set; }
        public int SoCaDangHoatDong { get; set; }
        public int SoNhanVienCoLichTuanNay { get; set; }
        public int SoNhanVienDaThietLapLuong { get; set; }
        public int SoBangLuong { get; set; }
        public List<CaLamViecItemViewModel> DanhSachCa { get; set; } = new();
        public List<ThietLapLuongNvItemViewModel> DanhSachLuongNv { get; set; } = new();
        public CauHinhNgayLamNghiViewModel CauHinhNgayLamNghi { get; set; } = new();
    }

    public class CaLamViecItemViewModel
    {
        public int MaCa { get; set; }
        public string TenCa { get; set; } = string.Empty;
        public string GioBatDau { get; set; } = string.Empty;
        public string GioKetThuc { get; set; } = string.Empty;
        public decimal SoGioCong { get; set; }
        public string MauHienThi { get; set; } = "blue";
        public decimal HeSoLuong { get; set; }
        public bool DangHoatDong { get; set; }
        public int SoLuotDaXep { get; set; }
    }

    public class ThietLapLuongNvItemViewModel
    {
        public int MaNv { get; set; }
        public string MaCodeNv { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string ChucVu { get; set; } = string.Empty;
        public string ChiNhanh { get; set; } = string.Empty;
        public bool DaThietLap { get; set; }
        public string LoaiLuong { get; set; } = "THEO_CA";
        public decimal MucLuong { get; set; }
        public decimal PhanTramHoaHongPos { get; set; }
        public decimal PhuCap { get; set; }
        public string? GhiChu { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    public class LuuCaLamViecRequest
    {
        public int MaCa { get; set; }
        public string TenCa { get; set; } = string.Empty;
        public string GioBatDau { get; set; } = "08:00";
        public string GioKetThuc { get; set; } = "12:00";
        public decimal SoGioCong { get; set; } = 4.00m;
        public string MauHienThi { get; set; } = "blue";
        public decimal HeSoLuong { get; set; } = 1.00m;
        public bool DangHoatDong { get; set; } = true;
    }

    public class LuuThietLapLuongRequest
    {
        public int MaNv { get; set; }
        public string LoaiLuong { get; set; } = "THEO_CA";
        public decimal MucLuong { get; set; }
        public decimal PhanTramHoaHongPos { get; set; }
        public decimal PhuCap { get; set; }
        public string? GhiChu { get; set; }
    }

    public class BangLuongTrangViewModel
    {
        public int TongBangLuong { get; set; }
        public int SoTamTinh { get; set; }
        public int SoDaChot { get; set; }
        public int SoDaChi { get; set; }
        public decimal TongQuyLuongDaChi { get; set; }
        public int SoNhanVienDaThietLapLuong { get; set; }
        public int SoNhanVienDangLam { get; set; }
        public int SoLichTuanNay { get; set; }
        public string? TuKhoa { get; set; }
        public string LocTrangThai { get; set; } = "ALL";
        public int? MaBlChon { get; set; }
        public DateOnly DauTuanMacDinh { get; set; }
        public DateOnly CuoiTuanMacDinh { get; set; }
        public DateOnly DauThangMacDinh { get; set; }
        public DateOnly CuoiThangMacDinh { get; set; }
        public List<BangLuongItemViewModel> DanhSachBangLuong { get; set; } = new();
        public BangLuongChiTietViewModel? BangLuongDangChon { get; set; }
    }

    public class BangLuongItemViewModel
    {
        public int MaBl { get; set; }
        public string MaCodeBl { get; set; } = string.Empty;
        public string TenBangLuong { get; set; } = string.Empty;
        public DateOnly TuNgay { get; set; }
        public DateOnly DenNgay { get; set; }
        public decimal TongQuyLuong { get; set; }
        public string TrangThai { get; set; } = "TAM_TINH";
        public int SoNhanVien { get; set; }
        public int? MaPhieuChi { get; set; }
        public string? MaPhieuChiHienThi { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayChi { get; set; }
    }

    public class BangLuongChiTietViewModel
    {
        public int MaBl { get; set; }
        public string MaCodeBl { get; set; } = string.Empty;
        public string TenBangLuong { get; set; } = string.Empty;
        public DateOnly TuNgay { get; set; }
        public DateOnly DenNgay { get; set; }
        public decimal TongQuyLuong { get; set; }
        public string TrangThai { get; set; } = "TAM_TINH";
        public int? MaPhieuChi { get; set; }
        public string? MaPhieuChiHienThi { get; set; }
        public string? PhuongThucChi { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayChi { get; set; }
        public string? TenNguoiLap { get; set; }
        public int TongSoCa { get; set; }
        public decimal TongGioCong { get; set; }
        public decimal TongLuongCoBan { get; set; }
        public decimal TongDoanhSoPos { get; set; }
        public decimal TongTienHoaHong { get; set; }
        public decimal TongThuongPhuCap { get; set; }
        public decimal TongKhauTru { get; set; }
        public List<ChiTietBangLuongItemViewModel> DanhSachChiTiet { get; set; } = new();
    }

    public class ChiTietBangLuongItemViewModel
    {
        public int MaCtbl { get; set; }
        public int MaBl { get; set; }
        public int MaNv { get; set; }
        public string MaCodeNv { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string ChucVu { get; set; } = string.Empty;
        public string ChiNhanh { get; set; } = string.Empty;
        public string LoaiLuong { get; set; } = string.Empty;
        public decimal MucLuong { get; set; }
        public decimal PhanTramHoaHongPos { get; set; }
        public int SoCaLam { get; set; }
        public decimal TongGioCong { get; set; }
        public decimal LuongCoBan { get; set; }
        public decimal DoanhSoPos { get; set; }
        public decimal TienHoaHong { get; set; }
        public decimal ThuongPhuCap { get; set; }
        public decimal KhauTru { get; set; }
        public decimal ThucLinh { get; set; }
        public string? GhiChu { get; set; }
    }

    public class InPhieuLuongViewModel
    {
        public BangLuongChiTietViewModel BangLuong { get; set; } = new();
        public List<ChiTietBangLuongItemViewModel> DanhSachPhieuIn { get; set; } = new();
        public bool LaInCaNhan { get; set; }
        public DateTime NgayIn { get; set; }
    }

    public class TaoBangLuongRequest
    {
        public string TenBangLuong { get; set; } = string.Empty;
        public string TuNgay { get; set; } = string.Empty;
        public string DenNgay { get; set; } = string.Empty;
    }

    public class CapNhatChiTietLuongRequest
    {
        public int MaCtbl { get; set; }
        public int MaBl { get; set; }
        public decimal ThuongPhuCap { get; set; }
        public decimal KhauTru { get; set; }
        public string? GhiChu { get; set; }
    }
}
