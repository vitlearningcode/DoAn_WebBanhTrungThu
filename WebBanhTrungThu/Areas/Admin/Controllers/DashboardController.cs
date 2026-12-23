using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Services.Interfaces;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    [Authorize(Policy = "ChinhSachQuanTriHeThong")]
    public class DashboardController : ControllerQuanTriCoSo
    {
        private readonly IDichVuThongKeVaSoQuy _dichVuThongKeVaSoQuy;

        public DashboardController(CSDLBanhTrungThuContext db, IDichVuThongKeVaSoQuy dichVuThongKeVaSoQuy) : base(db)
        {
            _dichVuThongKeVaSoQuy = dichVuThongKeVaSoQuy;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vm = await _dichVuThongKeVaSoQuy.XayDungDashboardAsync();
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> DuLieuBieuDo(
            string? phamVi = "TAT_CA",
            string? kieuDoanhThu = "NGAY",
            string? kieuTopHang = "DOANH_THU")
        {
            var data = await _dichVuThongKeVaSoQuy.LayDuLieuBieuDoAsync(phamVi, kieuDoanhThu, kieuTopHang);
            return Json(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KhoiPhucDuLieuGoc()
        {
            TempData["ThongBaoAdmin"] = await _dichVuThongKeVaSoQuy.KhoiPhucDuLieuGocAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
