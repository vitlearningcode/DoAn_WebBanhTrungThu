using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller điều phối Quản trị Nhân viên &amp; Phân quyền 2 vai trò (Chủ cửa hàng / Nhân viên Bán hàng).
    /// </summary>
    [Authorize(Policy = "ChinhSachQuanTriHeThong")]
    public class NhanVienAdminController : ControllerQuanTriCoSo
    {
        private readonly IDichVuQuanTriNhanVien _dichVuNhanVien;
        private readonly IDichVuHrm _dichVuHrm;

        public NhanVienAdminController(
            CSDLBanhTrungThuContext db,
            IDichVuQuanTriNhanVien dichVuNhanVien,
            IDichVuHrm dichVuHrm) : base(db)
        {
            _dichVuNhanVien = dichVuNhanVien;
            _dichVuHrm = dichVuHrm;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            string locVaiTro = "ALL",
            string locChiNhanh = "ALL",
            string locCaLamViec = "ALL",
            string locTrangThai = "ALL")
        {
            var vm = await _dichVuNhanVien.XayDungTrangNhanVienAsync(
                tuKhoa, locVaiTro, locChiNhanh, locCaLamViec, locTrangThai, LayMaNhanSuHienTai());
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ChiTietJson(int id)
        {
            var data = await _dichVuNhanVien.LayChiTietNhanVienJsonAsync(id);
            if (data == null)
            {
                return JsonThatBai("Không tìm thấy thông tin nhân viên.");
            }
            return Json(new { thanhCong = true, duLieu = data });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuNhanVien(LuuNhanVienRequest req)
        {
            var (ok, thongBao) = await _dichVuNhanVien.LuuNhanVienAsync(req, LayMaNhanSuHienTai());
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DatLaiMatKhau(DatLaiMatKhauNvRequest req)
        {
            var (ok, thongBao) = await _dichVuNhanVien.DatLaiMatKhauAsync(req);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChuyenTrangThaiKhoa(int maNd)
        {
            var (ok, thongBao) = await _dichVuNhanVien.ChuyenTrangThaiKhoaAsync(maNd, LayMaNhanSuHienTai());
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(Index));
        }

        // ==================== HRM PHASE 3: LỊCH LÀM VIỆC ====================

        [HttpGet]
        public async Task<IActionResult> LichLamViec(
            DateOnly? ngayMoc,
            string cheDo = "NHAN_VIEN",
            string? tuKhoa = null)
        {
            var vm = await _dichVuHrm.XayDungTrangLichLamViecAsync(ngayMoc, cheDo, tuKhoa);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemLichLamViec(ThemLichLamViecRequest req)
        {
            var (ok, thongBao, soLichDaThem) = await _dichVuHrm.ThemLichLamViecAsync(req, LayMaNhanSuHienTai());
            if (LaYeuCauAjax())
            {
                return Json(new { thanhCong = ok, thongBao, soLichDaThem });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            string cheDo = string.IsNullOrWhiteSpace(req.CheDoQuayLai) ? "NHAN_VIEN" : req.CheDoQuayLai;
            return RedirectToAction(nameof(LichLamViec), new
            {
                ngayMoc = string.IsNullOrWhiteSpace(req.NgayMocQuayLai) ? req.NgayLam : req.NgayMocQuayLai,
                cheDo
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaLichLamViec(int maLich, string? ngayMoc = null, string cheDo = "NHAN_VIEN")
        {
            var (ok, thongBao) = await _dichVuHrm.XoaLichLamViecAsync(maLich);
            if (LaYeuCauAjax())
            {
                return Json(new { thanhCong = ok, thongBao });
            }

            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(LichLamViec), new { ngayMoc, cheDo });
        }

        [HttpGet]
        public async Task<IActionResult> XuatExcelLichLamViec(DateOnly? ngayMoc)
        {
            var (noiDung, tenFile) = await _dichVuHrm.XuatExcelLichLamViecAsync(ngayMoc);
            return File(noiDung, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
        }

        [HttpGet]
        public async Task<IActionResult> TaiMauImportLichLamViec()
        {
            var (noiDung, tenFile) = await _dichVuHrm.TaiMauImportLichLamViecAsync();
            return File(noiDung, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportExcelLichLamViec(
            IFormFile? fileExcel,
            string? ngayMoc = null,
            string cheDo = "NHAN_VIEN")
        {
            if (fileExcel == null || fileExcel.Length == 0)
            {
                TempData["LoiAdmin"] = "Vui lòng chọn file Excel (.xlsx) cần nhập lịch làm việc.";
                return RedirectToAction(nameof(LichLamViec), new { ngayMoc, cheDo });
            }

            if (!fileExcel.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                TempData["LoiAdmin"] = "Chỉ hỗ trợ nhập file Excel định dạng .xlsx.";
                return RedirectToAction(nameof(LichLamViec), new { ngayMoc, cheDo });
            }

            using var stream = fileExcel.OpenReadStream();
            var (ok, thongBao, _, _) = await _dichVuHrm.ImportExcelLichLamViecAsync(stream, LayMaNhanSuHienTai());
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(LichLamViec), new { ngayMoc, cheDo });
        }

        // ==================== HRM PHASE 3: THIẾT LẬP NHÂN VIÊN ====================

        [HttpGet]
        public async Task<IActionResult> ThietLap(string muc = "khoitao")
        {
            var vm = await _dichVuHrm.XayDungTrangThietLapAsync(muc);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuCaLamViec(LuuCaLamViecRequest req)
        {
            var (ok, thongBao) = await _dichVuHrm.LuuCaLamViecAsync(req);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(ThietLap), new { muc = "ca" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChuyenTrangThaiCa(int maCa)
        {
            var (ok, thongBao) = await _dichVuHrm.ChuyenTrangThaiCaAsync(maCa);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(ThietLap), new { muc = "ca" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuThietLapLuong(LuuThietLapLuongRequest req)
        {
            var (ok, thongBao) = await _dichVuHrm.LuuThietLapLuongAsync(req);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(ThietLap), new { muc = "luong" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuNgayLamNghi(LuuNgayLamNghiRequest req)
        {
            var (ok, thongBao) = await _dichVuHrm.LuuCauHinhNgayLamNghiAsync(req, LayMaNhanSuHienTai());
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(ThietLap), new { muc = "ngaynghi" });
        }

        // ==================== HRM PHASE 4: BẢNG LƯƠNG & SỔ QUỸ ====================

        [HttpGet]
        public async Task<IActionResult> BangLuong(
            string? tuKhoa = null,
            string locTrangThai = "ALL",
            int? maBlChon = null)
        {
            var vm = await _dichVuHrm.XayDungTrangBangLuongAsync(tuKhoa, locTrangThai, maBlChon);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoBangLuong(TaoBangLuongRequest req)
        {
            var (ok, thongBao, maBlMoi) = await _dichVuHrm.TaoBangLuongAsync(req, LayMaNhanSuHienTai());
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(BangLuong), maBlMoi.HasValue ? new { maBlChon = maBlMoi.Value } : null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatChiTietLuong(CapNhatChiTietLuongRequest req)
        {
            var (ok, thongBao) = await _dichVuHrm.CapNhatChiTietLuongAsync(req);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(BangLuong), new { maBlChon = req.MaBl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TinhLaiBangLuong(int maBl)
        {
            var (ok, thongBao) = await _dichVuHrm.TinhLaiBangLuongAsync(maBl);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(BangLuong), new { maBlChon = maBl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChotBangLuong(int maBl)
        {
            var (ok, thongBao) = await _dichVuHrm.ChotBangLuongAsync(maBl);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(BangLuong), new { maBlChon = maBl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThanhToanBangLuong(int maBl, string phuongThuc = "CHUYEN_KHOAN")
        {
            var (ok, thongBao) = await _dichVuHrm.ThanhToanBangLuongAsync(maBl, phuongThuc);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(BangLuong), new { maBlChon = maBl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaBangLuong(int maBl)
        {
            var (ok, thongBao) = await _dichVuHrm.XoaBangLuongAsync(maBl);
            TempData[ok ? "ThongBaoAdmin" : "LoiAdmin"] = thongBao;
            return RedirectToAction(nameof(BangLuong));
        }

        [HttpGet]
        public async Task<IActionResult> XuatExcelBangLuong(int maBl)
        {
            var (noiDung, tenFile, loi) = await _dichVuHrm.XuatExcelBangLuongAsync(maBl);
            if (noiDung == null)
            {
                TempData["LoiAdmin"] = loi ?? "Không thể xuất file Excel bảng lương.";
                return RedirectToAction(nameof(BangLuong));
            }
            return File(noiDung, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
        }

        [HttpGet]
        public async Task<IActionResult> InPhieuLuong(int maBl, int? maCtbl = null)
        {
            var vm = await _dichVuHrm.XayDungTrangInPhieuLuongAsync(maBl, maCtbl);
            if (vm == null)
            {
                TempData["LoiAdmin"] = "Không tìm thấy bảng lương hoặc phiếu lương cần in.";
                return RedirectToAction(nameof(BangLuong));
            }
            return View(vm);
        }

        private bool LaYeuCauAjax()
        {
            return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        }
    }
}
