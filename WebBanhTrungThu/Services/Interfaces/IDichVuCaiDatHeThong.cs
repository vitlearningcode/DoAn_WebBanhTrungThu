using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.Interfaces
{
    public interface IDichVuCaiDatHeThong : IDichVuCoSo
    {
        Task<CaiDatHeThongViewModel> XayDungTrangCaiDatAsync(string? muc);
        Task<CauHinhCuaHang> LayCauHinhCuaHangAsync();
        string TaoAnhQrUrlBase64(string url);
        Task<(bool ThanhCong, string ThongBao)> LuuCauHinhMoMoAsync(CauHinhThanhToanQr model, int? maNdCapNhat = null);
        Task<(bool ThanhCong, string ThongBao)> LuuCauHinhCuaHangAsync(CauHinhCuaHang model, int? maNdCapNhat = null);
        Task<(bool ThanhCong, string ThongBao)> LuuCauHinhVanChuyenAsync(CauHinhVanChuyen model, int? maNdCapNhat = null);
        Task<(bool ThanhCong, string ThongBao)> LuuCauHinhHoiVienVipAsync(CauHinhHoiVienVip model, int? maNdCapNhat = null);
        Task<(bool ThanhCong, string ThongBao)> LuuCauHinhBannerAsync(LuuBannerLandingRequest req, string webRootPath);
        Task<(bool ThanhCong, string ThongBao)> ChuyenTrangThaiBannerAsync(int maPhanKhu);
    }
}
