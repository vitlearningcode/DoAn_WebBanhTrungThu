using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Models.Entities;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.QuanTri
{
    /// <summary>
    /// Dịch vụ chuyên trách quản trị Lô sản xuất FEFO, Kiểm kho hạn sử dụng,
    /// Xóa/hủy lô hết hạn và Kích hoạt xả kho cận Date (-30%). Kế thừa từ DichVuCoSo.
    /// </summary>
    public class DichVuQuanTriKhoFefo : DichVuCoSo, IDichVuQuanTriKhoFefo
    {
        public DichVuQuanTriKhoFefo(CSDLBanhTrungThuContext db) : base(db)
        {
        }

        public async Task<KiemKhoLoAdminViewModel> XayDungDuLieuKiemKhoAsync(
            string? tuKhoa,
            string locTrangThai = "ALL",
            string locGiamGia = "ALL")
        {
            DateOnly homNayVn = LayNgayHienTai();
            DateOnly mocCanHan7Ngay = homNayVn.AddDays(7);

            var dsLo = await _db.LoSanXuatBanhs
                .AsNoTracking()
                .Include(l => l.MaBanhNavigation)
                .OrderBy(l => l.HanSuDung)
                .ThenBy(l => l.MaLo)
                .ToListAsync();

            var dsBanh = await _db.SanPhamBanhs
                .AsNoTracking()
                .OrderBy(b => b.TenBanh)
                .ToListAsync();

            var dsLoSapXep = dsLo
                .OrderBy(l => (l.SlconLai > 0 && l.DaQuaHanSuDung(homNayVn)) ? 0
                    : (l.LaCanHan(homNayVn, 7) ? 1
                        : (l.ConKhaDungBan(homNayVn) ? 2 : 3)))
                .ThenBy(l => l.HanSuDung)
                .ThenBy(l => l.MaLo)
                .ToList();

            var loKhaDung = dsLo.Where(l => l.ConKhaDungBan(homNayVn)).ToList();
            var loCanHan7 = loKhaDung.Where(l => l.HanSuDung <= mocCanHan7Ngay).ToList();
            var loQuaHanChoHuy = dsLo.Where(l => l.SlconLai > 0 && l.DaQuaHanSuDung(homNayVn)).ToList();
            int soLoQuaHanDaHuy = dsLo.Count(l => l.SlconLai <= 0 && (l.DaQuaHanSuDung(homNayVn) || string.Equals(l.TrangThaiLo, "DA_HUY", StringComparison.OrdinalIgnoreCase)));

            return new KiemKhoLoAdminViewModel
            {
                DanhSachLoBanh = dsLoSapXep,
                DanhSachBanh = dsBanh,
                TuKhoa = tuKhoa,
                LocTrangThai = locTrangThai,
                LocGiamGia = locGiamGia,
                HomNayVn = homNayVn,
                TongTonKhaDungConHan = loKhaDung.Sum(l => l.SlconLai),
                TongTonCanHan7Ngay = loCanHan7.Sum(l => l.SlconLai),
                TongTonQuaHanChoHuy = loQuaHanChoHuy.Sum(l => l.SlconLai),
                SoLoKhaDung = loKhaDung.Count,
                SoLoCanHan7Ngay = loCanHan7.Count,
                SoLoQuaHanChoHuy = loQuaHanChoHuy.Count,
                SoLoQuaHanDaHuy = soLoQuaHanDaHuy,
                GiaTriVonQuaHanChoHuy = loQuaHanChoHuy.Sum(l => l.SlconLai * Math.Round(l.MaBanhNavigation?.GiaVon ?? 0m, 0))
            };
        }

        public async Task<(bool HopLe, string ThongBao)> ThemLoBanhMoiAsync(
            int maBanh,
            string? maLoCode,
            DateTime? ngaySanXuat,
            DateTime? hanSuDung,
            int slNhapBanDau = 50,
            decimal phanTramGiamCanDate = 0m,
            string? nguonHangPhanPhoi = null,
            decimal donGiaNhapSi = 0m,
            bool tuDongGhiPhieuChi = false)
        {
            var banh = await _db.SanPhamBanhs.FindAsync(maBanh);
            if (banh == null)
            {
                return (false, "Không tìm thấy sản phẩm bánh để nhập lô mới!");
            }

            string code = string.IsNullOrWhiteSpace(maLoCode)
                ? $"LO-{DateTime.Now:yyyyMMdd}-{banh.MaBanh:D2}-{Random.Shared.Next(10, 99)}"
                : maLoCode.Trim().ToUpperInvariant();

            if (await _db.LoSanXuatBanhs.AnyAsync(l => l.MaLoCode == code))
            {
                code += "-" + Random.Shared.Next(10, 99);
            }

            DateOnly nsx = ngaySanXuat.HasValue
                ? DateOnly.FromDateTime(ngaySanXuat.Value)
                : LayNgayHienTai();
            DateOnly hsd = hanSuDung.HasValue
                ? DateOnly.FromDateTime(hanSuDung.Value)
                : nsx.AddDays(35);
            if (hsd < nsx) hsd = nsx.AddDays(30);

            int slNhap = Math.Max(1, slNhapBanDau);
            decimal ptGiam = Math.Clamp(Math.Round(phanTramGiamCanDate, 0), 0m, 90m);
            string trangThai = ptGiam > 0
                ? "XA_CAN_DATE"
                : (hsd < LayNgayHienTai() ? "HET_HAN" : "DANG_BAN");

            var loMoi = new LoSanXuatBanh
            {
                MaBanh = banh.MaBanh,
                MaLoCode = code,
                NgaySanXuat = nsx,
                HanSuDung = hsd,
                SlnhapBanDau = slNhap,
                SlconLai = slNhap,
                PhanTramGiamCanDate = ptGiam,
                TrangThaiLo = trangThai
            };

            _db.LoSanXuatBanhs.Add(loMoi);
            banh.TongTonKho = Math.Max(0, banh.TongTonKho) + slNhap;

            string hangPhanPhoi = ChuanHoaChuoi(nguonHangPhanPhoi, "Kinh Đô");
            decimal giaNhapSi = donGiaNhapSi > 0m
                ? Math.Round(donGiaNhapSi, 0)
                : (banh.GiaVon > 0m ? Math.Round(banh.GiaVon, 0) : 0m);
            decimal tongChiNhapHang = slNhap * giaNhapSi;
            bool daGhiPhieuChi = false;

            if (tuDongGhiPhieuChi && tongChiNhapHang > 0m)
            {
                DateTime ngayLapPhieu = LayThoiGianHeThong();
                string maPhieuHienThi = $"PCH-NH-{ngayLapPhieu:yyMMddHHmmss}";
                string ghiChu = $"Nhập lô [{code}] - {banh.TenBanh} ({slNhap:N0} bánh x {giaNhapSi:N0} đ) từ hãng {hangPhanPhoi}";
                if (ghiChu.Length > 500) ghiChu = ghiChu[..500];

                _db.PhieuThuChis.Add(new PhieuThuChi
                {
                    MaPhieuHienThi = maPhieuHienThi,
                    LoaiPhieu = "CHI",
                    HangMuc = "Nhập lô bánh từ hãng",
                    SoTien = tongChiNhapHang,
                    PhuongThuc = "CHUYEN_KHOAN",
                    MaDonHangLienKet = null,
                    NguoiNopNhan = hangPhanPhoi,
                    GhiChu = ghiChu,
                    NgayLap = ngayLapPhieu
                });
                daGhiPhieuChi = true;
            }

            await _db.SaveChangesAsync();

            string thongBaoChi = daGhiPhieuChi
                ? $" Đã tự động lập Phiếu Chi {tongChiNhapHang:N0} đ ({hangPhanPhoi}) vào Sổ quỹ!"
                : string.Empty;

            return (true, $"Đã nhập lô mới [{code}] cho bánh '{banh.TenBanh}' (+{slNhap:N0} bánh vào tổng tồn kho)!{thongBaoChi}");
        }

        public async Task<string?> CapNhatGiamGiaCanDateAsync(
            int maLo,
            decimal phanTramGiam,
            string? trangThaiLo,
            int? slConLai)
        {
            var lo = await _db.LoSanXuatBanhs
                .Include(l => l.MaBanhNavigation)
                .FirstOrDefaultAsync(l => l.MaLo == maLo);

            if (lo == null) return null;

            lo.PhanTramGiamCanDate = Math.Clamp(Math.Round(phanTramGiam, 0), 0m, 90m);
            if (slConLai.HasValue && slConLai.Value >= 0)
            {
                int chenhLech = slConLai.Value - lo.SlconLai;
                lo.SlconLai = slConLai.Value;
                if (lo.MaBanhNavigation != null)
                {
                    lo.MaBanhNavigation.TongTonKho = Math.Max(0, lo.MaBanhNavigation.TongTonKho + chenhLech);
                }
            }

            DateOnly homNayVn = LayNgayHienTai();
            if (lo.DaQuaHanSuDung(homNayVn))
            {
                lo.PhanTramGiamCanDate = 0m;
                if (!string.Equals(lo.TrangThaiLo, "DA_HUY", StringComparison.OrdinalIgnoreCase))
                {
                    lo.TrangThaiLo = "HET_HAN";
                }
                await _db.SaveChangesAsync();
                return $"Lô {lo.MaLoCode} ({lo.MaBanhNavigation?.TenBanh}) đã quá hạn sử dụng (HSD: {lo.HanSuDung:dd/MM/yyyy}), hệ thống đã khóa giảm giá xả kho. Vui lòng sử dụng nút Xuất hủy lô quá hạn.";
            }

            if (!string.IsNullOrWhiteSpace(trangThaiLo))
            {
                lo.TrangThaiLo = trangThaiLo;
            }
            else if (lo.PhanTramGiamCanDate > 0)
            {
                lo.TrangThaiLo = "XA_CAN_DATE";
            }
            else if (lo.HanSuDung < homNayVn)
            {
                lo.TrangThaiLo = "HET_HAN";
            }
            else
            {
                lo.TrangThaiLo = "DANG_BAN";
            }

            await _db.SaveChangesAsync();
            string tenTrangThaiLo = lo.TrangThaiLo switch
            {
                "XA_CAN_DATE" => "Xả kho cận hạn",
                "HET_HAN" => "Hết hạn",
                "DA_HUY" => "Đã hủy",
                _ => "Đang bán"
            };
            return $"Đã cập nhật lô {lo.MaLoCode} ({lo.MaBanhNavigation?.TenBanh}) -> Giảm cận hạn: {lo.PhanTramGiamCanDate:N0}% ({tenTrangThaiLo}).";
        }

        public async Task<string?> XoaLoBanhAsync(int maLo)
        {
            var lo = await _db.LoSanXuatBanhs
                .Include(l => l.MaBanhNavigation)
                .FirstOrDefaultAsync(l => l.MaLo == maLo);

            if (lo == null) return null;

            string code = lo.MaLoCode;
            string tenBanh = lo.MaBanhNavigation?.TenBanh ?? "";
            if (lo.MaBanhNavigation != null && lo.SlconLai > 0)
            {
                lo.MaBanhNavigation.TongTonKho = Math.Max(0, lo.MaBanhNavigation.TongTonKho - lo.SlconLai);
            }

            var ctNhaps = await _db.ChiTietPhieuNhaps.Where(c => c.MaLo == maLo).ToListAsync();
            foreach (var ct in ctNhaps) ct.MaLo = null;

            var ctXuats = await _db.ChiTietPhieuXuats.Where(c => c.MaLo == maLo).ToListAsync();
            foreach (var ct in ctXuats) ct.MaLo = null;

            var nkTruKhos = await _db.NhatKyTruKhoDonHangs.Where(n => n.MaLo == maLo).ToListAsync();
            foreach (var nk in nkTruKhos) nk.MaLo = null;

            _db.LoSanXuatBanhs.Remove(lo);
            await _db.SaveChangesAsync();
            return $"Đã xóa lô [{code}] của sản phẩm '{tenBanh}' và đồng bộ lại tồn kho!";
        }

        public async Task<object> KichHoatXaKhoNhanhAsync(int maLo, int mucGiam = 30)
        {
            var lo = await _db.LoSanXuatBanhs
                .Include(l => l.MaBanhNavigation)
                .FirstOrDefaultAsync(l => l.MaLo == maLo);

            if (lo == null)
            {
                return new { thanhCong = false, thongBao = "Không tìm thấy lô sản xuất cần kích hoạt xả kho!" };
            }

            DateOnly homNayVn = LayNgayHienTai();
            if (lo.DaQuaHanSuDung(homNayVn))
            {
                return new
                {
                    thanhCong = false,
                    thongBao = $"Lô bánh [{lo.MaLoCode}] đã quá hạn sử dụng (HSD: {lo.HanSuDung:dd/MM/yyyy}), không thể kích hoạt xả kho. Vui lòng lập phiếu xuất hủy!"
                };
            }

            int phanTram = Math.Clamp(mucGiam, 1, 90);
            lo.PhanTramGiamCanDate = phanTram;
            lo.TrangThaiLo = "XA_CAN_DATE";
            await _db.SaveChangesAsync();

            decimal giaGoc = lo.MaBanhNavigation?.DonGiaLe ?? 0m;
            decimal giaMoi = Math.Round(giaGoc * (100m - phanTram) / 100m, 0);

            return new
            {
                thanhCong = true,
                thongBao = $"Đã kích hoạt ưu đãi xả kho -{phanTram}% cho lô cận date!",
                maLo = lo.MaLo,
                maLoCode = lo.MaLoCode,
                maBanh = lo.MaBanh,
                tenBanh = lo.MaBanhNavigation?.TenBanh ?? "",
                mucGiam = phanTram,
                giaGoc = Math.Round(giaGoc, 0),
                giaMoi
            };
        }

        public async Task<KetQuaXuatHuyLoQuaHan> XuatHuyLoQuaHanAsync(
            IEnumerable<int> danhSachMaLo,
            string nguoiLap,
            int? maNdLap,
            string? ghiChu = null)
        {
            var dsId = (danhSachMaLo ?? Enumerable.Empty<int>())
                .Where(x => x > 0)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            if (dsId.Count == 0)
            {
                return new KetQuaXuatHuyLoQuaHan
                {
                    ThanhCong = false,
                    ThongBao = "Chưa chọn lô bánh quá hạn nào để xuất hủy."
                };
            }

            return await ThucThiTrongGiaoDichAsync<KetQuaXuatHuyLoQuaHan>(async () =>
            {
                DateTime bayGioVn = LayThoiGianHeThong();
                DateOnly homNayVn = LayNgayHienTai();

                var dsLoLocked = new List<LoSanXuatBanh>(dsId.Count);
                foreach (int maLo in dsId)
                {
                    var lo = await _db.LoSanXuatBanhs
                        .FromSqlRaw("SELECT * FROM dbo.LoSanXuatBanh WITH (UPDLOCK, ROWLOCK) WHERE MaLo = {0}", maLo)
                        .FirstOrDefaultAsync();

                    if (lo == null)
                    {
                        return new KetQuaXuatHuyLoQuaHan
                        {
                            ThanhCong = false,
                            ThongBao = $"Không tìm thấy lô sản xuất mã #{maLo}."
                        };
                    }

                    if (_db.Entry(lo).State == EntityState.Unchanged)
                    {
                        await _db.Entry(lo).ReloadAsync();
                    }

                    if (string.Equals(lo.TrangThaiLo, "DA_HUY", StringComparison.OrdinalIgnoreCase))
                    {
                        return new KetQuaXuatHuyLoQuaHan
                        {
                            ThanhCong = false,
                            ThongBao = $"Lô [{lo.MaLoCode}] đã ở trạng thái hủy trước đó."
                        };
                    }

                    if (lo.SlconLai <= 0)
                    {
                        return new KetQuaXuatHuyLoQuaHan
                        {
                            ThanhCong = false,
                            ThongBao = $"Lô [{lo.MaLoCode}] hiện có tồn bằng 0, không cần xuất hủy."
                        };
                    }

                    if (!lo.DaQuaHanSuDung(homNayVn))
                    {
                        return new KetQuaXuatHuyLoQuaHan
                        {
                            ThanhCong = false,
                            ThongBao = $"Lô [{lo.MaLoCode}] vẫn còn hạn sử dụng (HSD: {lo.HanSuDung:dd/MM/yyyy}), không được xuất hủy theo diện quá hạn."
                        };
                    }

                    dsLoLocked.Add(lo);
                }

                var dsMaBanh = dsLoLocked.Select(l => l.MaBanh).Distinct().OrderBy(x => x).ToList();
                var mapBanh = new Dictionary<int, SanPhamBanh>();
                foreach (int maBanh in dsMaBanh)
                {
                    var banh = await _db.SanPhamBanhs
                        .FromSqlRaw("SELECT * FROM dbo.SanPhamBanh WITH (UPDLOCK, ROWLOCK) WHERE MaBanh = {0}", maBanh)
                        .FirstOrDefaultAsync();
                    if (banh != null)
                    {
                        if (_db.Entry(banh).State == EntityState.Unchanged)
                        {
                            await _db.Entry(banh).ReloadAsync();
                        }
                        mapBanh[maBanh] = banh;
                    }
                }

                int? maNdHopLe = null;
                if (maNdLap.HasValue && maNdLap.Value > 0
                    && await _db.NguoiDungs.AsNoTracking().AnyAsync(u => u.MaNd == maNdLap.Value))
                {
                    maNdHopLe = maNdLap.Value;
                }

                string soPhieuXuat = await SinhSoPhieuXuatHuyAsync(bayGioVn);
                string ghiChuChuan = string.IsNullOrWhiteSpace(ghiChu)
                    ? $"Xuất hủy nhanh {dsLoLocked.Count} lô bánh quá hạn sử dụng (ngày {homNayVn:dd/MM/yyyy})"
                    : ghiChu.Trim();
                if (ghiChuChuan.Length > 500) ghiChuChuan = ghiChuChuan[..500];

                var phieuXuat = new PhieuXuatKho
                {
                    SoPhieuXuat = soPhieuXuat,
                    LoaiXuat = "XUAT_HUY_QUA_HAN",
                    DoiTuongLienQuan = "Xuất hủy lô quá hạn sử dụng",
                    NgayXuat = bayGioVn,
                    TrangThai = "HOAN_THANH",
                    GhiChu = ghiChuChuan,
                    NguoiLap = ChuanHoaChuoi(nguoiLap, "Quản trị viên Nguyệt Cát"),
                    MaNdLap = maNdHopLe
                };

                int tongSoLuongHuy = 0;
                decimal tongGiaTriVonHuy = 0m;

                foreach (var lo in dsLoLocked)
                {
                    int slHuy = lo.SlconLai;
                    mapBanh.TryGetValue(lo.MaBanh, out var banh);
                    decimal giaVon = Math.Round(banh?.GiaVon ?? 0m, 0);
                    decimal thanhTienVon = slHuy * giaVon;

                    tongSoLuongHuy += slHuy;
                    tongGiaTriVonHuy += thanhTienVon;

                    string ghiChuDong = $"Xuất hủy lô [{lo.MaLoCode}] quá hạn sử dụng (HSD: {lo.HanSuDung:dd/MM/yyyy})";
                    if (ghiChuDong.Length > 300) ghiChuDong = ghiChuDong[..300];

                    phieuXuat.ChiTietPhieuXuats.Add(new ChiTietPhieuXuat
                    {
                        MaSp = lo.MaBanh,
                        MaLo = lo.MaLo,
                        SoLuongXuat = slHuy,
                        GiaVonLucXuat = giaVon,
                        ThanhTienVon = thanhTienVon,
                        GhiChuDong = ghiChuDong
                    });

                    lo.SlconLai = 0;
                    lo.TrangThaiLo = "HET_HAN";
                }

                phieuXuat.TongGiaTriVon = tongGiaTriVonHuy;
                _db.PhieuXuatKhos.Add(phieuXuat);
                await _db.SaveChangesAsync();

                var dsTonMoi = new List<(int MaBanh, int TonKhaDungMoi)>();
                foreach (var kvp in mapBanh.OrderBy(x => x.Key))
                {
                    var banh = kvp.Value;
                    int tonHopLeConLai = await _db.LoSanXuatBanhs
                        .Where(l => l.MaBanh == banh.MaBanh
                            && l.SlconLai > 0
                            && l.HanSuDung >= homNayVn
                            && l.TrangThaiLo != "DA_HUY"
                            && l.TrangThaiLo != "HET_HAN")
                        .SumAsync(l => (int?)l.SlconLai) ?? 0;

                    banh.TongTonKho = Math.Max(0, tonHopLeConLai);
                    dsTonMoi.Add((banh.MaBanh, banh.TongTonKho));
                }

                await _db.SaveChangesAsync();

                return new KetQuaXuatHuyLoQuaHan
                {
                    ThanhCong = true,
                    ThongBao = $"Đã lập phiếu {soPhieuXuat} xuất hủy {dsLoLocked.Count} lô quá hạn ({tongSoLuongHuy:N0} bánh, giá trị vốn {tongGiaTriVonHuy:N0} đ) và đồng bộ tồn kho!",
                    MaPx = phieuXuat.MaPx,
                    SoPhieuXuat = soPhieuXuat,
                    SoLoDaHuy = dsLoLocked.Count,
                    TongSoLuongHuy = tongSoLuongHuy,
                    TongGiaTriVonHuy = tongGiaTriVonHuy,
                    DanhSachTonKhoMoi = dsTonMoi
                };
            });
        }

        private async Task<string> SinhSoPhieuXuatHuyAsync(DateTime ngayVn)
        {
            string tienTo = $"PX-{ngayVn:yyyyMMdd}-";
            var dsCungNgay = await _db.PhieuXuatKhos
                .AsNoTracking()
                .Where(p => p.SoPhieuXuat.StartsWith(tienTo))
                .Select(p => p.SoPhieuXuat)
                .ToListAsync();

            int maxStt = 0;
            foreach (var ma in dsCungNgay)
            {
                if (int.TryParse(ma.Substring(tienTo.Length), out int so) && so > maxStt)
                {
                    maxStt = so;
                }
            }
            return $"{tienTo}{(maxStt + 1):D3}";
        }
    }
}
