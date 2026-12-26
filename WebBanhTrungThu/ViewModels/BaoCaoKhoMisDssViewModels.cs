namespace WebBanhTrungThu.ViewModels
{
    public class BaoCaoKhoMisDssViewModel
    {
        public string TabDangChon { get; set; } = "MIS";
        public string LoaiHang { get; set; } = "BANH";
        public DateOnly TuNgay { get; set; }
        public DateOnly DenNgay { get; set; }
        public DateOnly HomNayVn { get; set; }
        public int SoNgayDuTru { get; set; } = 5;
        public string? TuKhoa { get; set; }
        public string LocUuTien { get; set; } = "ALL";

        // 4 KPI Cards (Header)
        public int KpiTongNhapKy { get; set; }
        public int KpiNhapPhieuKy { get; set; }
        public int KpiNhapHoanVaDieuChinhKy { get; set; }
        public int KpiTongXuatKy { get; set; }
        public int KpiXuatBanKy { get; set; }
        public int KpiXuatKhoHuyKy { get; set; }
        public int KpiTonKhaDungHienTai { get; set; }
        public decimal KpiGiaTriTonKhaDung { get; set; }
        public int KpiSoLoCanHan7Ngay { get; set; }
        public int KpiSoLoQuaHanChoHuy { get; set; }
        public int KpiTonQuaHanChoHuy { get; set; }

        // Tab 1: MIS Stock In - Out - Balance
        public List<DongNhapXuatTonMisItem> DanhSachMisBanh { get; set; } = new();
        public List<DongNhapXuatTonMisItem> DanhSachMisVoHop { get; set; } = new();

        public IReadOnlyList<DongNhapXuatTonMisItem> DanhSachMisHienThi =>
            string.Equals(LoaiHang, "VO_HOP", StringComparison.OrdinalIgnoreCase)
                ? DanhSachMisVoHop
                : DanhSachMisBanh;

        // Tab 2: DSS Reorder Recommendations
        public List<DongGoiYNhapHangDssItem> DanhSachDssBanh { get; set; } = new();
        public List<DongGoiYNhapHangDssItem> DanhSachDssVoHop { get; set; } = new();

        public IReadOnlyList<DongGoiYNhapHangDssItem> DanhSachDssHienThi =>
            string.Equals(LoaiHang, "VO_HOP", StringComparison.OrdinalIgnoreCase)
                ? DanhSachDssVoHop
                : DanhSachDssBanh;

        public int SoMatHangKhanCap { get; set; }
        public int SoMatHangCanNhapSom { get; set; }
        public int SoMatHangAnToan { get; set; }
        public int TongSoLuongDeXuatDat { get; set; }
        public decimal TongChiPhiDuKienDat { get; set; }
    }

    public class DongNhapXuatTonMisItem
    {
        public int MaDoiTuong { get; set; }
        public string LoaiDoiTuong { get; set; } = "BANH";
        public string MaCode { get; set; } = string.Empty;
        public string TenHang { get; set; } = string.Empty;
        public string NhomHang { get; set; } = string.Empty;
        public string ThuongHieu { get; set; } = string.Empty;
        public string DonViTinh { get; set; } = "Cái";
        public decimal GiaVon { get; set; }

        public int TonDau { get; set; }
        public int TongNhap { get; set; }
        public int NhapTuPhieu { get; set; }
        public int NhapHoanDonHuy { get; set; }
        public int NhapDieuChinhTang { get; set; }

        public int TongXuat { get; set; }
        public int XuatBanDonHang { get; set; }
        public int XuatKhoHuy { get; set; }
        public int XuatDieuChinhGiam { get; set; }

        public int TonCuoi { get; set; }

        public int TonHienTai { get; set; }
        public int TonKhaDungConHan { get; set; }
        public int TonCanHan7Ngay { get; set; }
        public int TonQuaHanChoHuy { get; set; }

        public bool KhopCongThuc => (TonDau + TongNhap - TongXuat) == TonCuoi;
    }

    public class DongGoiYNhapHangDssItem
    {
        public int MaDoiTuong { get; set; }
        public string LoaiDoiTuong { get; set; } = "BANH";
        public string MaCode { get; set; } = string.Empty;
        public string TenHang { get; set; } = string.Empty;
        public string ThuongHieu { get; set; } = string.Empty;
        public string DonViTinh { get; set; } = "Cái";
        public decimal GiaVonThamChieu { get; set; }

        public int? MaNccChinh { get; set; }
        public string TenNccChinh { get; set; } = string.Empty;

        public int TonKhaDung { get; set; }
        public int TonQuaHanChoHuy { get; set; }
        public int TongBan7Ngay { get; set; }
        public decimal TocDoBan7Ngay { get; set; }
        public int DangChoGiao { get; set; }
        public int SoNgayDuTru { get; set; }
        public int TonToiThieuDeXuat { get; set; }
        public int SoLuongCanDat { get; set; }
        public decimal? SoNgayDuDoanConDu { get; set; }

        public string MaMucDoUuTien { get; set; } = "AN_TOAN";
        public string NhanMucDoUuTien { get; set; } = "An toàn";
        public string LyDoUuTien { get; set; } = string.Empty;
        public string UrlTaoPhieuNhap { get; set; } = string.Empty;
    }
}
