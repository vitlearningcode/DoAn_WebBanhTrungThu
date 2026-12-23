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

        Task<(byte[] NoiDung, string TenFile)> TaiMauImportLichLamViecAsync();

        Task<(bool Ok, string ThongBao, int SoDaNhap, int SoBoQua)> ImportExcelLichLamViecAsync(
            Stream fileStream,
            int? maNdLap);

        Task<CauHinhNgayLamNghiViewModel> LayCauHinhNgayLamNghiAsync();

        Task<(bool Ok, string ThongBao)> LuuCauHinhNgayLamNghiAsync(
            LuuNgayLamNghiRequest req,
            int? maNdCapNhat);

        Task<ThietLapNhanVienViewModel> XayDungTrangThietLapAsync(string muc = "khoitao");

        Task<(bool Ok, string ThongBao)> LuuCaLamViecAsync(LuuCaLamViecRequest req);

        Task<(bool Ok, string ThongBao)> ChuyenTrangThaiCaAsync(int maCa);

        Task<(bool Ok, string ThongBao)> LuuThietLapLuongAsync(LuuThietLapLuongRequest req);

        Task<BangLuongTrangViewModel> XayDungTrangBangLuongAsync(
            string? tuKhoa = null,
            string locTrangThai = "ALL",
            int? maBlChon = null);

        Task<(bool Ok, string ThongBao, int? MaBlMoi)> TaoBangLuongAsync(
            TaoBangLuongRequest req,
            int? maNdLap);

        Task<(bool Ok, string ThongBao)> CapNhatChiTietLuongAsync(CapNhatChiTietLuongRequest req);

        Task<(bool Ok, string ThongBao)> TinhLaiBangLuongAsync(int maBl);

        Task<(bool Ok, string ThongBao)> ChotBangLuongAsync(int maBl);

        Task<(bool Ok, string ThongBao)> ThanhToanBangLuongAsync(int maBl, string phuongThuc);

        Task<(bool Ok, string ThongBao)> XoaBangLuongAsync(int maBl);

        Task<(byte[]? NoiDung, string TenFile, string? Loi)> XuatExcelBangLuongAsync(int maBl);

        Task<InPhieuLuongViewModel?> XayDungTrangInPhieuLuongAsync(int maBl, int? maCtbl = null);
    }
}
