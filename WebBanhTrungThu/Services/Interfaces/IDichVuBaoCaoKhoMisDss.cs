using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.Interfaces
{
    public interface IDichVuBaoCaoKhoMisDss : IDichVuCoSo
    {
        Task<BaoCaoKhoMisDssViewModel> XayDungBaoCaoKhoMisDssAsync(
            string tab = "MIS",
            string loaiHang = "BANH",
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null,
            int soNgayDuTru = 5,
            string? tuKhoa = null,
            string locUuTien = "ALL");

        Task<(byte[] NoiDung, string ContentType, string TenFile)> XuatCsvBaoCaoMisAsync(
            string loaiHang = "BANH",
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null);
    }
}
