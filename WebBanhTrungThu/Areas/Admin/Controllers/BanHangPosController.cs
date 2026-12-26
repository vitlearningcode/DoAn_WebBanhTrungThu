using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WebBanhTrungThu.Areas.Admin.Controllers.CoSo;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Hubs;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Areas.Admin.Controllers
{
    /// <summary>
    /// Controller điều phối màn hình Bán hàng tại quầy Nguyệt Cát ERP Web POS (Desktop &amp; iOS Mobile PWA),
    /// cổng đăng nhập nhân sự theo mã cửa hàng, SignalR realtime và chống tạo đơn trùng Idempotency.
    /// </summary>
    [Authorize(Policy = "ChinhSachTacNghiepBanHang")]
    public class BanHangPosController : ControllerQuanTriCoSo
    {
        private static readonly HashSet<string> _vaiTroNhanSuHopLe = new(StringComparer.OrdinalIgnoreCase)
        {
            "ADMIN", "QUAN_TRI", "NHAN_VIEN", "THU_NGAN", "NV_BAN_HANG", "GIAO_HANG"
        };

        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _idemLocks = new();

        private readonly IDichVuBanHangPos _dichVuPos;
        private readonly IDichVuQuanTriKhoFefo _dichVuKhoFefo;
        private readonly IDichVuHoiVien _dichVuHoiVien;
        private readonly IDichVuCaiDatHeThong _dichVuCaiDat;
        private readonly IMemoryCache _memoryCache;
        private readonly IHubContext<PosRealtimeHub> _hubContext;

        public BanHangPosController(
            CSDLBanhTrungThuContext db,
            IDichVuBanHangPos dichVuPos,
            IDichVuQuanTriKhoFefo dichVuKhoFefo,
            IDichVuHoiVien dichVuHoiVien,
            IDichVuCaiDatHeThong dichVuCaiDat,
            IMemoryCache memoryCache,
            IHubContext<PosRealtimeHub> hubContext) : base(db)
        {
            _dichVuPos = dichVuPos;
            _dichVuKhoFefo = dichVuKhoFefo;
            _dichVuHoiVien = dichVuHoiVien;
            _dichVuCaiDat = dichVuCaiDat;
            _memoryCache = memoryCache;
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            string tenThuNgan = LayHoTenNhanSuHienTai();
            string vaiTro = LayVaiTroNhanSuHienTai();
            var vm = await _dichVuPos.XayDungDuLieuManHinhPosAsync(tenThuNgan, vaiTro);
            return View(vm);
        }

        [HttpGet, AllowAnonymous]
        public IActionResult DangNhap(string? maCuaHang = null, string? mobile = null)
        {
            string m = (mobile ?? string.Empty).Trim();
            bool laMobile = m == "1" || string.Equals(m, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(m, "yes", StringComparison.OrdinalIgnoreCase);
            ViewBag.MaCuaHangGoiY = (maCuaHang ?? string.Empty).Trim().ToUpperInvariant();
            ViewBag.TaiKhoanDaNhap = string.Empty;
            ViewBag.LaMobile = laMobile;
            return View("DangNhap");
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(
            string? maCuaHang,
            string? taiKhoan,
            string? matKhau,
            bool laThietBiDiDong = false)
        {
            string maNhap = (maCuaHang ?? string.Empty).Trim().ToUpperInvariant();
            string taiKhoanNhap = (taiKhoan ?? string.Empty).Trim();

            ViewBag.MaCuaHangGoiY = maNhap;
            ViewBag.TaiKhoanDaNhap = taiKhoanNhap;
            ViewBag.LaMobile = laThietBiDiDong;

            var cauHinh = await _dichVuCaiDat.LayCauHinhCuaHangAsync();
            string maHeThong = string.IsNullOrWhiteSpace(cauHinh.MaCuaHang) ? "NGUYETCAT" : cauHinh.MaCuaHang.Trim();

            if (string.IsNullOrWhiteSpace(maNhap) || !string.Equals(maNhap, maHeThong, StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.LoiDangNhap = "Mã cửa hàng không chính xác.";
                return View("DangNhap");
            }

            var (hopLe, thongBao, nd) = await _dichVuHoiVien.XacThucDangNhapAsync(taiKhoanNhap, matKhau);
            if (!hopLe || nd == null)
            {
                ViewBag.LoiDangNhap = thongBao;
                return View("DangNhap");
            }

            string maVtChuan = (nd.MaVt ?? string.Empty).Trim();
            if (string.Equals(maVtChuan, "KHACH_TV", StringComparison.OrdinalIgnoreCase)
                || string.Equals(maVtChuan, "KHACH_HANG", StringComparison.OrdinalIgnoreCase)
                || !_vaiTroNhanSuHopLe.Contains(maVtChuan))
            {
                ViewBag.LoiDangNhap = "Tài khoản này không có quyền truy cập hệ thống bán hàng POS.";
                return View("DangNhap");
            }

            var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, nd.MaNd.ToString()),
                new(ClaimTypes.Name, nd.HoTen),
                new(ClaimTypes.Email, nd.Email),
                new(ClaimTypes.Role, maVtChuan),
                new("HangTV", nd.HangTv ?? "Đồng")
            };

            await HttpContext.SignInAsync(
                scheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, scheme)),
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                });

            if (laThietBiDiDong)
            {
                return Redirect("/Admin/BanHangPos/Mobile");
            }

            if (string.Equals(nd.MaVt, "ADMIN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(nd.MaVt, "QUAN_TRI", StringComparison.OrdinalIgnoreCase))
            {
                return Redirect("/Admin/Dashboard/Index");
            }

            return Redirect("/Admin/BanHangPos/Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DangXuatPos()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Redirect("/Admin/BanHangPos/DangNhap");
        }

        [HttpGet]
        public async Task<IActionResult> Mobile()
        {
            string tenThuNgan = LayHoTenNhanSuHienTai();
            string vaiTro = LayVaiTroNhanSuHienTai();
            int? maNd = LayMaNhanSuHienTai();

            var vm = await _dichVuPos.XayDungDuLieuManHinhPosAsync(tenThuNgan, vaiTro);
            var cauHinh = await _dichVuCaiDat.LayCauHinhCuaHangAsync();

            var dauNgay = DichVuCoSo.LayGioVietNamHienTai().Date;
            var cuoiNgay = dauNgay.AddDays(1);

            string maCodeNv = "NV-POS";
            string chucVu = LayTenVaiTroNgan(vaiTro);
            decimal doanhSoHomNay = 0m;
            int soDonHomNay = 0;

            if (maNd.HasValue)
            {
                var hoSo = await _db.HoSoNhanViens
                    .AsNoTracking()
                    .FirstOrDefaultAsync(h => h.MaNd == maNd.Value);
                if (hoSo != null)
                {
                    maCodeNv = hoSo.MaCodeNv;
                    chucVu = hoSo.ChucVu;
                }

                var donHomNay = await _db.DonHangs
                    .AsNoTracking()
                    .Where(d => d.MaNdLap == maNd.Value
                        && d.KenhBan == "POS_TAI_QUAY"
                        && d.TrangThaiDh != "DA_HUY"
                        && d.NgayDat >= dauNgay
                        && d.NgayDat < cuoiNgay)
                    .Select(d => d.TongThanhToanCuoi)
                    .ToListAsync();

                soDonHomNay = donHomNay.Count;
                doanhSoHomNay = donHomNay.Sum();
            }

            ViewBag.MaCuaHang = string.IsNullOrWhiteSpace(cauHinh.MaCuaHang) ? "NGUYETCAT" : cauHinh.MaCuaHang;
            ViewBag.MaCodeNv = maCodeNv;
            ViewBag.ChucVu = chucVu;
            ViewBag.VaiTroHienThi = LayTenVaiTroNgan(vaiTro);
            ViewBag.EmailNhanVien = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            ViewBag.DoanhSoHomNay = doanhSoHomNay;
            ViewBag.SoDonHomNay = soDonHomNay;

            return View("Mobile", vm);
        }

        [HttpGet]
        public async Task<IActionResult> DanhSachDonMobileJson(string? boLoc = "ALL")
        {
            string filter = (boLoc ?? "ALL").Trim().ToUpperInvariant();

            var query = _db.DonHangs
                .AsNoTracking()
                .Include(d => d.ChiTietDonHangs)
                .AsQueryable();

            if (filter == "POS")
            {
                query = query.Where(d => d.KenhBan == "POS_TAI_QUAY");
            }
            else if (filter == "CHO_XN")
            {
                query = query.Where(d => d.TrangThaiDh == "CHO_XAC_NHAN"
                    || d.TrangThaiTt == "CHO_XAC_NHAN_CK"
                    || d.TrangThaiDh == "CHO_LAY_HANG");
            }

            var danhSach = await query
                .OrderByDescending(d => d.NgayDat)
                .Take(40)
                .Select(d => new
                {
                    maDh = d.MaDh,
                    maTraCuu = d.MaTraCuuDh,
                    hoTenKhach = d.HoTenNguoiMua,
                    sdtKhach = d.SdtnguoiMua,
                    tongThanhToan = d.TongThanhToanCuoi,
                    kenhBan = d.KenhBan,
                    trangThaiDh = d.TrangThaiDh,
                    trangThaiTt = d.TrangThaiTt,
                    phuongThucTt = d.PhuongThucTt,
                    ngayDat = d.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    soMon = d.ChiTietDonHangs.Sum(c => c.SoLuong)
                })
                .ToListAsync();

            return Json(new { thanhCong = true, danhSach });
        }

        [HttpGet]
        public async Task<IActionResult> LichLamCuaToiJson()
        {
            int? maNd = LayMaNhanSuHienTai();
            if (!maNd.HasValue)
            {
                return Json(new { thanhCong = true, coHoSo = false, danhSach = Array.Empty<object>() });
            }

            var hoSo = await _db.HoSoNhanViens
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.MaNd == maNd.Value);

            var homNay = DateOnly.FromDateTime(DichVuCoSo.LayGioVietNamHienTai());
            int lechThu = ((int)homNay.DayOfWeek + 6) % 7; // Monday = 0
            var dauTuan = homNay.AddDays(-lechThu);
            var cuoiTuan = dauTuan.AddDays(6);

            if (hoSo == null)
            {
                return Json(new
                {
                    thanhCong = true,
                    coHoSo = false,
                    maCodeNv = "",
                    hoTen = LayHoTenNhanSuHienTai(),
                    tuNgay = dauTuan.ToString("dd/MM/yyyy"),
                    denNgay = cuoiTuan.ToString("dd/MM/yyyy"),
                    danhSach = Array.Empty<object>()
                });
            }

            var rawShifts = await _db.LichLamViecs
                .AsNoTracking()
                .Include(l => l.MaCaNavigation)
                .Where(l => l.MaNv == hoSo.MaNv && l.NgayLam >= dauTuan && l.NgayLam <= cuoiTuan)
                .OrderBy(l => l.NgayLam)
                .ThenBy(l => l.MaCaNavigation.GioBatDau)
                .ToListAsync();

            var danhSach = rawShifts.Select(l => new
            {
                maLich = l.MaLich,
                ngayLam = l.NgayLam.ToString("yyyy-MM-dd"),
                ngayHienThi = l.NgayLam.ToString("dd/MM"),
                thuHienThi = LayThuTiengViet(l.NgayLam.DayOfWeek),
                laHomNay = l.NgayLam == homNay,
                tenCa = l.MaCaNavigation.TenCa,
                gioBatDau = l.MaCaNavigation.GioBatDau.ToString("HH:mm"),
                gioKetThuc = l.MaCaNavigation.GioKetThuc.ToString("HH:mm"),
                soGioCong = l.MaCaNavigation.SoGioCong,
                mauHienThi = l.MaCaNavigation.MauHienThi,
                ghiChu = l.GhiChu ?? string.Empty
            }).ToList();

            return Json(new
            {
                thanhCong = true,
                coHoSo = true,
                maCodeNv = hoSo.MaCodeNv,
                hoTen = LayHoTenNhanSuHienTai(),
                tuNgay = dauTuan.ToString("dd/MM/yyyy"),
                denNgay = cuoiTuan.ToString("dd/MM/yyyy"),
                danhSach
            });
        }

        public class PosCheckoutDayDuRequest : PosCheckoutRequest
        {
            public bool DungDiemTichLuy { get; set; }
            public string? IdempotencyKey { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> TraCuuHoiVienPos(string? sdt)
        {
            var ketQua = await _dichVuPos.TraCuuHoiVienPosAsync(sdt);
            return Json(ketQua);
        }

        [HttpGet]
        public async Task<IActionResult> TimKhachHangPos(string? tuKhoa)
        {
            var ketQua = await _dichVuPos.TimKhachHangPosAsync(tuKhoa);
            return Json(ketQua);
        }

        [HttpPost]
        public async Task<IActionResult> ThemKhachHangNhanhPos(string hoTen, string sdt, string? email)
        {
            var ketQua = await _dichVuPos.ThemKhachHangNhanhPosAsync(hoTen, sdt, email);
            return Json(ketQua);
        }

        [HttpPost]
        public async Task<IActionResult> ThanhToanTaiQuay([FromBody] PosCheckoutDayDuRequest? req, [FromQuery] bool dungDiemTichLuy = false)
        {
            bool suDungDiem = (req?.DungDiemTichLuy ?? false) || dungDiemTichLuy;
            int? maNdLap = LayMaNhanSuHienTai();
            string tenNhanVien = LayHoTenNhanSuHienTai();
            string? idemKey = req?.IdempotencyKey?.Trim();

            if (!string.IsNullOrWhiteSpace(idemKey))
            {
                string cacheKey = $"pos_idem_{maNdLap ?? 0}_{idemKey}";
                var sem = _idemLocks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
                await sem.WaitAsync();
                try
                {
                    if (_memoryCache.TryGetValue(cacheKey, out object? cachedResponse) && cachedResponse != null)
                    {
                        return Json(cachedResponse);
                    }

                    var ketQua = await _dichVuPos.ThanhToanTaiQuayAsync(req, suDungDiem, maNdLap);
                    if (ThuKiemTraThanhCong(ketQua, out string maTraCuu, out decimal tongThanhToan, out var maBanhIds))
                    {
                        _memoryCache.Set(cacheKey, ketQua, new MemoryCacheEntryOptions
                        {
                            SlidingExpiration = TimeSpan.FromMinutes(5)
                        });
                        await PhatSongDonPosMoiAsync(maTraCuu, tongThanhToan, tenNhanVien);
                        await PhatSongCapNhatTonKhoAsync(maBanhIds);
                    }
                    else if (ThuLayTonKhoCapNhatTuLoi(ketQua, out var updatesTuLoi))
                    {
                        await PhatSongDanhSachTonKhoAsync(updatesTuLoi);
                    }
                    return Json(ketQua);
                }
                finally
                {
                    sem.Release();
                }
            }

            var result = await _dichVuPos.ThanhToanTaiQuayAsync(req, suDungDiem, maNdLap);
            if (ThuKiemTraThanhCong(result, out string maDonMoi, out decimal tongMoi, out var maBanhMoiIds))
            {
                await PhatSongDonPosMoiAsync(maDonMoi, tongMoi, tenNhanVien);
                await PhatSongCapNhatTonKhoAsync(maBanhMoiIds);
            }
            else if (ThuLayTonKhoCapNhatTuLoi(result, out var updatesMoiTuLoi))
            {
                await PhatSongDanhSachTonKhoAsync(updatesMoiTuLoi);
            }
            return Json(result);
        }

        [HttpPost]
        [Authorize(Policy = "ChinhSachQuanTriHeThong")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KichHoatXaKhoNhanh(int maLo, int mucGiam = 30)
        {
            var ketQua = await _dichVuKhoFefo.KichHoatXaKhoNhanhAsync(maLo, mucGiam);
            return Json(ketQua);
        }

        private static bool ThuKiemTraThanhCong(
            object? ketQua,
            out string maTraCuu,
            out decimal tongThanhToan,
            out List<int> danhSachMaBanhAnhHuong)
        {
            maTraCuu = string.Empty;
            tongThanhToan = 0m;
            danhSachMaBanhAnhHuong = new List<int>();
            if (ketQua == null) return false;
            try
            {
                var elem = JsonSerializer.SerializeToElement(ketQua);
                if (!elem.TryGetProperty("thanhCong", out var tcProp) || !tcProp.GetBoolean())
                {
                    return false;
                }
                if (elem.TryGetProperty("maDon", out var maProp))
                {
                    maTraCuu = maProp.GetString() ?? string.Empty;
                }
                if (elem.TryGetProperty("tongThanhToan", out var tongProp) && tongProp.TryGetDecimal(out var val))
                {
                    tongThanhToan = val;
                }
                if (elem.TryGetProperty("danhSachMaBanhAnhHuong", out var dsProp) && dsProp.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in dsProp.EnumerateArray())
                    {
                        if (item.TryGetInt32(out int id))
                        {
                            danhSachMaBanhAnhHuong.Add(id);
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool ThuLayTonKhoCapNhatTuLoi(object? ketQua, out List<object> updates)
        {
            updates = new List<object>();
            if (ketQua == null) return false;
            try
            {
                var elem = JsonSerializer.SerializeToElement(ketQua);
                if (!elem.TryGetProperty("loiTonKho", out var loiProp) || !loiProp.GetBoolean())
                {
                    return false;
                }
                if (!elem.TryGetProperty("tonKhoCapNhat", out var arrProp) || arrProp.ValueKind != JsonValueKind.Array)
                {
                    return false;
                }
                foreach (var item in arrProp.EnumerateArray())
                {
                    if (item.TryGetProperty("maBanh", out var idProp) && idProp.TryGetInt32(out int maBanh)
                        && item.TryGetProperty("tonKhoMoi", out var tonProp) && tonProp.TryGetInt32(out int tonKhoMoi))
                    {
                        updates.Add(new { maBanh, tonKhoMoi });
                    }
                }
                return updates.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        private async Task PhatSongCapNhatTonKhoAsync(IEnumerable<int> maBanhIds)
        {
            var ids = maBanhIds.Where(id => id > 0).Distinct().ToList();
            if (ids.Count == 0) return;

            try
            {
                var homNayVn = DichVuCoSo.LayNgayVietNamHienTai();
                var dsBanh = await _db.SanPhamBanhs
                    .AsNoTracking()
                    .Include(b => b.LoSanXuatBanhs)
                    .Where(b => ids.Contains(b.MaBanh))
                    .ToListAsync();
                var updates = dsBanh
                    .Select(b => new { maBanh = b.MaBanh, tonKhoMoi = b.TinhTonKhaDung(homNayVn) })
                    .ToList();

                if (updates.Count > 0)
                {
                    await _hubContext.Clients.All.SendAsync("CapNhatTonKhoRealtime", updates);
                }
            }
            catch
            {
                // Không làm gián đoạn phản hồi thanh toán nếu SignalR gặp sự cố
            }
        }

        private async Task PhatSongDanhSachTonKhoAsync(List<object> updates)
        {
            if (updates.Count == 0) return;
            try
            {
                await _hubContext.Clients.All.SendAsync("CapNhatTonKhoRealtime", updates);
            }
            catch
            {
                // Không làm gián đoạn phản hồi thanh toán nếu SignalR gặp sự cố
            }
        }

        private async Task PhatSongDonPosMoiAsync(string maTraCuu, decimal tongThanhToan, string tenNhanVien)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("CoDonHangPosMoi", new
                {
                    maTraCuu,
                    tongThanhToan,
                    tenNhanVien,
                    kenhBan = "POS_TAI_QUAY",
                    thoiGian = DichVuCoSo.LayGioVietNamHienTai().ToString("HH:mm")
                });
            }
            catch
            {
                // Không làm gián đoạn phản hồi thanh toán nếu SignalR gặp sự cố
            }
        }

        private static string LayTenVaiTroNgan(string? maVt)
        {
            return (maVt ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "ADMIN" or "QUAN_TRI" => "Quản trị viên",
                "THU_NGAN" => "Thu ngân",
                "NV_BAN_HANG" => "Nhân viên bán hàng",
                "NHAN_VIEN" => "Nhân viên",
                "GIAO_HANG" => "Giao hàng",
                _ => "Nhân sự POS"
            };
        }

        private static string LayThuTiengViet(DayOfWeek dow) => dow switch
        {
            DayOfWeek.Monday => "Thứ 2",
            DayOfWeek.Tuesday => "Thứ 3",
            DayOfWeek.Wednesday => "Thứ 4",
            DayOfWeek.Thursday => "Thứ 5",
            DayOfWeek.Friday => "Thứ 6",
            DayOfWeek.Saturday => "Thứ 7",
            DayOfWeek.Sunday => "Chủ nhật",
            _ => ""
        };
    }
}
