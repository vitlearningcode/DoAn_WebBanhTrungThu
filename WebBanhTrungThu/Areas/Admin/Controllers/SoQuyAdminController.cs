using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    [Authorize(Policy = "ChinhSachQuanTriHeThong")]
    public class SoQuyAdminController : ControllerQuanTriCoSo
    {
        private readonly IDichVuThongKeVaSoQuy _dichVuThongKeVaSoQuy;
        private readonly IDichVuCongNo _dichVuCongNo;

        public SoQuyAdminController(
            CSDLBanhTrungThuContext db,
            IDichVuThongKeVaSoQuy dichVuThongKeVaSoQuy,
            IDichVuCongNo dichVuCongNo) : base(db)
        {
            _dichVuThongKeVaSoQuy = dichVuThongKeVaSoQuy;
            _dichVuCongNo = dichVuCongNo;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? locPhuongThuc, string? locLoaiPhieu, string? tuKhoa)
        {
            var (vm, locHienTai) = await _dichVuThongKeVaSoQuy.XayDungSoQuyAsync(locPhuongThuc, locLoaiPhieu, tuKhoa);
            ViewBag.LocPhuongThuc = locHienTai;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LapPhieuThuChi(
            string loaiPhieu,
            string hangMuc,
            decimal soTien,
            string phuongThuc,
            string doiTuong,
            string? maTraCuuDh,
            string? ghiChu)
        {
            var (thanhCong, thongBao) = await _dichVuThongKeVaSoQuy.LapPhieuThuChiThuCongAsync(
                loaiPhieu, hangMuc, soTien, phuongThuc, doiTuong, maTraCuuDh, ghiChu);

            if (thanhCong)
            {
                TempData["ThongBaoAdmin"] = thongBao;
            }
            else
            {
                TempData["LoiAdmin"] = thongBao;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CapNhatCauHinhQrMoMo(
            string soTaiKhoanMoMo,
            string tenChuTaiKhoan,
            string maNganHang,
            string maBinVietQr,
            string mauNoiDungCk,
            string? returnUrl)
        {
            TempData["ThongBaoAdmin"] = _dichVuThongKeVaSoQuy.CapNhatCauHinhQrMoMo(
                soTaiKhoanMoMo, tenChuTaiKhoan, maNganHang, maBinVietQr, mauNoiDungCk);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatPhieuThuChi(
            int maPhieu,
            string hangMuc,
            decimal soTien,
            string phuongThuc,
            string doiTuong,
            string? ghiChu)
        {
            var (ok, thongBao) = await _dichVuThongKeVaSoQuy.CapNhatPhieuThuChiAsync(
                maPhieu, hangMuc, soTien, phuongThuc, doiTuong, ghiChu);

            if (LaYeuCauJson())
            {
                return Json(new { thanhCong = ok, thongBao });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaPhieuThuChi(int maPhieu)
        {
            var (ok, thongBao) = await _dichVuThongKeVaSoQuy.XoaPhieuThuChiAsync(maPhieu);

            if (LaYeuCauJson())
            {
                return Json(new { thanhCong = ok, thongBao });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(Index));
        }

        // =========================================================================
        // BÁO CÁO CÔNG NỢ PHẢI THU (KHÁCH HÀNG / B2B) & PHẢI TRẢ (NHÀ CUNG CẤP)
        // =========================================================================

        [HttpGet]
        public async Task<IActionResult> CongNo(
            string tab = "PHAI_THU",
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null)
        {
            var vm = await _dichVuCongNo.XayDungBaoCaoCongNoAsync(tab, chiHienConNo, locTrangThai, tuKhoa);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GhiNhanThuNo(
            GhiNhanThuNoDonHangRequest req,
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null)
        {
            var (ok, thongBao, conPhaiThuMoi, maPhieuHienThi) = await _dichVuCongNo.GhiNhanThuNoDonHangAsync(
                req, LayHoTenNhanSuHienTai());

            if (LaYeuCauJson())
            {
                return Json(new { thanhCong = ok, thongBao, conPhaiThuMoi, maPhieuHienThi });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(CongNo), new { tab = "PHAI_THU", chiHienConNo, locTrangThai, tuKhoa });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GhiNhanChiTraNcc(
            GhiNhanChiTraNccRequest req,
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null)
        {
            var (ok, thongBao, conPhaiTraMoi, maPhieuHienThi) = await _dichVuCongNo.GhiNhanChiTraNccAsync(
                req, LayHoTenNhanSuHienTai());

            if (LaYeuCauJson())
            {
                return Json(new { thanhCong = ok, thongBao, conPhaiTraMoi, maPhieuHienThi });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(CongNo), new { tab = "PHAI_TRA", chiHienConNo, locTrangThai, tuKhoa });
        }

        [HttpGet]
        public async Task<IActionResult> XuatCsvCongNo(
            string tab = "PHAI_THU",
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null)
        {
            var (noiDung, contentType, tenFile) = await _dichVuCongNo.XuatCsvCongNoAsync(
                tab, chiHienConNo, locTrangThai, tuKhoa);
            return File(noiDung, contentType, tenFile);
        }

        private bool LaYeuCauJson()
        {
            return Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        }
    }
}
