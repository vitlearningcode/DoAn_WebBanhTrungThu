using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.Interfaces
{
    public interface IDichVuCongNo : IDichVuCoSo
    {
        Task<CongNoAdminViewModel> XayDungBaoCaoCongNoAsync(
            string tab = "PHAI_THU",
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null);

        Task<(bool ThanhCong, string ThongBao, decimal ConPhaiThuMoi, string? MaPhieuHienThi)> GhiNhanThuNoDonHangAsync(
            GhiNhanThuNoDonHangRequest req,
            string nguoiThucHien);

        Task<(bool ThanhCong, string ThongBao, decimal ConPhaiTraMoi, string? MaPhieuHienThi)> GhiNhanChiTraNccAsync(
            GhiNhanChiTraNccRequest req,
            string nguoiThucHien);

        Task<(byte[] NoiDung, string ContentType, string TenFile)> XuatCsvCongNoAsync(
            string tab = "PHAI_THU",
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null);
    }
}
