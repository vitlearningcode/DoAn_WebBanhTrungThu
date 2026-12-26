using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Hubs;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller quản trị Lô sản xuất FEFO, Xuất hủy nhanh lô quá hạn sử dụng
    /// và Báo cáo MIS/DSS Nhập - Xuất - Tồn &amp; Gợi ý đặt nhập hàng tối thiểu.
    /// </summary>
    [Authorize(Policy = "ChinhSachQuanTriHeThong")]
    public class KhoFefoAdminController : ControllerQuanTriCoSo
    {
        private readonly IDichVuQuanTriKhoFefo _dichVuKhoFefo;
        private readonly IDichVuBaoCaoKhoMisDss _dichVuBaoCao;
        private readonly IHubContext<PosRealtimeHub> _hubContext;

        public KhoFefoAdminController(
            CSDLBanhTrungThuContext db,
            IDichVuQuanTriKhoFefo dichVuKhoFefo,
            IDichVuBaoCaoKhoMisDss dichVuBaoCao,
            IHubContext<PosRealtimeHub> hubContext) : base(db)
        {
            _dichVuKhoFefo = dichVuKhoFefo;
            _dichVuBaoCao = dichVuBaoCao;
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            string locTrangThai = "ALL",
            string locGiamGia = "ALL")
        {
            var vm = await _dichVuKhoFefo.XayDungDuLieuKiemKhoAsync(tuKhoa, locTrangThai, locGiamGia);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuatHuyLoQuaHan(
            int? maLo,
            List<int>? danhSachMaLo,
            bool huyTatCaQuaHan = false,
            string? ghiChu = null,
            string? returnUrl = null)
        {
            var dsTarget = new List<int>();
            if (maLo.HasValue && maLo.Value > 0) dsTarget.Add(maLo.Value);
            if (danhSachMaLo != null && danhSachMaLo.Count > 0)
            {
                dsTarget.AddRange(danhSachMaLo.Where(x => x > 0));
            }
            if (huyTatCaQuaHan && dsTarget.Count == 0)
            {
                DateOnly homNayVn = DichVuCoSo.LayNgayVietNamHienTai();
                dsTarget = await _db.LoSanXuatBanhs
                    .AsNoTracking()
                    .Where(l => l.SlconLai > 0
                        && l.TrangThaiLo != "DA_HUY"
                        && (l.HanSuDung < homNayVn || l.TrangThaiLo == "HET_HAN"))
                    .OrderBy(l => l.MaLo)
                    .Select(l => l.MaLo)
                    .ToListAsync();
            }

            var ketQua = await _dichVuKhoFefo.XuatHuyLoQuaHanAsync(
                dsTarget,
                LayHoTenNhanSuHienTai(),
                LayMaNhanSuHienTai(),
                ghiChu);

            if (ketQua.ThanhCong && ketQua.DanhSachTonKhoMoi.Count > 0)
            {
                try
                {
                    var payload = ketQua.DanhSachTonKhoMoi
                        .Select(x => new { maBanh = x.MaBanh, tonKhoMoi = x.TonKhaDungMoi })
                        .ToList();
                    await _hubContext.Clients.All.SendAsync("CapNhatTonKhoRealtime", payload);
                }
                catch
                {
                    // Không làm gián đoạn phản hồi khi SignalR tạm thời chưa kết nối
                }
            }

            bool yeuCauJson = Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

            if (yeuCauJson)
            {
                return Json(new
                {
                    thanhCong = ketQua.ThanhCong,
                    thongBao = ketQua.ThongBao,
                    maPx = ketQua.MaPx,
                    soPhieuXuat = ketQua.SoPhieuXuat,
                    soLoDaHuy = ketQua.SoLoDaHuy,
                    tongSoLuongHuy = ketQua.TongSoLuongHuy,
                    tongGiaTriVonHuy = ketQua.TongGiaTriVonHuy,
                    danhSachTonKhoMoi = ketQua.DanhSachTonKhoMoi.Select(x => new { maBanh = x.MaBanh, tonKhoMoi = x.TonKhaDungMoi })
                });
            }

            TempData[ketQua.ThanhCong ? "ThongBaoAdmin" : "LoiAdmin"] = ketQua.ThongBao;
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> BaoCaoNhapXuatTon(
            string tab = "MIS",
            string loaiHang = "BANH",
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null,
            int soNgayDuTru = 5,
            string? tuKhoa = null,
            string locUuTien = "ALL")
        {
            var vm = await _dichVuBaoCao.XayDungBaoCaoKhoMisDssAsync(
                tab, loaiHang, tuNgay, denNgay, soNgayDuTru, tuKhoa, locUuTien);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> XuatCsvNhapXuatTon(
            string loaiHang = "BANH",
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null)
        {
            var (noiDung, contentType, tenFile) = await _dichVuBaoCao.XuatCsvBaoCaoMisAsync(loaiHang, tuNgay, denNgay);
            return File(noiDung, contentType, tenFile);
        }

        [HttpGet]
        public async Task<IActionResult> DuLieuBaoCaoJson(
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null,
            int soNgayDuTru = 5)
        {
            var vm = await _dichVuBaoCao.XayDungBaoCaoKhoMisDssAsync("MIS", "BANH", tuNgay, denNgay, soNgayDuTru);
            return Json(new
            {
                tuNgay = vm.TuNgay.ToString("yyyy-MM-dd"),
                denNgay = vm.DenNgay.ToString("yyyy-MM-dd"),
                homNayVn = vm.HomNayVn.ToString("yyyy-MM-dd"),
                soNgayDuTru = vm.SoNgayDuTru,
                misBanh = vm.DanhSachMisBanh,
                misVoHop = vm.DanhSachMisVoHop,
                dssBanh = vm.DanhSachDssBanh,
                dssVoHop = vm.DanhSachDssVoHop,
                kpi = new
                {
                    vm.KpiTongNhapKy,
                    vm.KpiTongXuatKy,
                    vm.KpiTonKhaDungHienTai,
                    vm.KpiSoLoCanHan7Ngay,
                    vm.KpiSoLoQuaHanChoHuy,
                    vm.KpiTonQuaHanChoHuy
                }
            });
        }
    }
}
