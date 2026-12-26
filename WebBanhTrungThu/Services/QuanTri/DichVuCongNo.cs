using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Models.Entities;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.Services.TaiKhoan;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.QuanTri
{
    /// <summary>
    /// Dịch vụ đối soát Công nợ Phải thu (Khách hàng / B2B) và Công nợ Phải trả (Nhà cung cấp)
    /// hoàn toàn tính toán trực tiếp từ các bảng hiện hữu (42 bảng SQL Server, không đổi schema).
    /// Hỗ trợ thu/chi công nợ từng phần an toàn đồng thời bằng WITH (UPDLOCK, ROWLOCK) trong ExecutionStrategy.
    /// </summary>
    public class DichVuCongNo : DichVuCoSo, IDichVuCongNo
    {
        private static readonly HashSet<string> _trangThaiDotDaGiao = new(StringComparer.OrdinalIgnoreCase)
        {
            "DA_GIAO", "DA_GIAO_THANH_CONG", "HOAN_TAT"
        };

        private static readonly HashSet<string> _trangThaiDaThanhToan = new(StringComparer.OrdinalIgnoreCase)
        {
            "DA_TT", "DA_THANH_TOAN"
        };

        public DichVuCongNo(CSDLBanhTrungThuContext db) : base(db)
        {
        }

        public async Task<CongNoAdminViewModel> XayDungBaoCaoCongNoAsync(
            string tab = "PHAI_THU",
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null)
        {
            string tabChuan = string.Equals(tab?.Trim(), "PHAI_TRA", StringComparison.OrdinalIgnoreCase)
                ? "PHAI_TRA"
                : "PHAI_THU";

            string ttChuan = (locTrangThai ?? "ALL").Trim().ToUpperInvariant() switch
            {
                "CHUA_TT" or "CHUA_THANH_TOAN" => "CHUA_TT",
                "MOT_PHAN" or "THU_MOT_PHAN" or "CHI_MOT_PHAN" => "MOT_PHAN",
                "DA_TAT_TOAN" or "DA_THANH_TOAN_DU" or "DA_TT" => "DA_TAT_TOAN",
                _ => "ALL"
            };

            string tkChuan = ChuanHoaChuoi(tuKhoa);
            DateTime bayGioVn = LayThoiGianHeThong();

            // 1. Công nợ phải thu: toàn bộ đơn hàng không hủy / không hoàn trả
            var dsDonDb = await _db.DonHangs
                .AsNoTracking()
                .Include(d => d.DotGiaoHangDaDiems)
                .Include(d => d.PhieuThuChis)
                .Where(d => d.TrangThaiDh != "DA_HUY" && d.TrangThaiDh != "HOAN_TIEN_TRA_HANG")
                .OrderByDescending(d => d.NgayDat)
                .ThenByDescending(d => d.MaDh)
                .ToListAsync();

            var tatCaPhaiThu = new List<CongNoPhaiThuItemViewModel>(dsDonDb.Count);
            foreach (var d in dsDonDb)
            {
                decimal tongPhaiThu = Math.Round(d.TongThanhToanCuoi, 0);
                decimal tongThu = d.PhieuThuChis
                    .Where(p => string.Equals(p.LoaiPhieu?.Trim(), "THU", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.SoTien);
                decimal tongChi = d.PhieuThuChis
                    .Where(p => string.Equals(p.LoaiPhieu?.Trim(), "CHI", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.SoTien);
                int soPhieuThu = d.PhieuThuChis
                    .Count(p => string.Equals(p.LoaiPhieu?.Trim(), "THU", StringComparison.OrdinalIgnoreCase));

                decimal daThu = Math.Max(0m, Math.Round(tongThu - tongChi, 0));
                decimal conPhaiThu = Math.Max(0m, tongPhaiThu - daThu);

                int tongDot = d.DotGiaoHangDaDiems.Count;
                int dotDaGiao = d.DotGiaoHangDaDiems.Count(g => _trangThaiDotDaGiao.Contains((g.TrangThaiGiao ?? string.Empty).Trim()));

                string maTtCn;
                string tenTtCn;
                if (conPhaiThu <= 0m)
                {
                    maTtCn = "DA_TAT_TOAN";
                    tenTtCn = "Đã tất toán";
                }
                else if (daThu > 0m)
                {
                    maTtCn = "THU_MOT_PHAN";
                    tenTtCn = "Thu một phần";
                }
                else
                {
                    maTtCn = "CHUA_THANH_TOAN";
                    tenTtCn = "Chưa thanh toán";
                }

                bool coLechSoQuy = _trangThaiDaThanhToan.Contains((d.TrangThaiTt ?? string.Empty).Trim()) && conPhaiThu > 0m;

                tatCaPhaiThu.Add(new CongNoPhaiThuItemViewModel
                {
                    MaDh = d.MaDh,
                    MaTraCuuDh = d.MaTraCuuDh,
                    NgayDat = d.NgayDat,
                    HoTenNguoiMua = d.HoTenNguoiMua,
                    SdtNguoiMua = d.SdtnguoiMua,
                    TenCongTy = d.TenCongTy,
                    LaDonB2b = d.LaDonDoanhNghiepB2b,
                    PhuongThucTt = d.PhuongThucTt,
                    TenPhuongThucTt = d.TenPhuongThucTtHienThi,
                    TrangThaiDh = d.TrangThaiDh,
                    TenTrangThaiDh = d.TenTrangThaiDhHienThi,
                    TrangThaiTt = d.TrangThaiTt ?? string.Empty,
                    TongPhaiThu = tongPhaiThu,
                    DaThu = daThu,
                    DaHoanChi = Math.Round(tongChi, 0),
                    ConPhaiThu = conPhaiThu,
                    SoDotDaGiao = dotDaGiao,
                    TongSoDotGiao = tongDot,
                    MaTrangThaiCongNo = maTtCn,
                    TenTrangThaiCongNo = tenTtCn,
                    CoLechSoQuy = coLechSoQuy,
                    SoPhieuThuLienKet = soPhieuThu
                });
            }

            // 2. Công nợ phải trả NCC: toàn bộ phiếu nhập đã hoàn thành nhập kho
            var dsPhieuNhapDb = await _db.PhieuNhapKhos
                .AsNoTracking()
                .Include(p => p.ChiTietPhieuNhaps)
                .Include(p => p.PhieuThuChis)
                .Where(p => p.TrangThai == "DA_NHAP_KHO")
                .OrderByDescending(p => p.NgayNhap)
                .ThenByDescending(p => p.MaPn)
                .ToListAsync();

            var tatCaPhaiTra = new List<CongNoPhaiTraItemViewModel>(dsPhieuNhapDb.Count);
            foreach (var p in dsPhieuNhapDb)
            {
                decimal tongCt = p.ChiTietPhieuNhaps.Sum(ct => ct.SoLuong * ct.DonGiaNhap);
                decimal tongPhaiTra = p.TongPhaiTra > 0m
                    ? Math.Round(p.TongPhaiTra, 0)
                    : Math.Max(0m, Math.Round(tongCt - p.GiamGia, 0));

                decimal daChi = Math.Max(0m, Math.Round(
                    p.PhieuThuChis
                        .Where(c => string.Equals(c.LoaiPhieu?.Trim(), "CHI", StringComparison.OrdinalIgnoreCase))
                        .Sum(c => c.SoTien), 0));
                int soPhieuChi = p.PhieuThuChis
                    .Count(c => string.Equals(c.LoaiPhieu?.Trim(), "CHI", StringComparison.OrdinalIgnoreCase));
                decimal conPhaiTra = Math.Max(0m, tongPhaiTra - daChi);

                string maTtCn;
                string tenTtCn;
                if (conPhaiTra <= 0m)
                {
                    maTtCn = "DA_THANH_TOAN_DU";
                    tenTtCn = "Đã thanh toán đủ";
                }
                else if (daChi > 0m)
                {
                    maTtCn = "CHI_MOT_PHAN";
                    tenTtCn = "Chi một phần";
                }
                else
                {
                    maTtCn = "CHUA_THANH_TOAN";
                    tenTtCn = "Chưa thanh toán";
                }

                tatCaPhaiTra.Add(new CongNoPhaiTraItemViewModel
                {
                    MaPn = p.MaPn,
                    SoPhieuNhap = p.SoPhieuNhap,
                    NgayNhap = p.NgayNhap,
                    MaNcc = p.MaNcc,
                    NhaCungCap = p.NhaCungCap,
                    SoMatHang = p.ChiTietPhieuNhaps.Count,
                    TongSoLuongNhap = p.ChiTietPhieuNhaps.Sum(ct => ct.SoLuong),
                    TongPhaiTra = tongPhaiTra,
                    DaChi = daChi,
                    ConPhaiTra = conPhaiTra,
                    MaTrangThaiCongNo = maTtCn,
                    TenTrangThaiCongNo = tenTtCn,
                    SoPhieuChiLienKet = soPhieuChi
                });
            }

            // 3. Đối soát minh bạch phiếu nhập vỏ hộp (chỉ có FK đơn MaPhieuChi)
            var dsVoHopChuaChi = await _db.PhieuKhoVoHops
                .AsNoTracking()
                .Where(v => v.LoaiGiaoDich == "NHAP_VO_HOP" && v.ThanhTien > 0 && v.MaPhieuChi == null)
                .Select(v => v.ThanhTien)
                .ToListAsync();

            // 4. Lọc hiển thị
            IEnumerable<CongNoPhaiThuItemViewModel> locPhaiThu = tatCaPhaiThu;
            IEnumerable<CongNoPhaiTraItemViewModel> locPhaiTra = tatCaPhaiTra;

            if (chiHienConNo)
            {
                locPhaiThu = locPhaiThu.Where(x => x.ConPhaiThu > 0m);
                locPhaiTra = locPhaiTra.Where(x => x.ConPhaiTra > 0m);
            }

            if (ttChuan != "ALL")
            {
                locPhaiThu = locPhaiThu.Where(x => ttChuan switch
                {
                    "CHUA_TT" => x.MaTrangThaiCongNo == "CHUA_THANH_TOAN",
                    "MOT_PHAN" => x.MaTrangThaiCongNo == "THU_MOT_PHAN",
                    "DA_TAT_TOAN" => x.MaTrangThaiCongNo == "DA_TAT_TOAN",
                    _ => true
                });

                locPhaiTra = locPhaiTra.Where(x => ttChuan switch
                {
                    "CHUA_TT" => x.MaTrangThaiCongNo == "CHUA_THANH_TOAN",
                    "MOT_PHAN" => x.MaTrangThaiCongNo == "CHI_MOT_PHAN",
                    "DA_TAT_TOAN" => x.MaTrangThaiCongNo == "DA_THANH_TOAN_DU",
                    _ => true
                });
            }

            if (!string.IsNullOrWhiteSpace(tkChuan))
            {
                locPhaiThu = locPhaiThu.Where(x =>
                    x.MaTraCuuDh.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || x.HoTenNguoiMua.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || x.SdtNguoiMua.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(x.TenCongTy) && x.TenCongTy.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)));

                locPhaiTra = locPhaiTra.Where(x =>
                    x.SoPhieuNhap.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || x.NhaCungCap.Contains(tkChuan, StringComparison.OrdinalIgnoreCase));
            }

            var danhSachPhaiThu = locPhaiThu
                .OrderByDescending(x => x.ConPhaiThu > 0m)
                .ThenByDescending(x => x.ConPhaiThu)
                .ThenByDescending(x => x.NgayDat)
                .ToList();

            var danhSachPhaiTra = locPhaiTra
                .OrderByDescending(x => x.ConPhaiTra > 0m)
                .ThenByDescending(x => x.ConPhaiTra)
                .ThenByDescending(x => x.NgayNhap)
                .ToList();

            return new CongNoAdminViewModel
            {
                TabDangChon = tabChuan,
                ChiHienConNo = chiHienConNo,
                LocTrangThai = ttChuan,
                TuKhoa = tuKhoa,
                NgayHeThongVn = bayGioVn,

                TongPhaiThuConLai = tatCaPhaiThu.Sum(x => x.ConPhaiThu),
                SoDonConCongNo = tatCaPhaiThu.Count(x => x.ConPhaiThu > 0m),
                TongPhaiTraConLai = tatCaPhaiTra.Sum(x => x.ConPhaiTra),
                SoPhieuNhapConCongNo = tatCaPhaiTra.Count(x => x.ConPhaiTra > 0m),

                SoDonDaTtThieuPhieuThu = tatCaPhaiThu.Count(x => x.CoLechSoQuy),
                SoPhieuVoHopChuaChi = dsVoHopChuaChi.Count,
                TongNoPhieuVoHop = Math.Round(dsVoHopChuaChi.Sum(), 0),
                TongSoDonHopLe = tatCaPhaiThu.Count,
                TongSoPhieuNhapHopLe = tatCaPhaiTra.Count,

                DanhSachPhaiThu = danhSachPhaiThu,
                DanhSachPhaiTra = danhSachPhaiTra
            };
        }

        public async Task<(bool ThanhCong, string ThongBao, decimal ConPhaiThuMoi, string? MaPhieuHienThi)> GhiNhanThuNoDonHangAsync(
            GhiNhanThuNoDonHangRequest req,
            string nguoiThucHien)
        {
            if (req.MaDh <= 0)
            {
                return (false, "Mã đơn hàng không hợp lệ.", 0m, null);
            }

            decimal soTienThu = Math.Round(req.SoTienThu, 0);
            if (soTienThu <= 0m)
            {
                return (false, "Số tiền thu nợ phải lớn hơn 0 đ.", 0m, null);
            }

            string phuongThuc = ChuanHoaPhuongThuc(req.PhuongThucTt);

            return await ThucThiTrongGiaoDichAsync<(bool, string, decimal, string?)>(async () =>
            {
                var donHang = await _db.DonHangs
                    .FromSqlRaw("SELECT * FROM dbo.DonHang WITH (UPDLOCK, ROWLOCK) WHERE MaDH = {0}", req.MaDh)
                    .FirstOrDefaultAsync();

                if (donHang == null)
                {
                    return (false, "Không tìm thấy đơn hàng cần thu nợ.", 0m, null);
                }

                if (_db.Entry(donHang).State == EntityState.Unchanged)
                {
                    await _db.Entry(donHang).ReloadAsync();
                }

                if (string.Equals(donHang.TrangThaiDh, "DA_HUY", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(donHang.TrangThaiDh, "HOAN_TIEN_TRA_HANG", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, $"Đơn hàng #{donHang.MaTraCuuDh} đã hủy hoặc hoàn tiền, không thể ghi nhận thu nợ.", 0m, null);
                }

                decimal tongPhaiThu = Math.Round(donHang.TongThanhToanCuoi, 0);
                var dsPhieu = await _db.PhieuThuChis
                    .Where(p => p.MaDonHangLienKet == donHang.MaDh)
                    .Select(p => new { p.LoaiPhieu, p.SoTien })
                    .ToListAsync();

                decimal tongThu = dsPhieu
                    .Where(p => string.Equals(p.LoaiPhieu?.Trim(), "THU", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.SoTien);
                decimal tongChi = dsPhieu
                    .Where(p => string.Equals(p.LoaiPhieu?.Trim(), "CHI", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.SoTien);

                decimal daThuHienTai = Math.Max(0m, Math.Round(tongThu - tongChi, 0));
                decimal conPhaiThu = Math.Max(0m, tongPhaiThu - daThuHienTai);

                if (conPhaiThu <= 0m)
                {
                    return (false, $"Đơn hàng #{donHang.MaTraCuuDh} đã tất toán đủ 100%, không còn công nợ phải thu.", 0m, null);
                }

                if (soTienThu > conPhaiThu)
                {
                    return (false, $"Số tiền thu ({soTienThu:N0} đ) vượt quá số công nợ còn phải thu ({conPhaiThu:N0} đ) của đơn #{donHang.MaTraCuuDh}.", conPhaiThu, null);
                }

                DateTime bayGioVn = LayGioVietNamHienTai();
                string maPhieuHienThi = await SinhMaPhieuHienThiDuyNhatAsync($"PTH-CN-{donHang.MaDh}", bayGioVn);

                string ghiChu = string.IsNullOrWhiteSpace(req.GhiChu)
                    ? $"Thu công nợ đơn hàng #{donHang.MaTraCuuDh}"
                    : $"{req.GhiChu.Trim()} (Đơn #{donHang.MaTraCuuDh})";
                if (ghiChu.Length > 500) ghiChu = ghiChu[..500];

                string doiTuong = string.IsNullOrWhiteSpace(donHang.TenCongTy)
                    ? donHang.HoTenNguoiMua
                    : $"{donHang.HoTenNguoiMua} - {donHang.TenCongTy}";
                if (doiTuong.Length > 150) doiTuong = doiTuong[..150];

                _db.PhieuThuChis.Add(new PhieuThuChi
                {
                    MaPhieuHienThi = maPhieuHienThi,
                    LoaiPhieu = "THU",
                    HangMuc = "Thu công nợ đơn hàng",
                    SoTien = soTienThu,
                    PhuongThuc = phuongThuc,
                    MaDonHangLienKet = donHang.MaDh,
                    MaPhieuNhapLienKet = null,
                    NguoiNopNhan = doiTuong,
                    GhiChu = ghiChu,
                    NgayLap = bayGioVn
                });

                decimal daThuMoi = daThuHienTai + soTienThu;
                decimal conPhaiThuMoi = Math.Max(0m, tongPhaiThu - daThuMoi);

                donHang.SoTienKhachDaTra = daThuMoi;
                donHang.ThoiGianCapNhatCuoi = bayGioVn;
                donHang.NguoiCapNhatCuoi = ChuanHoaChuoi(nguoiThucHien, "Quản trị viên Nguyệt Cát");

                bool daTatToan = daThuMoi >= tongPhaiThu;
                if (daTatToan)
                {
                    donHang.TrangThaiTt = "DA_TT";
                }
                else if (_trangThaiDaThanhToan.Contains((donHang.TrangThaiTt ?? string.Empty).Trim()))
                {
                    donHang.TrangThaiTt = "CHUA_TT";
                }

                await _db.SaveChangesAsync();

                if (daTatToan)
                {
                    await DichVuHoiVien.CongDiemThuongDonHangAsync(_db, donHang);
                    return (true, $"Đã thu {soTienThu:N0} đ cho đơn #{donHang.MaTraCuuDh} (Phiếu thu {maPhieuHienThi}). Đơn hàng đã tất toán đủ 100% và tự động chuyển sang Đã thanh toán.", 0m, maPhieuHienThi);
                }

                return (true, $"Đã thu một phần {soTienThu:N0} đ cho đơn #{donHang.MaTraCuuDh} (Phiếu thu {maPhieuHienThi}). Còn phải thu: {conPhaiThuMoi:N0} đ.", conPhaiThuMoi, maPhieuHienThi);
            });
        }

        public async Task<(bool ThanhCong, string ThongBao, decimal ConPhaiTraMoi, string? MaPhieuHienThi)> GhiNhanChiTraNccAsync(
            GhiNhanChiTraNccRequest req,
            string nguoiThucHien)
        {
            if (req.MaPn <= 0)
            {
                return (false, "Mã phiếu nhập kho không hợp lệ.", 0m, null);
            }

            decimal soTienChi = Math.Round(req.SoTienChi, 0);
            if (soTienChi <= 0m)
            {
                return (false, "Số tiền chi trả nhà cung cấp phải lớn hơn 0 đ.", 0m, null);
            }

            string phuongThuc = ChuanHoaPhuongThuc(req.PhuongThucTt);

            return await ThucThiTrongGiaoDichAsync<(bool, string, decimal, string?)>(async () =>
            {
                var phieuNhap = await _db.PhieuNhapKhos
                    .FromSqlRaw("SELECT * FROM dbo.PhieuNhapKho WITH (UPDLOCK, ROWLOCK) WHERE MaPn = {0}", req.MaPn)
                    .FirstOrDefaultAsync();

                if (phieuNhap == null)
                {
                    return (false, "Không tìm thấy phiếu nhập kho cần chi trả.", 0m, null);
                }

                if (_db.Entry(phieuNhap).State == EntityState.Unchanged)
                {
                    await _db.Entry(phieuNhap).ReloadAsync();
                }

                if (!string.Equals(phieuNhap.TrangThai, "DA_NHAP_KHO", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, $"Phiếu nhập {phieuNhap.SoPhieuNhap} chưa hoàn thành nhập kho hoặc đã hủy, không thể ghi nhận chi trả.", 0m, null);
                }

                decimal tongPhaiTra = Math.Round(phieuNhap.TongPhaiTra, 0);
                if (tongPhaiTra <= 0m)
                {
                    decimal tongCt = await _db.ChiTietPhieuNhaps
                        .Where(ct => ct.MaPn == phieuNhap.MaPn)
                        .SumAsync(ct => (decimal?)(ct.SoLuong * ct.DonGiaNhap)) ?? 0m;
                    tongPhaiTra = Math.Max(0m, Math.Round(tongCt - phieuNhap.GiamGia, 0));
                }

                decimal daChiHienTai = Math.Max(0m, Math.Round(
                    await _db.PhieuThuChis
                        .Where(p => p.MaPhieuNhapLienKet == phieuNhap.MaPn && p.LoaiPhieu == "CHI")
                        .SumAsync(p => (decimal?)p.SoTien) ?? 0m, 0));

                decimal conPhaiTra = Math.Max(0m, tongPhaiTra - daChiHienTai);
                if (conPhaiTra <= 0m)
                {
                    return (false, $"Phiếu nhập {phieuNhap.SoPhieuNhap} đã thanh toán đủ 100%.", 0m, null);
                }

                if (soTienChi > conPhaiTra)
                {
                    return (false, $"Số tiền chi ({soTienChi:N0} đ) vượt quá số công nợ còn phải trả ({conPhaiTra:N0} đ) của phiếu nhập {phieuNhap.SoPhieuNhap}.", conPhaiTra, null);
                }

                DateTime bayGioVn = LayGioVietNamHienTai();
                string maPhieuHienThi = await SinhMaPhieuHienThiDuyNhatAsync($"PCH-CN-{phieuNhap.MaPn}", bayGioVn);

                string nguoiThucHienChuan = ChuanHoaChuoi(nguoiThucHien, "Quản trị viên Nguyệt Cát");
                string ghiChu = string.IsNullOrWhiteSpace(req.GhiChu)
                    ? $"Chi trả công nợ phiếu nhập {phieuNhap.SoPhieuNhap} ({phieuNhap.NhaCungCap}) - Người lập: {nguoiThucHienChuan}"
                    : $"{req.GhiChu.Trim()} (Phiếu nhập {phieuNhap.SoPhieuNhap})";
                if (ghiChu.Length > 500) ghiChu = ghiChu[..500];

                string doiTuong = phieuNhap.NhaCungCap.Length > 150 ? phieuNhap.NhaCungCap[..150] : phieuNhap.NhaCungCap;

                _db.PhieuThuChis.Add(new PhieuThuChi
                {
                    MaPhieuHienThi = maPhieuHienThi,
                    LoaiPhieu = "CHI",
                    HangMuc = "Chi trả công nợ nhà cung cấp",
                    SoTien = soTienChi,
                    PhuongThuc = phuongThuc,
                    MaDonHangLienKet = null,
                    MaPhieuNhapLienKet = phieuNhap.MaPn,
                    NguoiNopNhan = doiTuong,
                    GhiChu = ghiChu,
                    NgayLap = bayGioVn
                });

                decimal daChiMoi = daChiHienTai + soTienChi;
                decimal conPhaiTraMoi = Math.Max(0m, tongPhaiTra - daChiMoi);

                phieuNhap.DaThanhToan = daChiMoi;
                phieuNhap.TrangThaiThanhToan = conPhaiTraMoi <= 0m ? "DA_THANH_TOAN" : "THANH_TOAN_MOT_PHAN";

                await _db.SaveChangesAsync();

                if (conPhaiTraMoi <= 0m)
                {
                    return (true, $"Đã chi trả {soTienChi:N0} đ cho phiếu nhập {phieuNhap.SoPhieuNhap} (Phiếu chi {maPhieuHienThi}). Công nợ đã thanh toán đủ 100%.", 0m, maPhieuHienThi);
                }

                return (true, $"Đã chi trả một phần {soTienChi:N0} đ cho phiếu nhập {phieuNhap.SoPhieuNhap} (Phiếu chi {maPhieuHienThi}). Còn phải trả: {conPhaiTraMoi:N0} đ.", conPhaiTraMoi, maPhieuHienThi);
            });
        }

        public async Task<(byte[] NoiDung, string ContentType, string TenFile)> XuatCsvCongNoAsync(
            string tab = "PHAI_THU",
            bool chiHienConNo = true,
            string locTrangThai = "ALL",
            string? tuKhoa = null)
        {
            var vm = await XayDungBaoCaoCongNoAsync(tab, chiHienConNo, locTrangThai, tuKhoa);
            string ngayStr = vm.NgayHeThongVn.ToString("yyyyMMdd");

            if (string.Equals(vm.TabDangChon, "PHAI_TRA", StringComparison.OrdinalIgnoreCase))
            {
                string[] tieuDe =
                {
                    "Mã phiếu nhập",
                    "Ngày nhập",
                    "Nhà cung cấp",
                    "Số mặt hàng",
                    "Tổng SL nhập",
                    "Tổng phải trả (đ)",
                    "Đã chi (đ)",
                    "Còn phải trả (đ)",
                    "Trạng thái công nợ",
                    "Số phiếu chi liên kết"
                };

                var cacDong = vm.DanhSachPhaiTra.Select(x => new[]
                {
                    x.SoPhieuNhap,
                    x.NgayNhap.ToString("dd/MM/yyyy HH:mm"),
                    x.NhaCungCap,
                    x.SoMatHang.ToString(),
                    x.TongSoLuongNhap.ToString(),
                    x.TongPhaiTra.ToString("0"),
                    x.DaChi.ToString("0"),
                    x.ConPhaiTra.ToString("0"),
                    x.TenTrangThaiCongNo,
                    x.SoPhieuChiLienKet.ToString()
                }).ToList();

                byte[] noiDung = TienIchExcelCsv.TaoFileCsvUtf8Bom(tieuDe, cacDong);
                return (noiDung, "text/csv; charset=utf-8", $"CongNoPhaiTraNCC_{ngayStr}.csv");
            }
            else
            {
                string[] tieuDe =
                {
                    "Mã đơn hàng",
                    "Ngày đặt",
                    "Khách hàng",
                    "Số điện thoại",
                    "Doanh nghiệp B2B",
                    "Phương thức thanh toán",
                    "Tiến độ giao hàng",
                    "Tổng phải thu (đ)",
                    "Đã thu (đ)",
                    "Còn phải thu (đ)",
                    "Trạng thái công nợ",
                    "Trạng thái đơn hàng",
                    "Lệch sổ quỹ"
                };

                var cacDong = vm.DanhSachPhaiThu.Select(x => new[]
                {
                    x.MaTraCuuDh,
                    x.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    x.HoTenNguoiMua,
                    x.SdtNguoiMua,
                    x.LaDonB2b ? (x.TenCongTy ?? "Có") : "Khách lẻ",
                    x.TenPhuongThucTt,
                    x.TienDoGiaoHang,
                    x.TongPhaiThu.ToString("0"),
                    x.DaThu.ToString("0"),
                    x.ConPhaiThu.ToString("0"),
                    x.TenTrangThaiCongNo,
                    x.TenTrangThaiDh,
                    x.CoLechSoQuy ? "Cần kiểm tra" : "Khớp"
                }).ToList();

                byte[] noiDung = TienIchExcelCsv.TaoFileCsvUtf8Bom(tieuDe, cacDong);
                return (noiDung, "text/csv; charset=utf-8", $"CongNoPhaiThuKhachHang_{ngayStr}.csv");
            }
        }

        private static string ChuanHoaPhuongThuc(string? phuongThuc)
        {
            string pt = (phuongThuc ?? "CHUYEN_KHOAN").Trim().ToUpperInvariant();
            if (pt == "TIEN_MAT" || pt.Contains("MAT")) return "TIEN_MAT";
            return "CHUYEN_KHOAN";
        }

        private async Task<string> SinhMaPhieuHienThiDuyNhatAsync(string tienTo, DateTime bayGioVn)
        {
            string ungVien = $"{tienTo}-{bayGioVn:yyMMddHHmmss}";
            if (ungVien.Length > 46) ungVien = ungVien[..46];

            while (await _db.PhieuThuChis.AsNoTracking().AnyAsync(p => p.MaPhieuHienThi == ungVien))
            {
                ungVien = $"{tienTo}-{bayGioVn:yyMMddHHmmss}-{Random.Shared.Next(10, 99)}";
                if (ungVien.Length > 50) ungVien = ungVien[..50];
            }

            return ungVien;
        }
    }
}
