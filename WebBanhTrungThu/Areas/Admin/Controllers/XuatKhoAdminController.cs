using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Hubs;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    [Authorize(Policy = "ChinhSachQuanTriHeThong")]
    public class XuatKhoAdminController : ControllerQuanTriCoSo
    {
        private readonly IDichVuXuatKho _dichVuXuatKho;
        private readonly IDichVuQuanTriKhoFefo _dichVuKhoFefo;
        private readonly IHubContext<PosRealtimeHub> _hubContext;

        public XuatKhoAdminController(
            CSDLBanhTrungThuContext db,
            IDichVuXuatKho dichVuXuatKho,
            IDichVuQuanTriKhoFefo dichVuKhoFefo,
            IHubContext<PosRealtimeHub> hubContext) : base(db)
        {
            _dichVuXuatKho = dichVuXuatKho;
            _dichVuKhoFefo = dichVuKhoFefo;
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            string locLoaiXuat = "ALL",
            string locTrangThai = "ALL")
        {
            var vm = await _dichVuXuatKho.XayDungTrangXuatKhoAsync(tuKhoa, locLoaiXuat, locTrangThai);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoPhieuXuat(TaoPhieuXuatRequest req)
        {
            try
            {
                var (ok, thongBao) = await _dichVuXuatKho.TaoPhieuXuatAsync(
                    req,
                    LayHoTenNhanSuHienTai(),
                    LayMaNhanSuHienTai());
                TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            }
            catch (InvalidOperationException ex)
            {
                TempData["LoiAdmin"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyPhieuXuat(int maPx)
        {
            var (ok, thongBao) = await _dichVuXuatKho.HuyPhieuXuatAsync(maPx);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuatHuyLoQuaHan(
            int? maLo,
            List<int>? danhSachMaLo,
            string? ghiChu = null,
            string? returnUrl = null)
        {
            var dsTarget = new List<int>();
            if (maLo.HasValue && maLo.Value > 0) dsTarget.Add(maLo.Value);
            if (danhSachMaLo != null && danhSachMaLo.Count > 0) dsTarget.AddRange(danhSachMaLo.Where(x => x > 0));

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
                catch { }
            }

            TempData[ketQua.ThanhCong ? "ThongBaoAdmin" : "LoiAdmin"] = ketQua.ThongBao;
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
