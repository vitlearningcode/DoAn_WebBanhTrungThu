namespace WebBanhTrungThu.ViewModels
{
    public class CongNoAdminViewModel
    {
        public string TabDangChon { get; set; } = "PHAI_THU";
        public bool ChiHienConNo { get; set; } = true;
        public string LocTrangThai { get; set; } = "ALL";
        public string? TuKhoa { get; set; }
        public DateTime NgayHeThongVn { get; set; }

        // 4 KPI tổng hợp toàn hệ thống (không bị méo khi tìm kiếm)
        public decimal TongPhaiThuConLai { get; set; }
        public int SoDonConCongNo { get; set; }
        public decimal TongPhaiTraConLai { get; set; }
        public int SoPhieuNhapConCongNo { get; set; }

        // Chỉ số minh bạch đối soát
        public int SoDonDaTtThieuPhieuThu { get; set; }
        public int SoPhieuVoHopChuaChi { get; set; }
        public decimal TongNoPhieuVoHop { get; set; }
        public int TongSoDonHopLe { get; set; }
        public int TongSoPhieuNhapHopLe { get; set; }

        public List<CongNoPhaiThuItemViewModel> DanhSachPhaiThu { get; set; } = new();
        public List<CongNoPhaiTraItemViewModel> DanhSachPhaiTra { get; set; } = new();
    }

    public class CongNoPhaiThuItemViewModel
    {
        public int MaDh { get; set; }
        public string MaTraCuuDh { get; set; } = string.Empty;
        public DateTime NgayDat { get; set; }
        public string HoTenNguoiMua { get; set; } = string.Empty;
        public string SdtNguoiMua { get; set; } = string.Empty;
        public string? TenCongTy { get; set; }
        public bool LaDonB2b { get; set; }
        public string PhuongThucTt { get; set; } = string.Empty;
        public string TenPhuongThucTt { get; set; } = string.Empty;
        public string TrangThaiDh { get; set; } = string.Empty;
        public string TenTrangThaiDh { get; set; } = string.Empty;
        public string TrangThaiTt { get; set; } = string.Empty;

        public decimal TongPhaiThu { get; set; }
        public decimal DaThu { get; set; }
        public decimal DaHoanChi { get; set; }
        public decimal ConPhaiThu { get; set; }

        public int SoDotDaGiao { get; set; }
        public int TongSoDotGiao { get; set; }
        public string TienDoGiaoHang => TongSoDotGiao > 0 ? $"{SoDotDaGiao}/{TongSoDotGiao} đợt" : "Tại quầy (POS)";

        public string MaTrangThaiCongNo { get; set; } = "CHUA_THANH_TOAN";
        public string TenTrangThaiCongNo { get; set; } = "Chưa thanh toán";
        public bool CoLechSoQuy { get; set; }
        public int SoPhieuThuLienKet { get; set; }
    }

    public class CongNoPhaiTraItemViewModel
    {
        public int MaPn { get; set; }
        public string SoPhieuNhap { get; set; } = string.Empty;
        public DateTime NgayNhap { get; set; }
        public int? MaNcc { get; set; }
        public string NhaCungCap { get; set; } = string.Empty;
        public int SoMatHang { get; set; }
        public int TongSoLuongNhap { get; set; }

        public decimal TongPhaiTra { get; set; }
        public decimal DaChi { get; set; }
        public decimal ConPhaiTra { get; set; }

        public string MaTrangThaiCongNo { get; set; } = "CHUA_THANH_TOAN";
        public string TenTrangThaiCongNo { get; set; } = "Chưa thanh toán";
        public int SoPhieuChiLienKet { get; set; }
    }

    public class GhiNhanThuNoDonHangRequest
    {
        public int MaDh { get; set; }
        public decimal SoTienThu { get; set; }
        public string PhuongThucTt { get; set; } = "CHUYEN_KHOAN";
        public string? GhiChu { get; set; }
    }

    public class GhiNhanChiTraNccRequest
    {
        public int MaPn { get; set; }
        public decimal SoTienChi { get; set; }
        public string PhuongThucTt { get; set; } = "CHUYEN_KHOAN";
        public string? GhiChu { get; set; }
    }
}
