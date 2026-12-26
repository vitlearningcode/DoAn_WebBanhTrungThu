using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Models.Entities;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.QuanTri
{
    /// <summary>
    /// Dịch vụ chuyên trách Thống kê KPI Dashboard Quản trị, Khôi phục dữ liệu gốc và Báo cáo Sổ quỹ Thu/Chi &amp; Cấu hình VietQR.
    /// Kế thừa từ DichVuCoSo.
    /// </summary>
    public class DichVuThongKeVaSoQuy : DichVuCoSo, IDichVuThongKeVaSoQuy
    {
        private readonly IDichVuCauHinhHeThong _kiotMeta;

        public DichVuThongKeVaSoQuy(CSDLBanhTrungThuContext db, IDichVuCauHinhHeThong kiotMeta) : base(db)
        {
            _kiotMeta = kiotMeta;
        }

        // =================================================================================
        // 1. THỐNG KÊ KPI & BIỂU ĐỒ DOANH THU DASHBOARD QUẢN TRỊ
        // =================================================================================
        public async Task<AdminDashboardViewModel> XayDungDashboardAsync()
        {
            DateTime bayGio = LayThoiGianHeThong();
            DateTime homNayDate = bayGio.Date;
            DateOnly homNay = LayNgayHienTai();
            DateOnly mocCanDate = homNay.AddDays(10);

            var danhSachDon = await _db.DonHangs
                .AsNoTracking()
                .Include(d => d.DotGiaoHangDaDiems)
                .Include(d => d.ChiTietDonHangs)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            var donHopLe = danhSachDon.Where(d => d.TrangThaiDh != "DA_HUY").ToList();
            decimal tongDoanhThu = donHopLe.Sum(d => d.TongThanhToanCuoi);

            decimal doanhThuHomNay = donHopLe
                .Where(d => d.NgayDat.Date == homNayDate)
                .Sum(d => d.TongThanhToanCuoi);
            int soDonHomNay = donHopLe.Count(d => d.NgayDat.Date == homNayDate);
            int soDonHuyHomNay = danhSachDon.Count(d => d.NgayDat.Date == homNayDate && d.TrangThaiDh == "DA_HUY");

            int tongSoDon = danhSachDon.Count;
            int soDonMember = danhSachDon.Count(d => d.MaNd.HasValue);
            int soDonGuest = danhSachDon.Count(d => !d.MaNd.HasValue);
            int soDonB2B = danhSachDon.Count(d => d.LaDonDoanhNghiepB2b);

            int tongHopTuChon = await _db.HopQuaTuChons.CountAsync();
            int tongLuotMoThiep = await _db.DotGiaoHangDaDiems.SumAsync(d => (int?)d.SoLanMoThiep) ?? 0;

            var loCanDate = await _db.LoSanXuatBanhs
                .AsNoTracking()
                .Include(l => l.MaBanhNavigation)
                .Where(l => l.SlconLai > 0
                    && l.TrangThaiLo != "DA_HUY"
                    && l.TrangThaiLo != "HET_HAN")
                .OrderBy(l => l.HanSuDung)
                .ToListAsync();

            var voHopTonKho = await _db.MauVoHops
                .AsNoTracking()
                .OrderBy(v => v.SltonKhoVo)
                .ToListAsync();

            int soLoSapHetHan = loCanDate.Count(l =>
                l.HanSuDung <= mocCanDate
                || l.PhanTramGiamCanDate > 0
                || string.Equals(l.TrangThaiLo, "XA_CAN_DATE", StringComparison.OrdinalIgnoreCase));
            int soBanhTonThap = await _db.SanPhamBanhs.CountAsync(b => b.TongTonKho < 40);
            int soVoHopSapHet = voHopTonKho.Count(v => v.SltonKhoVo <= 20);
            int tongTonVoHop = voHopTonKho.Sum(v => v.SltonKhoVo);
            int soMauVoHop = voHopTonKho.Count;

            string phamViMacDinh = donHopLe.Any(d => d.NgayDat.Year == homNayDate.Year && d.NgayDat.Month == homNayDate.Month)
                ? "THANG_NAY"
                : "TAT_CA";

            var duLieuBieuDoMacDinh = await LayDuLieuBieuDoAsync(phamViMacDinh, "NGAY", "DOANH_THU");

            // Giữ TopBanhBanChay để tương thích ngược (top 5)
            var dsChiTiet = duLieuBieuDoMacDinh.TopHangBanChay.Take(5).ToList();

            // Tổng hợp Hoạt động gần đây (Đơn hàng mới, Phiếu Thu/Chi, Phiên Guest đã gộp giỏ, Thiệp QR đã mở)
            var hoatDongCoThoiGian = new List<(DateTime MocThoiGian, HoatDongGanDayItem Item)>();

            foreach (var dh in danhSachDon.Take(5))
            {
                bool biHuy = dh.TrangThaiDh == "DA_HUY";
                hoatDongCoThoiGian.Add((dh.NgayDat, new HoatDongGanDayItem
                {
                    BieuTuong = biHuy ? "bi-arrow-return-left" : "bi-receipt",
                    MauSac = biHuy ? "danger" : "primary",
                    TieuDe = $"{dh.HoTenNguoiMua} {(biHuy ? "đã hủy đơn" : "vừa đặt đơn")} #{dh.MaTraCuuDh}",
                    MoTaChiTiet = $"Giá trị: {dh.TongThanhToanCuoi:N0} đ • {(dh.MaNd.HasValue ? "Hội viên" : "Khách lẻ")}",
                    ThoiGian = dh.NgayDat.ToString("dd/MM/yyyy HH:mm")
                }));
            }

            var phieuThuChis = await _db.PhieuThuChis
                .AsNoTracking()
                .OrderByDescending(p => p.NgayLap)
                .Take(3)
                .ToListAsync();

            foreach (var pt in phieuThuChis)
            {
                bool laChi = string.Equals(pt.LoaiPhieu, "CHI", StringComparison.OrdinalIgnoreCase);
                hoatDongCoThoiGian.Add((pt.NgayLap, new HoatDongGanDayItem
                {
                    BieuTuong = "bi-cash-coin",
                    MauSac = laChi ? "warning" : "success",
                    TieuDe = $"{(laChi ? "Phiếu chi" : "Phiếu thu")} {pt.MaPhieuHienThi ?? $"#{pt.MaPhieu}"}",
                    MoTaChiTiet = $"{pt.HangMuc} • {pt.SoTien:N0} đ ({pt.NguoiNopNhan ?? "Nội bộ"})",
                    ThoiGian = pt.NgayLap.ToString("dd/MM/yyyy HH:mm")
                }));
            }

            var phienDaGop = await _db.PhienKhachVangLais
                .AsNoTracking()
                .Include(p => p.MaNdDaGopNavigation)
                .Where(p => p.DaGopGioHang)
                .OrderByDescending(p => p.NgayTao)
                .Take(3)
                .ToListAsync();

            foreach (var p in phienDaGop)
            {
                hoatDongCoThoiGian.Add((p.NgayTao, new HoatDongGanDayItem
                {
                    BieuTuong = "bi-arrow-repeat",
                    MauSac = "success",
                    TieuDe = $"Hợp nhất giỏ hàng Guest ({p.MaPhienKvl})",
                    MoTaChiTiet = $"Đã gộp vào tài khoản Member: {p.MaNdDaGopNavigation?.HoTen ?? $"#{p.MaNdDaGop}"}",
                    ThoiGian = p.NgayTao.ToString("dd/MM/yyyy HH:mm")
                }));
            }

            var thiepDaMo = await _db.DotGiaoHangDaDiems
                .AsNoTracking()
                .Include(d => d.MaDhNavigation)
                .Where(d => d.SoLanMoThiep > 0)
                .OrderByDescending(d => d.SoLanMoThiep)
                .Take(3)
                .ToListAsync();

            foreach (var t in thiepDaMo)
            {
                hoatDongCoThoiGian.Add((t.MaDhNavigation?.NgayDat ?? bayGio.AddDays(-30), new HoatDongGanDayItem
                {
                    BieuTuong = "bi-gift",
                    MauSac = "warning",
                    TieuDe = $"Người nhận {t.TenNguoiNhan} đã mở Thiệp QR 3D",
                    MoTaChiTiet = $"Token: {t.MaTokenThiepQr} • Đã mở xem {t.SoLanMoThiep} lần (Đơn #{t.MaDhNavigation?.MaTraCuuDh})",
                    ThoiGian = $"Hẹn giao {t.NgayHenGiao:dd/MM/yyyy}"
                }));
            }

            var hoatDongs = hoatDongCoThoiGian
                .OrderByDescending(x => x.MocThoiGian)
                .Select(x => x.Item)
                .ToList();

            return new AdminDashboardViewModel
            {
                TongDoanhThuThucTe = tongDoanhThu,
                TongSoDonHang = tongSoDon,
                SoDonMember = soDonMember,
                SoDonGuest = soDonGuest,
                SoDonB2B = soDonB2B,
                TongSoHopTuChonDaTao = tongHopTuChon,
                TongLuotMoThiepQr3D = tongLuotMoThiep,
                SoLoSapHetHan = soLoSapHetHan,
                SoBanhTonKhoThap = soBanhTonThap,
                DoanhThuHomNay = doanhThuHomNay,
                SoDonHomNay = soDonHomNay,
                SoDonHuyHomNay = soDonHuyHomNay,
                SoVoHopSapHet = soVoHopSapHet,
                TongTonVoHop = tongTonVoHop,
                SoMauVoHop = soMauVoHop,
                PhamViMacDinh = phamViMacDinh,
                DuLieuBieuDoMacDinh = duLieuBieuDoMacDinh,
                TopBanhBanChay = dsChiTiet,
                DanhSachHoatDong = hoatDongs,
                DanhSachLoCanDate = loCanDate,
                DanhSachVoHopTonKho = voHopTonKho,
                DanhSachDonHangMoiNhat = danhSachDon.Take(6).ToList(),
                CauHinhQr = _kiotMeta.LayCauHinhQr()
            };
        }

        public async Task<DashboardBieuDoResponse> LayDuLieuBieuDoAsync(
            string? phamVi,
            string? kieuDoanhThu,
            string? kieuTopHang)
        {
            string pv = (phamVi ?? "TAT_CA").Trim().ToUpperInvariant() switch
            {
                "HOM_NAY" => "HOM_NAY",
                "7_NGAY" => "7_NGAY",
                "THANG_NAY" => "THANG_NAY",
                "THANG_TRUOC" => "THANG_TRUOC",
                _ => "TAT_CA"
            };

            string kdt = (kieuDoanhThu ?? "NGAY").Trim().ToUpperInvariant() switch
            {
                "GIO" => "GIO",
                "THU" => "THU",
                _ => "NGAY"
            };

            string kth = (kieuTopHang ?? "DOANH_THU").Trim().ToUpperInvariant() switch
            {
                "SO_LUONG" => "SO_LUONG",
                _ => "DOANH_THU"
            };

            DateTime today = LayThoiGianHeThong().Date;
            IQueryable<DonHang> query = _db.DonHangs
                .AsNoTracking()
                .Include(d => d.ChiTietDonHangs)
                .Include(d => d.MaNdNavigation)
                .Include(d => d.MaNdLapNavigation)
                    .ThenInclude(u => u!.HoSoNhanVien)
                .Where(d => d.TrangThaiDh != "DA_HUY");

            switch (pv)
            {
                case "HOM_NAY":
                    query = query.Where(d => d.NgayDat >= today && d.NgayDat < today.AddDays(1));
                    break;
                case "7_NGAY":
                    var batDau7 = today.AddDays(-6);
                    query = query.Where(d => d.NgayDat >= batDau7 && d.NgayDat < today.AddDays(1));
                    break;
                case "THANG_NAY":
                    var dauThangNay = new DateTime(today.Year, today.Month, 1);
                    var dauThangSau = dauThangNay.AddMonths(1);
                    query = query.Where(d => d.NgayDat >= dauThangNay && d.NgayDat < dauThangSau);
                    break;
                case "THANG_TRUOC":
                    var dauThangTruoc = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
                    var cuoiThangTruoc = dauThangTruoc.AddMonths(1);
                    query = query.Where(d => d.NgayDat >= dauThangTruoc && d.NgayDat < cuoiThangTruoc);
                    break;
            }

            var orders = await query.ToListAsync();

            var nhanDoanhThu = new List<string>();
            var giaTriDoanhThu = new List<decimal>();

            if (kdt == "GIO")
            {
                var theoGio = orders
                    .GroupBy(d => d.NgayDat.Hour)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.TongThanhToanCuoi));
                for (int h = 0; h < 24; h++)
                {
                    nhanDoanhThu.Add($"{h}h");
                    giaTriDoanhThu.Add(theoGio.TryGetValue(h, out var val) ? val : 0m);
                }
            }
            else if (kdt == "THU")
            {
                string[] nhanThu = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };
                var tongThu = new decimal[7];
                foreach (var d in orders)
                {
                    int idx = d.NgayDat.DayOfWeek switch
                    {
                        DayOfWeek.Monday => 0,
                        DayOfWeek.Tuesday => 1,
                        DayOfWeek.Wednesday => 2,
                        DayOfWeek.Thursday => 3,
                        DayOfWeek.Friday => 4,
                        DayOfWeek.Saturday => 5,
                        _ => 6
                    };
                    tongThu[idx] += d.TongThanhToanCuoi;
                }
                nhanDoanhThu.AddRange(nhanThu);
                giaTriDoanhThu.AddRange(tongThu);
            }
            else
            {
                if (pv == "7_NGAY")
                {
                    var theoNgay = orders
                        .GroupBy(d => d.NgayDat.Date)
                        .ToDictionary(g => g.Key, g => g.Sum(x => x.TongThanhToanCuoi));
                    for (int i = 6; i >= 0; i--)
                    {
                        var ngay = today.AddDays(-i);
                        nhanDoanhThu.Add(ngay.ToString("dd/MM"));
                        giaTriDoanhThu.Add(theoNgay.TryGetValue(ngay, out var val) ? val : 0m);
                    }
                }
                else if (pv == "HOM_NAY")
                {
                    nhanDoanhThu.Add(today.ToString("dd/MM"));
                    giaTriDoanhThu.Add(orders.Sum(d => d.TongThanhToanCuoi));
                }
                else
                {
                    var nhomNgay = orders
                        .GroupBy(d => d.NgayDat.Date)
                        .OrderBy(g => g.Key)
                        .ToList();
                    foreach (var g in nhomNgay)
                    {
                        nhanDoanhThu.Add(g.Key.ToString("dd/MM"));
                        giaTriDoanhThu.Add(g.Sum(x => x.TongThanhToanCuoi));
                    }
                }
            }

            // Top 10 hàng bán chạy
            var nhomHang = orders
                .SelectMany(d => d.ChiTietDonHangs)
                .GroupBy(c => c.TenSanPhamLuuCung)
                .Select(g => new TopBanhBanChayItem
                {
                    TenBanh = g.Key,
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.ThanhTien)
                });

            var topHang = (kth == "SO_LUONG"
                    ? nhomHang.OrderByDescending(x => x.SoLuongBan).ThenByDescending(x => x.DoanhThu)
                    : nhomHang.OrderByDescending(x => x.DoanhThu).ThenByDescending(x => x.SoLuongBan))
                .Take(10)
                .ToList();

            decimal maxHang = topHang.Any()
                ? Math.Max(1m, kth == "SO_LUONG" ? topHang.Max(x => x.SoLuongBan) : topHang.Max(x => x.DoanhThu))
                : 1m;
            foreach (var item in topHang)
            {
                decimal val = kth == "SO_LUONG" ? item.SoLuongBan : item.DoanhThu;
                item.PhanTram = (int)Math.Round((val / maxHang) * 100m);
            }

            // Top 10 khách mua nhiều nhất
            var topKhach = orders
                .GroupBy(d => d.MaNd.HasValue
                    ? $"ND_{d.MaNd.Value}"
                    : $"GUEST_{(string.IsNullOrWhiteSpace(d.SdtnguoiMua) ? d.HoTenNguoiMua : d.SdtnguoiMua).Trim()}")
                .Select(g =>
                {
                    var mau = g.First();
                    return new TopKhachHangItem
                    {
                        TenKhachHang = mau.MaNdNavigation?.HoTen ?? mau.HoTenNguoiMua,
                        Sdt = mau.MaNdNavigation?.Sdt ?? mau.SdtnguoiMua,
                        SoDonHang = g.Count(),
                        TongChiTieu = g.Sum(x => x.TongThanhToanCuoi),
                        LaHoiVien = g.Any(x => x.MaNd.HasValue)
                    };
                })
                .OrderByDescending(x => x.TongChiTieu)
                .ThenByDescending(x => x.SoDonHang)
                .Take(10)
                .ToList();

            // Doanh thu theo nhân viên
            var doanhThuNv = orders
                .Where(d => d.MaNdLap.HasValue)
                .GroupBy(d => d.MaNdLap!.Value)
                .Select(g =>
                {
                    var nvUser = g.First().MaNdLapNavigation;
                    var hoSo = nvUser?.HoSoNhanVien;
                    return new DoanhThuNhanVienItem
                    {
                        MaNd = g.Key,
                        MaCodeNv = !string.IsNullOrWhiteSpace(hoSo?.MaCodeNv) ? hoSo.MaCodeNv : $"NV{g.Key:D3}",
                        HoTen = !string.IsNullOrWhiteSpace(nvUser?.HoTen) ? nvUser.HoTen : $"Nhân viên #{g.Key}",
                        ChucVu = !string.IsNullOrWhiteSpace(hoSo?.ChucVu) ? hoSo.ChucVu : "Nhân viên bán hàng",
                        SoDonHang = g.Count(),
                        DoanhThu = g.Sum(x => x.TongThanhToanCuoi)
                    };
                })
                .OrderByDescending(x => x.DoanhThu)
                .ToList();

            return new DashboardBieuDoResponse
            {
                PhamVi = pv,
                KieuDoanhThu = kdt,
                KieuTopHang = kth,
                TongDoanhThuKy = orders.Sum(d => d.TongThanhToanCuoi),
                SoDonKy = orders.Count,
                NhanDoanhThu = nhanDoanhThu,
                GiaTriDoanhThu = giaTriDoanhThu,
                TopHangBanChay = topHang,
                TopKhachHang = topKhach,
                DoanhThuNhanVien = doanhThuNv
            };
        }

        public async Task<string> KhoiPhucDuLieuGocAsync()
        {
            try
            {
                await _db.Database.ExecuteSqlRawAsync("EXEC sp_KhoiPhucDuLieuGoc");
                return "Đã thực thi EXEC sp_KhoiPhucDuLieuGoc thành công! Toàn bộ 25 bảng CSDL đã được khôi phục về trạng thái chuẩn ban đầu.";
            }
            catch (Exception ex)
            {
                return $"Thông báo khi chạy sp_KhoiPhucDuLieuGoc: {ex.Message}";
            }
        }

        // =================================================================================
        // 2. SỔ QUỸ THU CHI (SQL-FIRST TRỰC TIẾP TRÊN dbo.PhieuThuChi) & CẤU HÌNH VIETQR / MOMO
        // =================================================================================
        public async Task<(SoQuyAdminViewModel ViewModel, string LocPhuongThucHienTai)> XayDungSoQuyAsync(
            string? locPhuongThuc,
            string? locLoaiPhieu = null,
            string? tuKhoa = null)
        {
            var dsPhieuDb = await _context.PhieuThuChis
                .AsNoTracking()
                .OrderByDescending(p => p.NgayLap)
                .ThenByDescending(p => p.MaPhieu)
                .ToListAsync();

            var dsMaPhieuChiBangLuong = (await _context.BangLuongs
                .AsNoTracking()
                .Where(b => b.MaPhieuChi.HasValue)
                .Select(b => b.MaPhieuChi!.Value)
                .ToListAsync())
                .ToHashSet();

            var dsMaPhieuChiVoHop = (await _context.PhieuKhoVoHops
                .AsNoTracking()
                .Where(v => v.MaPhieuChi.HasValue)
                .Select(v => v.MaPhieuChi!.Value)
                .ToListAsync())
                .ToHashSet();

            var dsMaDhLienKet = dsPhieuDb
                .Where(p => p.MaDonHangLienKet.HasValue)
                .Select(p => p.MaDonHangLienKet!.Value)
                .Distinct()
                .ToList();

            var mapDonHang = new Dictionary<int, (string MaTraCuuDh, string? Sdt, string HoTen)>();
            if (dsMaDhLienKet.Count > 0)
            {
                var dsDh = await _context.DonHangs
                    .AsNoTracking()
                    .Where(d => dsMaDhLienKet.Contains(d.MaDh))
                    .Select(d => new { d.MaDh, d.MaTraCuuDh, d.SdtnguoiMua, d.HoTenNguoiMua })
                    .ToListAsync();

                foreach (var dh in dsDh)
                {
                    mapDonHang[dh.MaDh] = (dh.MaTraCuuDh, dh.SdtnguoiMua, dh.HoTenNguoiMua);
                }
            }

            var tatCaPhieu = dsPhieuDb.Select(p =>
            {
                string loai = string.Equals(p.LoaiPhieu?.Trim(), "CHI", StringComparison.OrdinalIgnoreCase) ? "CHI" : "THU";
                string maPhieu = !string.IsNullOrWhiteSpace(p.MaPhieuHienThi)
                    ? p.MaPhieuHienThi.Trim()
                    : $"{(loai == "CHI" ? "PCH" : "PTH")}-{p.MaPhieu:D6}";
                string phuongThuc = string.IsNullOrWhiteSpace(p.PhuongThuc)
                    ? "TIEN_MAT"
                    : p.PhuongThuc.Trim().ToUpperInvariant();

                string? maTraCuuDh = null;
                string? sdtDoiTuong = null;
                string doiTuong = string.IsNullOrWhiteSpace(p.NguoiNopNhan)
                    ? "Khách Hàng Nguyệt Cát"
                    : p.NguoiNopNhan.Trim();

                if (p.MaDonHangLienKet.HasValue && mapDonHang.TryGetValue(p.MaDonHangLienKet.Value, out var dhInfo))
                {
                    maTraCuuDh = dhInfo.MaTraCuuDh;
                    sdtDoiTuong = dhInfo.Sdt;
                    if (string.IsNullOrWhiteSpace(p.NguoiNopNhan))
                    {
                        doiTuong = dhInfo.HoTen;
                    }
                }

                string? lyDoKhoa = null;
                if (p.MaDonHangLienKet.HasValue)
                {
                    lyDoKhoa = "Chứng từ liên kết Đơn hàng";
                }
                else if (p.MaPhieuNhapLienKet.HasValue)
                {
                    lyDoKhoa = "Chứng từ liên kết Phiếu nhập kho";
                }
                else if (dsMaPhieuChiBangLuong.Contains(p.MaPhieu))
                {
                    lyDoKhoa = "Chứng từ liên kết Bảng lương đã chi";
                }
                else if (dsMaPhieuChiVoHop.Contains(p.MaPhieu))
                {
                    lyDoKhoa = "Chứng từ liên kết Phiếu kho vỏ hộp";
                }

                return new PhieuThuChiSoQuyItem
                {
                    MaPhieuId = p.MaPhieu,
                    MaPhieu = maPhieu,
                    LoaiPhieu = loai,
                    HangMuc = string.IsNullOrWhiteSpace(p.HangMuc)
                        ? (loai == "CHI" ? "Chi khác" : "Thu tiền bán hàng")
                        : p.HangMuc.Trim(),
                    SoTien = p.SoTien,
                    PhuongThuc = phuongThuc,
                    DoiTuong = doiTuong,
                    SdtDoiTuong = sdtDoiTuong,
                    MaDh = p.MaDonHangLienKet,
                    MaTraCuuDh = maTraCuuDh,
                    MaPn = p.MaPhieuNhapLienKet,
                    GhiChu = p.GhiChu,
                    NgayLap = p.NgayLap,
                    LaChungTuLienKet = lyDoKhoa != null,
                    LyDoKhoaBatBien = lyDoKhoa
                };
            }).ToList();

            decimal tongThu = tatCaPhieu.Where(p => p.LoaiPhieu == "THU").Sum(p => p.SoTien);
            decimal tongChi = tatCaPhieu.Where(p => p.LoaiPhieu == "CHI").Sum(p => p.SoTien);
            int soPhieuThu = tatCaPhieu.Count(p => p.LoaiPhieu == "THU");
            int soPhieuChi = tatCaPhieu.Count(p => p.LoaiPhieu == "CHI");

            int soPhieuTienMat = tatCaPhieu.Count(p => LayNhomPhuongThuc(p.PhuongThuc) == "TIEN_MAT");
            int soPhieuChuyenKhoan = tatCaPhieu.Count(p => LayNhomPhuongThuc(p.PhuongThuc) == "CHUYEN_KHOAN");
            int soPhieuViDienTu = tatCaPhieu.Count(p => LayNhomPhuongThuc(p.PhuongThuc) == "VI_DIEN_TU");
            int soPhieuTheNganHang = tatCaPhieu.Count(p => LayNhomPhuongThuc(p.PhuongThuc) == "THE_NGAN_HANG");

            string locLoaiChuan = string.IsNullOrWhiteSpace(locLoaiPhieu)
                ? "ALL"
                : locLoaiPhieu.Trim().ToUpperInvariant();
            if (locLoaiChuan != "THU" && locLoaiChuan != "CHI")
            {
                locLoaiChuan = "ALL";
            }

            string locPtChuan = string.IsNullOrWhiteSpace(locPhuongThuc)
                ? "ALL"
                : locPhuongThuc.Trim().ToUpperInvariant();
            string tuKhoaChuan = string.IsNullOrWhiteSpace(tuKhoa) ? string.Empty : tuKhoa.Trim();

            bool daLocServer = locLoaiChuan != "ALL"
                || locPtChuan != "ALL"
                || !string.IsNullOrEmpty(tuKhoaChuan);

            IEnumerable<PhieuThuChiSoQuyItem> truyVanLoc = tatCaPhieu;

            if (locLoaiChuan != "ALL")
            {
                truyVanLoc = truyVanLoc.Where(p => p.LoaiPhieu == locLoaiChuan);
            }

            if (locPtChuan != "ALL")
            {
                truyVanLoc = truyVanLoc.Where(p =>
                    p.PhuongThuc == locPtChuan || LayNhomPhuongThuc(p.PhuongThuc) == locPtChuan);
            }

            if (!string.IsNullOrEmpty(tuKhoaChuan))
            {
                truyVanLoc = truyVanLoc.Where(p =>
                    p.MaPhieu.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(p.MaTraCuuDh) && p.MaTraCuuDh.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase))
                    || p.HangMuc.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase)
                    || p.DoiTuong.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(p.SdtDoiTuong) && p.SdtDoiTuong.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase))
                    || (!string.IsNullOrEmpty(p.GhiChu) && p.GhiChu.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase))
                    || p.PhuongThuc.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase)
                    || p.LoaiPhieu.Contains(tuKhoaChuan, StringComparison.OrdinalIgnoreCase));
            }

            var vm = new SoQuyAdminViewModel
            {
                QuyDauKy = 25000000m,
                TongThuTrongKy = tongThu,
                TongChiTrongKy = tongChi,
                TongSoPhieu = tatCaPhieu.Count,
                SoPhieuThu = soPhieuThu,
                SoPhieuChi = soPhieuChi,
                SoPhieuTienMat = soPhieuTienMat,
                SoPhieuChuyenKhoan = soPhieuChuyenKhoan,
                SoPhieuViDienTu = soPhieuViDienTu,
                SoPhieuTheNganHang = soPhieuTheNganHang,
                LocLoaiPhieu = locLoaiChuan,
                LocPhuongThuc = locPtChuan,
                TuKhoa = tuKhoaChuan,
                DaLocServer = daLocServer,
                DanhSachPhieuThuChi = truyVanLoc.ToList(),
                CauHinhQr = _kiotMeta.LayCauHinhQr()
            };

            return (vm, locPtChuan);
        }

        public async Task<(bool ThanhCong, string ThongBao)> LapPhieuThuChiThuCongAsync(
            string loaiPhieu,
            string hangMuc,
            decimal soTien,
            string phuongThuc,
            string doiTuong,
            string? maTraCuuDh,
            string? ghiChu)
        {
            string loai = string.Equals(loaiPhieu?.Trim(), "CHI", StringComparison.OrdinalIgnoreCase) ? "CHI" : "THU";
            decimal soTienLamTron = Math.Round(soTien, 0);
            if (soTienLamTron <= 0m)
            {
                return (false, "Số tiền lập phiếu phải lớn hơn 0 đ.");
            }

            string hangMucChuan = ChuanHoaChuoi(hangMuc, loai == "CHI" ? "Chi khác" : "Thu khác");
            if (hangMucChuan.Length > 100) hangMucChuan = hangMucChuan[..100];

            string doiTuongChuan = ChuanHoaChuoi(doiTuong, loai == "CHI" ? "Đối tác / Nhà cung cấp" : "Khách lẻ");
            if (doiTuongChuan.Length > 150) doiTuongChuan = doiTuongChuan[..150];

            string phuongThucChuan = ChuanHoaChuoi(phuongThuc, "TIEN_MAT").ToUpperInvariant();
            if (phuongThucChuan.Length > 30) phuongThucChuan = phuongThucChuan[..30];

            string? ghiChuChuan = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
            if (ghiChuChuan != null && ghiChuChuan.Length > 500) ghiChuChuan = ghiChuChuan[..500];

            int? maDhLienKet = null;
            if (!string.IsNullOrWhiteSpace(maTraCuuDh))
            {
                string maChuan = maTraCuuDh.Trim().TrimStart('#').ToUpperInvariant();
                var dh = await _context.DonHangs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.MaTraCuuDh == maChuan);

                if (dh == null)
                {
                    return (false, $"Không tìm thấy đơn hàng #{maChuan} trong hệ thống.");
                }

                maDhLienKet = dh.MaDh;
            }

            DateTime bayGio = LayThoiGianHeThong();
            string tienTo = loai == "CHI" ? "PCH" : "PTH";
            string maPhieuHienThi = $"{tienTo}-{bayGio:yyMMddHHmmss}";

            if (await _context.PhieuThuChis.AnyAsync(p => p.MaPhieuHienThi == maPhieuHienThi))
            {
                maPhieuHienThi = $"{maPhieuHienThi}-{bayGio:fff}";
                if (await _context.PhieuThuChis.AnyAsync(p => p.MaPhieuHienThi == maPhieuHienThi))
                {
                    maPhieuHienThi = $"{tienTo}-{bayGio:yyMMddHHmmssfff}-{Random.Shared.Next(10, 99)}";
                }
            }

            _context.PhieuThuChis.Add(new PhieuThuChi
            {
                MaPhieuHienThi = maPhieuHienThi,
                LoaiPhieu = loai,
                HangMuc = hangMucChuan,
                SoTien = soTienLamTron,
                PhuongThuc = phuongThucChuan,
                MaDonHangLienKet = maDhLienKet,
                NguoiNopNhan = doiTuongChuan,
                GhiChu = ghiChuChuan,
                NgayLap = bayGio
            });

            await _context.SaveChangesAsync();

            string nhanLoai = loai == "CHI" ? "Phiếu chi" : "Phiếu thu";
            return (true, $"Đã lập {nhanLoai} {maPhieuHienThi} ({soTienLamTron:N0} đ) vào Sổ quỹ thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> CapNhatPhieuThuChiAsync(
            int maPhieu,
            string hangMuc,
            decimal soTien,
            string phuongThuc,
            string doiTuong,
            string? ghiChu)
        {
            if (maPhieu <= 0)
            {
                return (false, "Mã phiếu thu/chi không hợp lệ.");
            }

            decimal soTienLamTron = Math.Round(soTien, 0);
            if (soTienLamTron <= 0m)
            {
                return (false, "Số tiền phải lớn hơn 0 đ.");
            }

            return await ThucThiTrongGiaoDichAsync<(bool, string)>(async () =>
            {
                var phieu = await _context.PhieuThuChis
                    .FromSqlRaw("SELECT * FROM dbo.PhieuThuChi WITH (UPDLOCK, ROWLOCK) WHERE MaPhieu = {0}", maPhieu)
                    .FirstOrDefaultAsync();

                if (phieu == null)
                {
                    return (false, "Không tìm thấy phiếu thu/chi cần chỉnh sửa.");
                }

                if (_context.Entry(phieu).State == EntityState.Unchanged)
                {
                    await _context.Entry(phieu).ReloadAsync();
                }

                string? lyDoKhoa = await KiemTraLienKetBatBienPhieuThuChiAsync(phieu);
                if (lyDoKhoa != null)
                {
                    return (false, $"Không thể chỉnh sửa phiếu {phieu.MaPhieuHienThi} vì đây là {lyDoKhoa} (đảm bảo tính bất biến kiểm toán).");
                }

                string hangMucChuan = ChuanHoaChuoi(hangMuc, phieu.LoaiPhieu == "CHI" ? "Chi khác" : "Thu khác");
                if (hangMucChuan.Length > 100) hangMucChuan = hangMucChuan[..100];

                string doiTuongChuan = ChuanHoaChuoi(doiTuong, phieu.LoaiPhieu == "CHI" ? "Đối tác / Nhà cung cấp" : "Khách lẻ");
                if (doiTuongChuan.Length > 150) doiTuongChuan = doiTuongChuan[..150];

                string phuongThucChuan = ChuanHoaChuoi(phuongThuc, "TIEN_MAT").ToUpperInvariant();
                if (phuongThucChuan.Length > 30) phuongThucChuan = phuongThucChuan[..30];

                string? ghiChuChuan = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
                if (ghiChuChuan != null && ghiChuChuan.Length > 500) ghiChuChuan = ghiChuChuan[..500];

                phieu.HangMuc = hangMucChuan;
                phieu.SoTien = soTienLamTron;
                phieu.PhuongThuc = phuongThucChuan;
                phieu.NguoiNopNhan = doiTuongChuan;
                phieu.GhiChu = ghiChuChuan;

                await _context.SaveChangesAsync();
                return (true, $"Đã cập nhật phiếu thủ công {phieu.MaPhieuHienThi}.");
            });
        }

        public async Task<(bool ThanhCong, string ThongBao)> XoaPhieuThuChiAsync(int maPhieu)
        {
            if (maPhieu <= 0)
            {
                return (false, "Mã phiếu thu/chi không hợp lệ.");
            }

            return await ThucThiTrongGiaoDichAsync<(bool, string)>(async () =>
            {
                var phieu = await _context.PhieuThuChis
                    .FromSqlRaw("SELECT * FROM dbo.PhieuThuChi WITH (UPDLOCK, ROWLOCK) WHERE MaPhieu = {0}", maPhieu)
                    .FirstOrDefaultAsync();

                if (phieu == null)
                {
                    return (false, "Không tìm thấy phiếu thu/chi cần xóa.");
                }

                if (_context.Entry(phieu).State == EntityState.Unchanged)
                {
                    await _context.Entry(phieu).ReloadAsync();
                }

                string? lyDoKhoa = await KiemTraLienKetBatBienPhieuThuChiAsync(phieu);
                if (lyDoKhoa != null)
                {
                    return (false, $"Không thể xóa phiếu {phieu.MaPhieuHienThi} vì đây là {lyDoKhoa} (đảm bảo tính bất biến kiểm toán).");
                }

                string maHienThi = phieu.MaPhieuHienThi;
                _context.PhieuThuChis.Remove(phieu);
                await _context.SaveChangesAsync();
                return (true, $"Đã xóa phiếu thu/chi thủ công {maHienThi}.");
            });
        }

        private async Task<string?> KiemTraLienKetBatBienPhieuThuChiAsync(PhieuThuChi phieu)
        {
            if (phieu.MaDonHangLienKet.HasValue)
            {
                return "chứng từ liên kết Đơn hàng";
            }
            if (phieu.MaPhieuNhapLienKet.HasValue)
            {
                return "chứng từ liên kết Phiếu nhập kho";
            }
            if (await _context.BangLuongs.AsNoTracking().AnyAsync(b => b.MaPhieuChi == phieu.MaPhieu))
            {
                return "chứng từ liên kết Bảng lương đã chi trả";
            }
            if (await _context.PhieuKhoVoHops.AsNoTracking().AnyAsync(v => v.MaPhieuChi == phieu.MaPhieu))
            {
                return "chứng từ liên kết Phiếu kho vỏ hộp";
            }
            return null;
        }

        private static string LayNhomPhuongThuc(string? phuongThuc)
        {
            return (phuongThuc ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "TIEN_MAT" or "COD" => "TIEN_MAT",
                "CHUYEN_KHOAN" or "VIETQR" => "CHUYEN_KHOAN",
                "MOMO" or "MOMO_QR" or "VNPAY" => "VI_DIEN_TU",
                "THE_NGAN_HANG" => "THE_NGAN_HANG",
                var khac => khac
            };
        }

        public string CapNhatCauHinhQrMoMo(
            string soTaiKhoanMoMo,
            string tenChuTaiKhoan,
            string maNganHang,
            string maBinVietQr,
            string mauNoiDungCk)
        {
            string stkChuan = string.IsNullOrWhiteSpace(soTaiKhoanMoMo)
                ? "0814585526"
                : soTaiKhoanMoMo.Replace(" ", "").Trim();

            string sdtHienThi = stkChuan.Length == 10
                ? $"{stkChuan[..4]} {stkChuan.Substring(4, 3)} {stkChuan.Substring(7, 3)}"
                : stkChuan;

            string tenChuTkChuan = string.IsNullOrWhiteSpace(tenChuTaiKhoan)
                ? "LE MINH DUC"
                : tenChuTaiKhoan.Trim().ToUpperInvariant();

            _kiotMeta.CapNhatCauHinhQr(cfg =>
            {
                cfg.SoTaiKhoanMoMo = stkChuan;
                cfg.SoDienThoaiHienThi = sdtHienThi;
                cfg.TenChuTaiKhoan = tenChuTkChuan;
                cfg.MaNganHang = string.IsNullOrWhiteSpace(maNganHang) ? "MOMO" : maNganHang.Trim().ToUpperInvariant();
                cfg.MaBinVietQr = string.IsNullOrWhiteSpace(maBinVietQr) ? "970422" : maBinVietQr.Trim();
                cfg.MauNoiDungCk = string.IsNullOrWhiteSpace(mauNoiDungCk) ? "NGUYETCAT {MaTraCuuDh}" : mauNoiDungCk.Trim();
            });

            return $"Đã cập nhật cấu hình Tài khoản QR / MoMo nhận tiền: {sdtHienThi} ({tenChuTkChuan})!";
        }

        public async Task<ThongBaoQuanTriViewModel> LayThongBaoQuanTriAsync()
        {
            var homNay = LayNgayHienTai();
            var mocCanDate = homNay.AddDays(10);

            var queryDonCho = _db.DonHangs
                .AsNoTracking()
                .Where(d => d.TrangThaiDh == "CHO_XAC_NHAN" || d.TrangThaiDh == "CHO_DUYET");

            int soDonCho = await queryDonCho.CountAsync();
            var dsDonCho = await queryDonCho
                .OrderByDescending(d => d.NgayDat)
                .Take(5)
                .Select(d => new ThongBaoDonMoiItem
                {
                    MaDh = d.MaDh,
                    MaTraCuuDh = d.MaTraCuuDh,
                    HoTenNguoiMua = d.HoTenNguoiMua,
                    TongThanhToanCuoi = d.TongThanhToanCuoi,
                    PhuongThucTt = d.PhuongThucTt,
                    NgayDat = d.NgayDat
                })
                .ToListAsync();

            var queryLoCanDate = _db.LoSanXuatBanhs
                .AsNoTracking()
                .Include(l => l.MaBanhNavigation)
                .Where(l => l.SlconLai > 0
                    && l.TrangThaiLo != "HET_HAN"
                    && (l.HanSuDung <= mocCanDate || l.TrangThaiLo == "XA_CAN_DATE" || l.PhanTramGiamCanDate > 0));

            int soLoCanDate = await queryLoCanDate.CountAsync();
            var dsLoCanDateRaw = await queryLoCanDate
                .OrderBy(l => l.HanSuDung)
                .Take(5)
                .ToListAsync();

            var dsLoCanDate = dsLoCanDateRaw.Select(l => new ThongBaoLoCanDateItem
            {
                MaLo = l.MaLo,
                MaLoCode = l.MaLoCode,
                TenBanh = l.MaBanhNavigation?.TenBanh ?? "Bánh Trung Thu",
                SlConLai = l.SlconLai,
                HanSuDung = l.HanSuDung,
                SoNgayConLai = Math.Max(0, l.HanSuDung.DayNumber - homNay.DayNumber),
                PhanTramGiamCanDate = l.PhanTramGiamCanDate
            }).ToList();

            return new ThongBaoQuanTriViewModel
            {
                SoDonChoXacNhan = soDonCho,
                SoLoSapCanDate = soLoCanDate,
                DonMoiChoXacNhan = dsDonCho,
                LoSapCanDate = dsLoCanDate
            };
        }
    }
}
