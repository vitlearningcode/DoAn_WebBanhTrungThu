using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Services.Interfaces;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller mỏng nhẹ (< 6KB) điều phối Quản trị Đơn hàng Đại lý Nguyệt Cát ERP.
    /// Kế thừa từ ControllerQuanTriCoSo và ủy quyền toàn bộ nghiệp vụ sang DichVuQuanTriDonHang.
    /// </summary>
    [Authorize(Policy = "ChinhSachTacNghiepBanHang")]
    public class DonHangAdminController : ControllerQuanTriCoSo
    {
        private readonly IDichVuQuanTriDonHang _dichVuQuanTriDonHang;

        public DonHangAdminController(CSDLBanhTrungThuContext db, IDichVuQuanTriDonHang dichVuQuanTriDonHang) : base(db)
        {
            _dichVuQuanTriDonHang = dichVuQuanTriDonHang;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            string? locTrangThai,
            string? locLoaiDon,
            string? locPhuongThuc,
            string? locThoiGian,
            string? tab = null)
        {
            if (string.IsNullOrWhiteSpace(locTrangThai) && string.Equals(tab, "GIAO_HANG", StringComparison.OrdinalIgnoreCase))
            {
                locTrangThai = "GIAO_HANG";
            }

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.LocTrangThai = locTrangThai ?? "ALL";
            ViewBag.LocLoaiDon = locLoaiDon ?? "ALL";
            ViewBag.LocPhuongThuc = locPhuongThuc ?? "ALL";
            ViewBag.LocThoiGian = locThoiGian ?? "ALL";

            var danhSach = await _dichVuQuanTriDonHang.LayDanhSachDonHangLocAsync(
                tuKhoa, locTrangThai, locLoaiDon, locPhuongThuc, locThoiGian);

            return View(danhSach);
        }

        [HttpGet]
        public async Task<IActionResult> ChiTiet(int id)
        {
            var vm = await _dichVuQuanTriDonHang.XayDungChiTietDonHangQrAsync(
                id, Request.Scheme, Request.Host.ToString(), asNoTracking: false);

            if (vm == null) return RedirectToAction(nameof(Index));
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> InHoaDon(int id)
        {
            var vm = await _dichVuQuanTriDonHang.XayDungChiTietDonHangQrAsync(
                id, Request.Scheme, Request.Host.ToString(), asNoTracking: true);

            if (vm == null) return RedirectToAction(nameof(Index));
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanChuyenKhoanQr(int maDh, string? returnUrl)
        {
            string? thongBao = await _dichVuQuanTriDonHang.XacNhanChuyenKhoanQrAsync(maDh, LayTenQuanTriVienDangNhap());
            if (!string.IsNullOrWhiteSpace(thongBao)) TempData["ThongBaoAdmin"] = thongBao;

            if (!string.IsNullOrWhiteSpace(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThai(
            int maDh,
            string? trangThaiDh,
            string? trangThaiTt,
            bool laAdminOverride = false,
            string? ghiChuDieuChinh = null,
            string? returnUrl = null)
        {
            bool yeuCauJson = Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

            if (laAdminOverride && !(User.IsInRole("QUAN_TRI") || User.IsInRole("ADMIN")))
            {
                const string msgQuyen = "Chỉ Quản trị viên (Chủ cửa hàng) mới có quyền điều chỉnh trạng thái thủ công!";
                if (yeuCauJson) return Json(new { thanhCong = false, thongBao = msgQuyen });
                TempData["LoiAdmin"] = msgQuyen;
                return RedirectToAction(nameof(Index));
            }

            var (ok, thongBao) = await _dichVuQuanTriDonHang.CapNhatTrangThaiDonHangAsync(
                maDh, trangThaiDh, trangThaiTt, laAdminOverride, ghiChuDieuChinh, LayTenQuanTriVienDangNhap());

            if (yeuCauJson)
            {
                return Json(new { thanhCong = ok, thongBao });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThaiDotGiao(
            int maDotGh,
            string trangThaiGiao = "DA_GIAO_THANH_CONG",
            string? returnUrl = null)
        {
            var (ok, thongBao, maDh) = await _dichVuQuanTriDonHang.CapNhatTrangThaiDotGiaoAsync(
                maDotGh, trangThaiGiao, LayTenQuanTriVienDangNhap());

            bool yeuCauJson = Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
            if (yeuCauJson)
            {
                return Json(new { thanhCong = ok, thongBao, maDh });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            if (maDh > 0) return RedirectToAction(nameof(ChiTiet), new { id = maDh });
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDonVaHoanTien(
            int maDh,
            string? maNganHangHoan,
            string? soTaiKhoanHoan,
            string? tenChuTkHoan,
            string? lyDoHuy,
            string? returnUrl)
        {
            string? thongBao = await _dichVuQuanTriDonHang.HuyDonVaHoanTienAsync(
                maDh, maNganHangHoan, soTaiKhoanHoan, tenChuTkHoan, lyDoHuy, LayTenQuanTriVienDangNhap());

            if (!string.IsNullOrWhiteSpace(thongBao)) TempData["ThongBaoAdmin"] = thongBao;

            if (!string.IsNullOrWhiteSpace(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction(nameof(Index));
        }
    }
}
