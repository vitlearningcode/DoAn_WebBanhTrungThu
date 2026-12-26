using System.ComponentModel.DataAnnotations.Schema;
using WebBanhTrungThu.Services.CoSo;

namespace WebBanhTrungThu.Models.Entities
{
    public partial class SanPhamBanh
    {
        private string? _thuongHieu;
        private string? _nhaCungCap;

        [NotMapped]
        public string ThuongHieu
        {
            get => !string.IsNullOrWhiteSpace(_thuongHieu)
                ? _thuongHieu
                : (MaThuongHieuNavigation?.TenThuongHieu ?? "Đồng Khánh");
            set => _thuongHieu = value;
        }

        [NotMapped]
        public string NhaCungCap
        {
            get => !string.IsNullOrWhiteSpace(_nhaCungCap)
                ? _nhaCungCap
                : (MaNccMacDinhNavigation?.TenNcc ?? "Lò Bánh Đồng Khánh Chính Gốc");
            set => _nhaCungCap = value;
        }

        [NotMapped]
        public decimal PhanTramGiamCanDateHieuLuc
        {
            get
            {
                if (LoSanXuatBanhs == null || !LoSanXuatBanhs.Any()) return 0m;
                DateOnly homNayVn = DichVuCoSo.LayNgayVietNamHienTai();
                var lo = LoSanXuatBanhs
                    .Where(l => l.ConKhaDungBan(homNayVn)
                        && (l.TrangThaiLo == "XA_CAN_DATE" || l.TrangThaiLo == "CAN_DATE" || l.PhanTramGiamCanDate > 0)
                        && l.PhanTramGiamCanDate > 0)
                    .OrderByDescending(l => l.PhanTramGiamCanDate)
                    .FirstOrDefault();
                return lo != null ? Math.Round(lo.PhanTramGiamCanDate, 0) : 0m;
            }
        }

        public int TinhTonKhaDung(DateOnly homNayVn)
        {
            if (LoSanXuatBanhs != null && LoSanXuatBanhs.Count > 0)
            {
                int tonLoConHan = LoSanXuatBanhs
                    .Where(l => l.ConKhaDungBan(homNayVn))
                    .Sum(l => l.SlconLai);
                return Math.Max(0, Math.Min(Math.Max(0, TongTonKho), tonLoConHan));
            }
            return Math.Max(0, TongTonKho);
        }

        public int TinhTonQuaHanChoHuy(DateOnly homNayVn)
        {
            if (LoSanXuatBanhs == null || LoSanXuatBanhs.Count == 0) return 0;
            return LoSanXuatBanhs
                .Where(l => l.SlconLai > 0 && l.DaQuaHanSuDung(homNayVn))
                .Sum(l => l.SlconLai);
        }

        public int TinhTonCanHan(DateOnly homNayVn, int soNgayCanhBao = 7)
        {
            if (LoSanXuatBanhs == null || LoSanXuatBanhs.Count == 0) return 0;
            DateOnly mocCanHan = homNayVn.AddDays(soNgayCanhBao);
            return LoSanXuatBanhs
                .Where(l => l.ConKhaDungBan(homNayVn) && l.HanSuDung <= mocCanHan)
                .Sum(l => l.SlconLai);
        }

        [NotMapped]
        public int TonKhaDung => TinhTonKhaDung(DichVuCoSo.LayNgayVietNamHienTai());

        [NotMapped]
        public int TonQuaHanChoHuy => TinhTonQuaHanChoHuy(DichVuCoSo.LayNgayVietNamHienTai());

        [NotMapped]
        public bool DangXaCanDate => PhanTramGiamCanDateHieuLuc > 0m;

        [NotMapped]
        public decimal DonGiaThucTe => DangXaCanDate
            ? Math.Round(DonGiaLe * (1m - (PhanTramGiamCanDateHieuLuc / 100m)), 0)
            : DonGiaLe;
    }

    public partial class ComboMauCoSan
    {
        private string? _thuongHieu;
        private string? _nhaCungCap;
        private string? _tenDm;

        [NotMapped]
        public string ThuongHieu
        {
            get => !string.IsNullOrWhiteSpace(_thuongHieu)
                ? _thuongHieu
                : (MaThuongHieuNavigation?.TenThuongHieu ?? "Đồng Khánh");
            set => _thuongHieu = value;
        }

        [NotMapped]
        public string NhaCungCap
        {
            get => !string.IsNullOrWhiteSpace(_nhaCungCap)
                ? _nhaCungCap
                : "Lò Bánh Đồng Khánh Chính Gốc";
            set => _nhaCungCap = value;
        }

        [NotMapped]
        public string TenDm
        {
            get => !string.IsNullOrWhiteSpace(_tenDm)
                ? _tenDm
                : (MaDmNavigation?.TenDm ?? "Combo Lễ Hộp");
            set => _tenDm = value;
        }
    }

    public partial class MaKhuyenMai
    {
        [NotMapped]
        public int SoLuotDaDung => SldaDung;

        [NotMapped]
        public int SoLuotToiDa => SltoiDa;

        [NotMapped]
        public decimal GiaTriDonToiThieu => DonToiThieu;
    }

    public partial class LoSanXuatBanh
    {
        [NotMapped]
        public DateTime NgayHetHan => HanSuDung.ToDateTime(TimeOnly.MinValue);

        public bool DaQuaHanSuDung(DateOnly homNayVn) =>
            !string.Equals(TrangThaiLo, "DA_HUY", StringComparison.OrdinalIgnoreCase)
            && (HanSuDung < homNayVn || string.Equals(TrangThaiLo, "HET_HAN", StringComparison.OrdinalIgnoreCase));

        public bool ConKhaDungBan(DateOnly homNayVn) =>
            SlconLai > 0
            && HanSuDung >= homNayVn
            && !string.Equals(TrangThaiLo, "DA_HUY", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(TrangThaiLo, "HET_HAN", StringComparison.OrdinalIgnoreCase);

        public bool LaCanHan(DateOnly homNayVn, int soNgayCanhBao = 7) =>
            ConKhaDungBan(homNayVn) && HanSuDung <= homNayVn.AddDays(soNgayCanhBao);
    }

    public partial class DotGiaoHangDaDiem
    {
        [NotMapped]
        public string? TenNguoiNhanThiep { get; set; }

        [NotMapped]
        public string? TenNguoiGuiThiep { get; set; }
    }
}
