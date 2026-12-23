using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.Interfaces
{
    public interface IDichVuHrm
    {
        Task<LichLamViecTrangViewModel> XayDungTrangLichLamViecAsync(
            DateOnly? ngayMoc,
            string cheDo = "NHAN_VIEN",
            string? tuKhoa = null);

        Task<(bool Ok, string ThongBao, int SoLichDaThem)> ThemLichLamViecAsync(
            ThemLichLamViecRequest req,
            int? maNdLap);

        Task<(bool Ok, string ThongBao)> XoaLichLamViecAsync(int maLich);

        Task<(byte[] NoiDung, string TenFile)> XuatExcelLichLamViecAsync(DateOnly? ngayMoc);

        Task<ThietLapNhanVienViewModel> XayDungTrangThietLapAsync(string muc = "khoitao");

        Task<(bool Ok, string ThongBao)> LuuCaLamViecAsync(LuuCaLamViecRequest req);

        Task<(bool Ok, string ThongBao)> ChuyenTrangThaiCaAsync(int maCa);

        Task<(bool Ok, string ThongBao)> LuuThietLapLuongAsync(LuuThietLapLuongRequest req);

        Task<BangLuongTrangViewModel> XayDungTrangBangLuongAsync();
    }
}
