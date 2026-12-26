using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Models.Entities;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.QuanTri
{
    /// <summary>
    /// Dịch vụ phân tích MIS &amp; DSS cho kho vận Nguyệt Cát ERP (0 thay đổi schema SQL Server):
    /// 1. Báo cáo Nhập - Xuất - Tồn theo kỳ với đối soát ngược đảm bảo TonDau + TongNhap - TongXuat == TonCuoi cho 100% mặt hàng.
    /// 2. Hệ hỗ trợ quyết định (DSS) gợi ý đặt nhập hàng tối thiểu dựa trên tốc độ bán 7 ngày, tồn khả dụng còn hạn và hàng chờ giao.
    /// </summary>
    public class DichVuBaoCaoKhoMisDss : DichVuCoSo, IDichVuBaoCaoKhoMisDss
    {
        private static readonly HashSet<string> _trangThaiDonKetThuc = new(StringComparer.OrdinalIgnoreCase)
        {
            "HOAN_TAT", "DA_GIAO", "DA_HUY", "HOAN_TIEN_TRA_HANG"
        };

        private static readonly HashSet<string> _trangThaiDotGiaoKetThuc = new(StringComparer.OrdinalIgnoreCase)
        {
            "HOAN_TAT", "DA_GIAO", "DA_GIAO_THANH_CONG", "DA_HUY"
        };

        public DichVuBaoCaoKhoMisDss(CSDLBanhTrungThuContext db) : base(db)
        {
        }

        public async Task<BaoCaoKhoMisDssViewModel> XayDungBaoCaoKhoMisDssAsync(
            string tab = "MIS",
            string loaiHang = "BANH",
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null,
            int soNgayDuTru = 5,
            string? tuKhoa = null,
            string locUuTien = "ALL")
        {
            DateOnly homNayVn = LayNgayHienTai();
            DateOnly den = denNgay ?? homNayVn;
            DateOnly tu = tuNgay ?? den.AddDays(-29);
            if (tu > den) (tu, den) = (den, tu);

            string tabChuan = string.Equals(tab?.Trim(), "DSS", StringComparison.OrdinalIgnoreCase) ? "DSS" : "MIS";
            string loaiChuan = string.Equals(loaiHang?.Trim(), "VO_HOP", StringComparison.OrdinalIgnoreCase) ? "VO_HOP" : "BANH";
            int soNgay = Math.Clamp(soNgayDuTru <= 0 ? 5 : soNgayDuTru, 1, 60);
            string tkChuan = ChuanHoaChuoi(tuKhoa);
            string uuTienChuan = ChuanHoaChuoi(locUuTien, "ALL").ToUpperInvariant();
            if (uuTienChuan is not ("KHAN_CAP" or "CAN_NHAP_SOM" or "AN_TOAN"))
            {
                uuTienChuan = "ALL";
            }

            DateTime mocDauKy = tu.ToDateTime(TimeOnly.MinValue);
            DateTime mocSauCuoiKy = den.AddDays(1).ToDateTime(TimeOnly.MinValue);
            DateTime moc7NgayBatDau = homNayVn.AddDays(-6).ToDateTime(TimeOnly.MinValue);
            DateTime moc7NgayKetThuc = homNayVn.AddDays(1).ToDateTime(TimeOnly.MinValue);
            DateOnly mocCanHan7Ngay = homNayVn.AddDays(7);

            // 1. Nạp dữ liệu gốc (Read-only AsNoTracking)
            var dsBanh = await _db.SanPhamBanhs
                .AsNoTracking()
                .Include(b => b.MaDmNavigation)
                .Include(b => b.MaThuongHieuNavigation)
                .Include(b => b.MaNccMacDinhNavigation)
                .Include(b => b.LoSanXuatBanhs)
                .OrderBy(b => b.MaBanh)
                .ToListAsync();

            var dsVoHop = await _db.MauVoHops
                .AsNoTracking()
                .OrderBy(v => v.MaVh)
                .ToListAsync();

            var dsNccHoatDong = await _db.NhaCungCaps
                .AsNoTracking()
                .Where(n => n.DangHoatDong)
                .OrderBy(n => n.MaNcc)
                .ToListAsync();

            var dsComboMap = await _db.ComboMauCoSans
                .AsNoTracking()
                .Include(c => c.ChiTietComboMaus)
                .ToDictionaryAsync(c => c.MaCb);

            var dsHopTcMap = await _db.HopQuaTuChons
                .AsNoTracking()
                .Include(h => h.ChiTietHopTuChons)
                .ToDictionaryAsync(h => h.MaHopTc);

            var dsCtNhap = await _db.ChiTietPhieuNhaps
                .AsNoTracking()
                .Include(ct => ct.MaPnNavigation)
                .Where(ct => ct.MaPnNavigation.TrangThai == "DA_NHAP_KHO")
                .ToListAsync();

            var dsCtXuat = await _db.ChiTietPhieuXuats
                .AsNoTracking()
                .Include(ct => ct.MaPxNavigation)
                .Where(ct => ct.MaPxNavigation.TrangThai == "HOAN_THANH")
                .ToListAsync();

            var dsCtKiem = await _db.ChiTietKiemKhos
                .AsNoTracking()
                .Include(ct => ct.MaPkkNavigation)
                .Where(ct => ct.MaPkkNavigation.TrangThai == "DA_CAN_BANG")
                .ToListAsync();

            var dsPhieuVoHop = await _db.PhieuKhoVoHops
                .AsNoTracking()
                .ToListAsync();

            var dsDonHang = await _db.DonHangs
                .AsNoTracking()
                .Include(d => d.ChiTietDonHangs)
                .Include(d => d.DotGiaoHangDaDiems)
                .ToListAsync();

            var dsNhatKy = await _db.NhatKyTruKhoDonHangs
                .AsNoTracking()
                .ToListAsync();

            var mapDonHang = dsDonHang.ToDictionary(d => d.MaDh);
            var nhatKyTheoDon = dsNhatKy.ToLookup(n => n.MaDh);

            // Nhà cung cấp gần nhất theo phiếu nhập cho từng bánh / vỏ hộp
            var nccGanNhatBanh = dsCtNhap
                .Where(ct => ct.MaPnNavigation.MaNcc.HasValue)
                .OrderByDescending(ct => ct.MaPnNavigation.NgayNhap)
                .ThenByDescending(ct => ct.MaPn)
                .GroupBy(ct => ct.MaSp)
                .ToDictionary(g => g.Key, g => g.First().MaPnNavigation.MaNcc!.Value);

            var nccGanNhatVo = dsPhieuVoHop
                .Where(p => p.LoaiGiaoDich == "NHAP_VO_HOP" && p.MaNcc.HasValue)
                .OrderByDescending(p => p.NgayGiaoDich)
                .ThenByDescending(p => p.MaPvh)
                .GroupBy(p => p.MaVh)
                .ToDictionary(g => g.Key, g => g.First().MaNcc!.Value);

            var mapNccById = dsNccHoatDong.ToDictionary(n => n.MaNcc);

            // 2. Gom biến động Bánh (MIS)
            var movBanh = new Dictionary<int, BoBienDongKho>();
            BoBienDongKho LayMovBanh(int maBanh)
            {
                if (!movBanh.TryGetValue(maBanh, out var m))
                {
                    m = new BoBienDongKho();
                    movBanh[maBanh] = m;
                }
                return m;
            }

            foreach (var ct in dsCtNhap)
            {
                var t = ct.MaPnNavigation.NgayNhap;
                var m = LayMovBanh(ct.MaSp);
                if (t >= mocDauKy && t < mocSauCuoiKy) m.NhapPhieuKy += ct.SoLuong;
                else if (t >= mocSauCuoiKy) m.NhapPhieuSau += ct.SoLuong;
            }

            foreach (var ct in dsCtKiem)
            {
                var t = ct.MaPkkNavigation.NgayKiem;
                var m = LayMovBanh(ct.MaSp);
                if (ct.SoLuongLech > 0)
                {
                    if (t >= mocDauKy && t < mocSauCuoiKy) m.NhapTangKy += ct.SoLuongLech;
                    else if (t >= mocSauCuoiKy) m.NhapTangSau += ct.SoLuongLech;
                }
                else if (ct.SoLuongLech < 0 && !ct.MaPkkNavigation.MaPxLienKet.HasValue)
                {
                    int slGiam = Math.Abs(ct.SoLuongLech);
                    if (t >= mocDauKy && t < mocSauCuoiKy) m.XuatGiamKy += slGiam;
                    else if (t >= mocSauCuoiKy) m.XuatGiamSau += slGiam;
                }
            }

            foreach (var ct in dsCtXuat)
            {
                var t = ct.MaPxNavigation.NgayXuat;
                var m = LayMovBanh(ct.MaSp);
                bool laKiemKho = string.Equals(ct.MaPxNavigation.LoaiXuat, "CHINH_LECH_KIEM_KHO", StringComparison.OrdinalIgnoreCase);
                if (laKiemKho)
                {
                    if (t >= mocDauKy && t < mocSauCuoiKy) m.XuatGiamKy += ct.SoLuongXuat;
                    else if (t >= mocSauCuoiKy) m.XuatGiamSau += ct.SoLuongXuat;
                }
                else
                {
                    if (t >= mocDauKy && t < mocSauCuoiKy) m.XuatHuyKy += ct.SoLuongXuat;
                    else if (t >= mocSauCuoiKy) m.XuatHuySau += ct.SoLuongXuat;
                }
            }

            // 3. Gom biến động Vỏ hộp (MIS)
            var movVo = new Dictionary<int, BoBienDongKho>();
            BoBienDongKho LayMovVo(int maVh)
            {
                if (!movVo.TryGetValue(maVh, out var m))
                {
                    m = new BoBienDongKho();
                    movVo[maVh] = m;
                }
                return m;
            }

            foreach (var p in dsPhieuVoHop)
            {
                var t = p.NgayGiaoDich;
                var m = LayMovVo(p.MaVh);
                if (string.Equals(p.LoaiGiaoDich, "NHAP_VO_HOP", StringComparison.OrdinalIgnoreCase))
                {
                    if (t >= mocDauKy && t < mocSauCuoiKy) m.NhapPhieuKy += p.SoLuong;
                    else if (t >= mocSauCuoiKy) m.NhapPhieuSau += p.SoLuong;
                }
                else if (string.Equals(p.LoaiGiaoDich, "XUAT_HUY_VO_HOP", StringComparison.OrdinalIgnoreCase))
                {
                    if (t >= mocDauKy && t < mocSauCuoiKy) m.XuatHuyKy += p.SoLuong;
                    else if (t >= mocSauCuoiKy) m.XuatHuySau += p.SoLuong;
                }
            }

            // Xuất bán & hoàn trả đơn hàng (từ NhatKyTruKhoDonHang + fallback ChiTietDonHang nếu đơn chưa có nhật ký)
            foreach (var dh in dsDonHang)
            {
                var nkDon = nhatKyTheoDon[dh.MaDh].ToList();
                var nkBanh = nkDon.Where(n => string.Equals(n.LoaiDoiTuong, "LO_BANH", StringComparison.OrdinalIgnoreCase) && n.MaBanh.HasValue).ToList();
                var nkVo = nkDon.Where(n => string.Equals(n.LoaiDoiTuong, "VO_HOP", StringComparison.OrdinalIgnoreCase) && n.MaVh.HasValue).ToList();
                DateTime tBan = dh.NgayDat;
                DateTime tHoan = dh.ThoiGianCapNhatCuoi ?? dh.NgayDat;

                if (nkBanh.Count > 0)
                {
                    foreach (var n in nkBanh)
                    {
                        var m = LayMovBanh(n.MaBanh!.Value);
                        if (tBan >= mocDauKy && tBan < mocSauCuoiKy) m.XuatBanKy += n.SoLuongDaTru;
                        else if (tBan >= mocSauCuoiKy) m.XuatBanSau += n.SoLuongDaTru;

                        if (n.DaHoanKho || dh.DaRollbackKho)
                        {
                            if (tHoan >= mocDauKy && tHoan < mocSauCuoiKy) m.NhapHoanKy += n.SoLuongDaTru;
                            else if (tHoan >= mocSauCuoiKy) m.NhapHoanSau += n.SoLuongDaTru;
                        }
                    }
                }
                else
                {
                    var banhFallback = TachSoLuongBanhTuChiTietDon(dh.ChiTietDonHangs, dsComboMap, dsHopTcMap);
                    foreach (var kv in banhFallback)
                    {
                        var m = LayMovBanh(kv.Key);
                        if (tBan >= mocDauKy && tBan < mocSauCuoiKy) m.XuatBanKy += kv.Value;
                        else if (tBan >= mocSauCuoiKy) m.XuatBanSau += kv.Value;

                        if (dh.DaRollbackKho)
                        {
                            if (tHoan >= mocDauKy && tHoan < mocSauCuoiKy) m.NhapHoanKy += kv.Value;
                            else if (tHoan >= mocSauCuoiKy) m.NhapHoanSau += kv.Value;
                        }
                    }
                }

                if (nkVo.Count > 0)
                {
                    foreach (var n in nkVo)
                    {
                        var m = LayMovVo(n.MaVh!.Value);
                        if (tBan >= mocDauKy && tBan < mocSauCuoiKy) m.XuatBanKy += n.SoLuongDaTru;
                        else if (tBan >= mocSauCuoiKy) m.XuatBanSau += n.SoLuongDaTru;

                        if (n.DaHoanKho || dh.DaRollbackKho)
                        {
                            if (tHoan >= mocDauKy && tHoan < mocSauCuoiKy) m.NhapHoanKy += n.SoLuongDaTru;
                            else if (tHoan >= mocSauCuoiKy) m.NhapHoanSau += n.SoLuongDaTru;
                        }
                    }
                }
                else
                {
                    var voFallback = TachSoLuongVoTuChiTietDon(dh.ChiTietDonHangs, dsComboMap, dsHopTcMap);
                    foreach (var kv in voFallback)
                    {
                        var m = LayMovVo(kv.Key);
                        if (tBan >= mocDauKy && tBan < mocSauCuoiKy) m.XuatBanKy += kv.Value;
                        else if (tBan >= mocSauCuoiKy) m.XuatBanSau += kv.Value;

                        if (dh.DaRollbackKho)
                        {
                            if (tHoan >= mocDauKy && tHoan < mocSauCuoiKy) m.NhapHoanKy += kv.Value;
                            else if (tHoan >= mocSauCuoiKy) m.NhapHoanSau += kv.Value;
                        }
                    }
                }
            }

            // 4. Dựng danh sách MIS Bánh & Vỏ hộp
            var dsMisBanh = new List<DongNhapXuatTonMisItem>(dsBanh.Count);
            int tongLoCanHan7 = 0;
            int tongLoQuaHanChoHuy = 0;

            foreach (var b in dsBanh)
            {
                var m = movBanh.GetValueOrDefault(b.MaBanh) ?? new BoBienDongKho();
                int tonHienTai = b.LoSanXuatBanhs.Count > 0
                    ? b.LoSanXuatBanhs.Where(l => !string.Equals(l.TrangThaiLo, "DA_HUY", StringComparison.OrdinalIgnoreCase)).Sum(l => Math.Max(0, l.SlconLai))
                    : Math.Max(0, b.TongTonKho);

                int tonKhaDung = b.TinhTonKhaDung(homNayVn);
                int tonCanHan = b.TinhTonCanHan(homNayVn, 7);
                int tonQuaHan = b.TinhTonQuaHanChoHuy(homNayVn);

                tongLoCanHan7 += b.LoSanXuatBanhs.Count(l => l.LaCanHan(homNayVn, 7));
                tongLoQuaHanChoHuy += b.LoSanXuatBanhs.Count(l => l.SlconLai > 0 && l.DaQuaHanSuDung(homNayVn));

                var (tonDau, tongNhap, tongXuat, tonCuoi, xuatGiamSauChinh) = DoiSoatNguoc(tonHienTai, m);

                dsMisBanh.Add(new DongNhapXuatTonMisItem
                {
                    MaDoiTuong = b.MaBanh,
                    LoaiDoiTuong = "BANH",
                    MaCode = b.MaSku,
                    TenHang = b.TenBanh,
                    NhomHang = b.MaDmNavigation?.TenDm ?? "Bánh Trung Thu",
                    ThuongHieu = b.ThuongHieu,
                    DonViTinh = string.IsNullOrWhiteSpace(b.DonViTinh) ? "Cái" : b.DonViTinh,
                    GiaVon = Math.Round(b.GiaVon, 0),
                    TonDau = tonDau,
                    TongNhap = tongNhap,
                    NhapTuPhieu = m.NhapPhieuKy,
                    NhapHoanDonHuy = m.NhapHoanKy,
                    NhapDieuChinhTang = m.NhapTangKy,
                    TongXuat = tongXuat,
                    XuatBanDonHang = m.XuatBanKy,
                    XuatKhoHuy = m.XuatHuyKy,
                    XuatDieuChinhGiam = xuatGiamSauChinh,
                    TonCuoi = tonCuoi,
                    TonHienTai = tonHienTai,
                    TonKhaDungConHan = tonKhaDung,
                    TonCanHan7Ngay = tonCanHan,
                    TonQuaHanChoHuy = tonQuaHan
                });
            }

            var dsMisVoHop = new List<DongNhapXuatTonMisItem>(dsVoHop.Count);
            foreach (var vh in dsVoHop)
            {
                var m = movVo.GetValueOrDefault(vh.MaVh) ?? new BoBienDongKho();
                int tonHienTai = Math.Max(0, vh.SltonKhoVo);
                var (tonDau, tongNhap, tongXuat, tonCuoi, xuatGiamSauChinh) = DoiSoatNguoc(tonHienTai, m);

                decimal giaVonVoThamChieu = dsPhieuVoHop
                    .Where(p => p.MaVh == vh.MaVh && p.LoaiGiaoDich == "NHAP_VO_HOP" && p.DonGiaNhap > 0)
                    .OrderByDescending(p => p.NgayGiaoDich)
                    .Select(p => Math.Round(p.DonGiaNhap, 0))
                    .FirstOrDefault();

                dsMisVoHop.Add(new DongNhapXuatTonMisItem
                {
                    MaDoiTuong = vh.MaVh,
                    LoaiDoiTuong = "VO_HOP",
                    MaCode = vh.MaCodeVh,
                    TenHang = vh.TenVoHop,
                    NhomHang = $"Khay {vh.SucChuaBanh} bánh",
                    ThuongHieu = "Bao bì Nguyệt Cát",
                    DonViTinh = "Vỏ hộp",
                    GiaVon = giaVonVoThamChieu,
                    TonDau = tonDau,
                    TongNhap = tongNhap,
                    NhapTuPhieu = m.NhapPhieuKy,
                    NhapHoanDonHuy = m.NhapHoanKy,
                    NhapDieuChinhTang = m.NhapTangKy,
                    TongXuat = tongXuat,
                    XuatBanDonHang = m.XuatBanKy,
                    XuatKhoHuy = m.XuatHuyKy,
                    XuatDieuChinhGiam = xuatGiamSauChinh,
                    TonCuoi = tonCuoi,
                    TonHienTai = tonHienTai,
                    TonKhaDungConHan = tonHienTai,
                    TonCanHan7Ngay = 0,
                    TonQuaHanChoHuy = 0
                });
            }

            // 5. Tính dữ liệu DSS (tốc độ bán 7 ngày + hàng chờ giao)
            var ban7NgayBanh = new Dictionary<int, int>();
            var ban7NgayVo = new Dictionary<int, int>();
            var choGiaoBanh = new Dictionary<int, int>();
            var choGiaoVo = new Dictionary<int, int>();

            foreach (var dh in dsDonHang)
            {
                bool biHuyHoacHoan = string.Equals(dh.TrangThaiDh, "DA_HUY", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(dh.TrangThaiDh, "HOAN_TIEN_TRA_HANG", StringComparison.OrdinalIgnoreCase)
                    || dh.DaRollbackKho;

                if (biHuyHoacHoan) continue;

                // Tốc độ bán 7 ngày gần nhất
                if (dh.NgayDat >= moc7NgayBatDau && dh.NgayDat < moc7NgayKetThuc)
                {
                    var nkDon = nhatKyTheoDon[dh.MaDh].Where(n => !n.DaHoanKho).ToList();
                    var nkBanh = nkDon.Where(n => string.Equals(n.LoaiDoiTuong, "LO_BANH", StringComparison.OrdinalIgnoreCase) && n.MaBanh.HasValue).ToList();
                    var nkVo = nkDon.Where(n => string.Equals(n.LoaiDoiTuong, "VO_HOP", StringComparison.OrdinalIgnoreCase) && n.MaVh.HasValue).ToList();

                    if (nkBanh.Count > 0)
                    {
                        foreach (var n in nkBanh)
                            ban7NgayBanh[n.MaBanh!.Value] = ban7NgayBanh.GetValueOrDefault(n.MaBanh.Value) + n.SoLuongDaTru;
                    }
                    else
                    {
                        foreach (var kv in TachSoLuongBanhTuChiTietDon(dh.ChiTietDonHangs, dsComboMap, dsHopTcMap))
                            ban7NgayBanh[kv.Key] = ban7NgayBanh.GetValueOrDefault(kv.Key) + kv.Value;
                    }

                    if (nkVo.Count > 0)
                    {
                        foreach (var n in nkVo)
                            ban7NgayVo[n.MaVh!.Value] = ban7NgayVo.GetValueOrDefault(n.MaVh.Value) + n.SoLuongDaTru;
                    }
                    else
                    {
                        foreach (var kv in TachSoLuongVoTuChiTietDon(dh.ChiTietDonHangs, dsComboMap, dsHopTcMap))
                            ban7NgayVo[kv.Key] = ban7NgayVo.GetValueOrDefault(kv.Key) + kv.Value;
                    }
                }

                // Lượng hàng đang chờ giao (chưa giao xong và chưa hủy)
                if (!_trangThaiDonKetThuc.Contains(dh.TrangThaiDh ?? string.Empty))
                {
                    var mapDotGiao = dh.DotGiaoHangDaDiems.ToDictionary(g => g.MaDotGh, g => g.TrangThaiGiao ?? string.Empty);
                    var ctChuaGiao = dh.ChiTietDonHangs
                        .Where(ct => !ct.MaDotGh.HasValue
                            || !mapDotGiao.TryGetValue(ct.MaDotGh.Value, out var ttDot)
                            || !_trangThaiDotGiaoKetThuc.Contains(ttDot))
                        .ToList();

                    if (ctChuaGiao.Count > 0)
                    {
                        foreach (var kv in TachSoLuongBanhTuChiTietDon(ctChuaGiao, dsComboMap, dsHopTcMap))
                            choGiaoBanh[kv.Key] = choGiaoBanh.GetValueOrDefault(kv.Key) + kv.Value;
                        foreach (var kv in TachSoLuongVoTuChiTietDon(ctChuaGiao, dsComboMap, dsHopTcMap))
                            choGiaoVo[kv.Key] = choGiaoVo.GetValueOrDefault(kv.Key) + kv.Value;
                    }
                }
            }

            var dsDssBanh = new List<DongGoiYNhapHangDssItem>();
            foreach (var b in dsBanh.Where(x => x.TrangThaiBan))
            {
                int tonKhaDung = b.TinhTonKhaDung(homNayVn);
                int tonQuaHan = b.TinhTonQuaHanChoHuy(homNayVn);
                int tongBan7 = ban7NgayBanh.GetValueOrDefault(b.MaBanh);
                decimal tocDo7 = tongBan7 / 7m;
                int dangChoGiao = choGiaoBanh.GetValueOrDefault(b.MaBanh);

                int tonToiThieu = (int)Math.Ceiling(Math.Max(10m, Math.Max(5m, tocDo7) * soNgay));
                int soLuongCanDat = Math.Max(0, (tonToiThieu + dangChoGiao) - tonKhaDung);
                decimal? soNgayConDu = tocDo7 > 0m ? Math.Round(tonKhaDung / tocDo7, 1) : null;

                var (maUuTien, nhanUuTien, lyDo) = PhanLoaiUuTienDss(tonKhaDung, dangChoGiao, tocDo7, soLuongCanDat, soNgayConDu);

                int? maNcc = b.MaNccMacDinh;
                if (!maNcc.HasValue && nccGanNhatBanh.TryGetValue(b.MaBanh, out int nccId)) maNcc = nccId;
                if (!maNcc.HasValue)
                {
                    maNcc = dsNccHoatDong.FirstOrDefault(n =>
                        !string.IsNullOrWhiteSpace(b.ThuongHieu)
                        && n.ThuongHieuCungCap.Contains(b.ThuongHieu, StringComparison.OrdinalIgnoreCase))?.MaNcc
                        ?? dsNccHoatDong.FirstOrDefault()?.MaNcc;
                }
                string tenNcc = maNcc.HasValue && mapNccById.TryGetValue(maNcc.Value, out var nccObj)
                    ? nccObj.TenNcc
                    : b.NhaCungCap;

                int slGoiYMoPhieu = Math.Max(20, soLuongCanDat);
                dsDssBanh.Add(new DongGoiYNhapHangDssItem
                {
                    MaDoiTuong = b.MaBanh,
                    LoaiDoiTuong = "BANH",
                    MaCode = b.MaSku,
                    TenHang = b.TenBanh,
                    ThuongHieu = b.ThuongHieu,
                    DonViTinh = string.IsNullOrWhiteSpace(b.DonViTinh) ? "Cái" : b.DonViTinh,
                    GiaVonThamChieu = Math.Round(b.GiaVon, 0),
                    MaNccChinh = maNcc,
                    TenNccChinh = tenNcc,
                    TonKhaDung = tonKhaDung,
                    TonQuaHanChoHuy = tonQuaHan,
                    TongBan7Ngay = tongBan7,
                    TocDoBan7Ngay = Math.Round(tocDo7, 2),
                    DangChoGiao = dangChoGiao,
                    SoNgayDuTru = soNgay,
                    TonToiThieuDeXuat = tonToiThieu,
                    SoLuongCanDat = soLuongCanDat,
                    SoNgayDuDoanConDu = soNgayConDu,
                    MaMucDoUuTien = maUuTien,
                    NhanMucDoUuTien = nhanUuTien,
                    LyDoUuTien = lyDo,
                    UrlTaoPhieuNhap = $"/Admin/NhapKhoAdmin/Index?taoPhieu=1&maSp={b.MaBanh}&maNcc={maNcc ?? 0}&soLuong={slGoiYMoPhieu}"
                });
            }

            var dsDssVoHop = new List<DongGoiYNhapHangDssItem>();
            foreach (var vh in dsVoHop.Where(x => x.TrangThai))
            {
                int tonKhaDung = Math.Max(0, vh.SltonKhoVo);
                int tongBan7 = ban7NgayVo.GetValueOrDefault(vh.MaVh);
                decimal tocDo7 = tongBan7 / 7m;
                int dangChoGiao = choGiaoVo.GetValueOrDefault(vh.MaVh);

                int tonToiThieu = (int)Math.Ceiling(Math.Max(10m, Math.Max(4m, tocDo7) * soNgay));
                int soLuongCanDat = Math.Max(0, (tonToiThieu + dangChoGiao) - tonKhaDung);
                decimal? soNgayConDu = tocDo7 > 0m ? Math.Round(tonKhaDung / tocDo7, 1) : null;

                var (maUuTien, nhanUuTien, lyDo) = PhanLoaiUuTienDss(tonKhaDung, dangChoGiao, tocDo7, soLuongCanDat, soNgayConDu);

                int? maNcc = nccGanNhatVo.TryGetValue(vh.MaVh, out int nccVoId) ? nccVoId : dsNccHoatDong.FirstOrDefault()?.MaNcc;
                string tenNcc = maNcc.HasValue && mapNccById.TryGetValue(maNcc.Value, out var nccObj)
                    ? nccObj.TenNcc
                    : "Nhà cung cấp bao bì";

                decimal giaVonVo = dsPhieuVoHop
                    .Where(p => p.MaVh == vh.MaVh && p.LoaiGiaoDich == "NHAP_VO_HOP" && p.DonGiaNhap > 0)
                    .OrderByDescending(p => p.NgayGiaoDich)
                    .Select(p => Math.Round(p.DonGiaNhap, 0))
                    .FirstOrDefault();

                int slGoiYMoPhieu = Math.Max(20, soLuongCanDat);
                dsDssVoHop.Add(new DongGoiYNhapHangDssItem
                {
                    MaDoiTuong = vh.MaVh,
                    LoaiDoiTuong = "VO_HOP",
                    MaCode = vh.MaCodeVh,
                    TenHang = vh.TenVoHop,
                    ThuongHieu = "Bao bì Nguyệt Cát",
                    DonViTinh = "Vỏ hộp",
                    GiaVonThamChieu = giaVonVo,
                    MaNccChinh = maNcc,
                    TenNccChinh = tenNcc,
                    TonKhaDung = tonKhaDung,
                    TonQuaHanChoHuy = 0,
                    TongBan7Ngay = tongBan7,
                    TocDoBan7Ngay = Math.Round(tocDo7, 2),
                    DangChoGiao = dangChoGiao,
                    SoNgayDuTru = soNgay,
                    TonToiThieuDeXuat = tonToiThieu,
                    SoLuongCanDat = soLuongCanDat,
                    SoNgayDuDoanConDu = soNgayConDu,
                    MaMucDoUuTien = maUuTien,
                    NhanMucDoUuTien = nhanUuTien,
                    LyDoUuTien = lyDo,
                    UrlTaoPhieuNhap = $"/Admin/VoHopAdmin/Index?taoPhieu=1&maVh={vh.MaVh}&maNcc={maNcc ?? 0}&soLuong={slGoiYMoPhieu}"
                });
            }

            // Áp dụng bộ lọc tìm kiếm & ưu tiên cho dữ liệu hiển thị (giữ đầy đủ KPI theo loại hàng đã chọn)
            var activeMisAll = loaiChuan == "VO_HOP" ? dsMisVoHop : dsMisBanh;
            var activeDssAll = (loaiChuan == "VO_HOP" ? dsDssVoHop : dsDssBanh)
                .OrderBy(x => ThuTuUuTien(x.MaMucDoUuTien))
                .ThenByDescending(x => x.SoLuongCanDat)
                .ThenBy(x => x.TonKhaDung)
                .ToList();

            if (!string.IsNullOrWhiteSpace(tkChuan))
            {
                dsMisBanh = dsMisBanh.Where(x => KhopTuKhoa(x.MaCode, x.TenHang, x.ThuongHieu, x.NhomHang, tkChuan)).ToList();
                dsMisVoHop = dsMisVoHop.Where(x => KhopTuKhoa(x.MaCode, x.TenHang, x.ThuongHieu, x.NhomHang, tkChuan)).ToList();
                dsDssBanh = dsDssBanh.Where(x => KhopTuKhoa(x.MaCode, x.TenHang, x.ThuongHieu, x.TenNccChinh, tkChuan)).ToList();
                dsDssVoHop = dsDssVoHop.Where(x => KhopTuKhoa(x.MaCode, x.TenHang, x.ThuongHieu, x.TenNccChinh, tkChuan)).ToList();
            }

            dsDssBanh = dsDssBanh
                .Where(x => uuTienChuan == "ALL" || x.MaMucDoUuTien == uuTienChuan)
                .OrderBy(x => ThuTuUuTien(x.MaMucDoUuTien))
                .ThenByDescending(x => x.SoLuongCanDat)
                .ThenBy(x => x.TonKhaDung)
                .ToList();

            dsDssVoHop = dsDssVoHop
                .Where(x => uuTienChuan == "ALL" || x.MaMucDoUuTien == uuTienChuan)
                .OrderBy(x => ThuTuUuTien(x.MaMucDoUuTien))
                .ThenByDescending(x => x.SoLuongCanDat)
                .ThenBy(x => x.TonKhaDung)
                .ToList();

            return new BaoCaoKhoMisDssViewModel
            {
                TabDangChon = tabChuan,
                LoaiHang = loaiChuan,
                TuNgay = tu,
                DenNgay = den,
                HomNayVn = homNayVn,
                SoNgayDuTru = soNgay,
                TuKhoa = tuKhoa,
                LocUuTien = uuTienChuan,

                KpiTongNhapKy = activeMisAll.Sum(x => x.TongNhap),
                KpiNhapPhieuKy = activeMisAll.Sum(x => x.NhapTuPhieu),
                KpiNhapHoanVaDieuChinhKy = activeMisAll.Sum(x => x.NhapHoanDonHuy + x.NhapDieuChinhTang),
                KpiTongXuatKy = activeMisAll.Sum(x => x.TongXuat),
                KpiXuatBanKy = activeMisAll.Sum(x => x.XuatBanDonHang),
                KpiXuatKhoHuyKy = activeMisAll.Sum(x => x.XuatKhoHuy + x.XuatDieuChinhGiam),
                KpiTonKhaDungHienTai = activeMisAll.Sum(x => x.TonKhaDungConHan),
                KpiGiaTriTonKhaDung = activeMisAll.Sum(x => x.TonKhaDungConHan * x.GiaVon),
                KpiSoLoCanHan7Ngay = tongLoCanHan7,
                KpiSoLoQuaHanChoHuy = tongLoQuaHanChoHuy,
                KpiTonQuaHanChoHuy = dsBanh.Sum(b => b.TinhTonQuaHanChoHuy(homNayVn)),

                DanhSachMisBanh = dsMisBanh,
                DanhSachMisVoHop = dsMisVoHop,
                DanhSachDssBanh = dsDssBanh,
                DanhSachDssVoHop = dsDssVoHop,

                SoMatHangKhanCap = activeDssAll.Count(x => x.MaMucDoUuTien == "KHAN_CAP"),
                SoMatHangCanNhapSom = activeDssAll.Count(x => x.MaMucDoUuTien == "CAN_NHAP_SOM"),
                SoMatHangAnToan = activeDssAll.Count(x => x.MaMucDoUuTien == "AN_TOAN"),
                TongSoLuongDeXuatDat = activeDssAll.Sum(x => x.SoLuongCanDat),
                TongChiPhiDuKienDat = activeDssAll.Sum(x => x.SoLuongCanDat * x.GiaVonThamChieu)
            };
        }

        public async Task<(byte[] NoiDung, string ContentType, string TenFile)> XuatCsvBaoCaoMisAsync(
            string loaiHang = "BANH",
            DateOnly? tuNgay = null,
            DateOnly? denNgay = null)
        {
            var vm = await XayDungBaoCaoKhoMisDssAsync("MIS", loaiHang, tuNgay, denNgay);
            string[] tieuDe =
            {
                "Mã hàng",
                "Tên mặt hàng",
                "Nhóm / Thương hiệu",
                "ĐVT",
                "Tồn đầu kỳ",
                "Nhập trong kỳ",
                "Nhập từ phiếu",
                "Hoàn trả / Điều chỉnh tăng",
                "Xuất trong kỳ",
                "Xuất bán đơn hàng",
                "Xuất kho / Xuất hủy",
                "Điều chỉnh giảm kiểm kho",
                "Tồn cuối kỳ",
                "Tồn khả dụng (còn hạn)",
                "Cận hạn (<= 7 ngày)",
                "Quá hạn chờ hủy"
            };

            var cacDong = vm.DanhSachMisHienThi.Select(x => new[]
            {
                x.MaCode,
                x.TenHang,
                $"{x.NhomHang} - {x.ThuongHieu}",
                x.DonViTinh,
                x.TonDau.ToString(),
                x.TongNhap.ToString(),
                x.NhapTuPhieu.ToString(),
                (x.NhapHoanDonHuy + x.NhapDieuChinhTang).ToString(),
                x.TongXuat.ToString(),
                x.XuatBanDonHang.ToString(),
                x.XuatKhoHuy.ToString(),
                x.XuatDieuChinhGiam.ToString(),
                x.TonCuoi.ToString(),
                x.TonKhaDungConHan.ToString(),
                x.TonCanHan7Ngay.ToString(),
                x.TonQuaHanChoHuy.ToString()
            }).ToList();

            string nhanLoai = vm.LoaiHang == "VO_HOP" ? "VoHop" : "BanhTrungThu";
            string tenFile = $"BaoCaoNhapXuatTon_{nhanLoai}_{vm.TuNgay:yyyyMMdd}_{vm.DenNgay:yyyyMMdd}.csv";
            byte[] noiDung = TienIchExcelCsv.TaoFileCsvUtf8Bom(tieuDe, cacDong);
            return (noiDung, "text/csv; charset=utf-8", tenFile);
        }

        private static (int TonDau, int TongNhap, int TongXuat, int TonCuoi, int XuatGiamSauChinh) DoiSoatNguoc(
            int tonHienTai,
            BoBienDongKho m)
        {
            int nhapSauKy = m.NhapPhieuSau + m.NhapHoanSau + m.NhapTangSau;
            int xuatSauKy = m.XuatBanSau + m.XuatHuySau + m.XuatGiamSau;
            int tonCuoi = Math.Max(0, tonHienTai - nhapSauKy + xuatSauKy);

            int tongNhap = m.NhapPhieuKy + m.NhapHoanKy + m.NhapTangKy;
            int xuatGiamKy = m.XuatGiamKy;
            int tongXuat = m.XuatBanKy + m.XuatHuyKy + xuatGiamKy;

            int tonDauRaw = tonCuoi - tongNhap + tongXuat;
            int tonDau;
            if (tonDauRaw < 0)
            {
                int lechLichSu = -tonDauRaw;
                xuatGiamKy += lechLichSu;
                tongXuat = m.XuatBanKy + m.XuatHuyKy + xuatGiamKy;
                tonDau = 0;
            }
            else
            {
                tonDau = tonDauRaw;
            }

            return (tonDau, tongNhap, tongXuat, tonCuoi, xuatGiamKy);
        }

        private static Dictionary<int, int> TachSoLuongBanhTuChiTietDon(
            IEnumerable<ChiTietDonHang> chiTiets,
            Dictionary<int, ComboMauCoSan> dsComboMap,
            Dictionary<int, HopQuaTuChon> dsHopTcMap)
        {
            var res = new Dictionary<int, int>();
            foreach (var ct in chiTiets)
            {
                int sl = Math.Max(0, ct.SoLuong);
                if (sl <= 0) continue;

                if (ct.LoaiSanPham == 1 && ct.MaBanh.HasValue)
                {
                    res[ct.MaBanh.Value] = res.GetValueOrDefault(ct.MaBanh.Value) + sl;
                }
                else if (ct.LoaiSanPham == 2 && ct.MaCb.HasValue && dsComboMap.TryGetValue(ct.MaCb.Value, out var combo))
                {
                    foreach (var cbItem in combo.ChiTietComboMaus)
                    {
                        res[cbItem.MaBanh] = res.GetValueOrDefault(cbItem.MaBanh) + (cbItem.SoLuong * sl);
                    }
                }
                else if (ct.LoaiSanPham == 3 && ct.MaHopTc.HasValue && dsHopTcMap.TryGetValue(ct.MaHopTc.Value, out var hop))
                {
                    foreach (var hopItem in hop.ChiTietHopTuChons)
                    {
                        res[hopItem.MaBanh] = res.GetValueOrDefault(hopItem.MaBanh) + sl;
                    }
                }
            }
            return res;
        }

        private static Dictionary<int, int> TachSoLuongVoTuChiTietDon(
            IEnumerable<ChiTietDonHang> chiTiets,
            Dictionary<int, ComboMauCoSan> dsComboMap,
            Dictionary<int, HopQuaTuChon> dsHopTcMap)
        {
            var res = new Dictionary<int, int>();
            foreach (var ct in chiTiets)
            {
                int sl = Math.Max(0, ct.SoLuong);
                if (sl <= 0) continue;

                if (ct.LoaiSanPham == 2 && ct.MaCb.HasValue && dsComboMap.TryGetValue(ct.MaCb.Value, out var combo))
                {
                    res[combo.MaVh] = res.GetValueOrDefault(combo.MaVh) + sl;
                }
                else if (ct.LoaiSanPham == 3 && ct.MaHopTc.HasValue && dsHopTcMap.TryGetValue(ct.MaHopTc.Value, out var hop))
                {
                    res[hop.MaVh] = res.GetValueOrDefault(hop.MaVh) + sl;
                }
            }
            return res;
        }

        private static (string Ma, string Nhan, string LyDo) PhanLoaiUuTienDss(
            int tonKhaDung,
            int dangChoGiao,
            decimal tocDoBan7Ngay,
            int soLuongCanDat,
            decimal? soNgayConDu)
        {
            if (tonKhaDung <= 0)
            {
                return ("KHAN_CAP", "Khẩn cấp", "Hết hàng khả dụng còn hạn");
            }
            if (tonKhaDung < dangChoGiao)
            {
                return ("KHAN_CAP", "Khẩn cấp", $"Tồn khả dụng ({tonKhaDung}) không đủ cho đơn chờ giao ({dangChoGiao})");
            }
            if (tocDoBan7Ngay > 0m && (tonKhaDung / tocDoBan7Ngay) < 2m)
            {
                return ("KHAN_CAP", "Khẩn cấp", $"Dự kiến cạn hàng sau {(soNgayConDu ?? 0m):0.#} ngày");
            }
            if (soLuongCanDat > 0)
            {
                return ("CAN_NHAP_SOM", "Cần nhập sớm", "Thấp hơn định mức tối thiểu đề xuất");
            }
            return ("AN_TOAN", "An toàn", "Đủ tồn kho đáp ứng định mức dự trữ");
        }

        private static int ThuTuUuTien(string maUuTien) => maUuTien switch
        {
            "KHAN_CAP" => 0,
            "CAN_NHAP_SOM" => 1,
            _ => 2
        };

        private static bool KhopTuKhoa(string? c1, string? c2, string? c3, string? c4, string tuKhoa)
        {
            return (c1?.Contains(tuKhoa, StringComparison.OrdinalIgnoreCase) ?? false)
                || (c2?.Contains(tuKhoa, StringComparison.OrdinalIgnoreCase) ?? false)
                || (c3?.Contains(tuKhoa, StringComparison.OrdinalIgnoreCase) ?? false)
                || (c4?.Contains(tuKhoa, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        private sealed class BoBienDongKho
        {
            public int NhapPhieuKy { get; set; }
            public int NhapPhieuSau { get; set; }
            public int NhapHoanKy { get; set; }
            public int NhapHoanSau { get; set; }
            public int NhapTangKy { get; set; }
            public int NhapTangSau { get; set; }
            public int XuatBanKy { get; set; }
            public int XuatBanSau { get; set; }
            public int XuatHuyKy { get; set; }
            public int XuatHuySau { get; set; }
            public int XuatGiamKy { get; set; }
            public int XuatGiamSau { get; set; }
        }
    }
}
