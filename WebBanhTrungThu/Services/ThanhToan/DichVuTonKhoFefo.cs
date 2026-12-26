using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Models.Entities;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.Services.TaiKhoan;
using GioHang = WebBanhTrungThu.Models.Entities.GioHang;

namespace WebBanhTrungThu.Services.ThanhToan
{
    /// <summary>
    /// Dịch vụ chuyên trách kiểm tra tồn kho thực tế, trừ kho theo lô LoSanXuatBanh (thuật toán FEFO)
    /// và Rollback hoàn kho khi đơn QR MoMo quá hạn 15 phút.
    /// </summary>
    public class DichVuTonKhoFefo : DichVuCoSo, IDichVuTonKhoFefo
    {
        public DichVuTonKhoFefo(CSDLBanhTrungThuContext context) : base(context)
        {
        }

        /// <summary>
        /// Kiểm tra chi tiết từng loại bánh lẻ, combo và bánh trong hộp tự phối đối chiếu với tổng tồn kho khả dụng
        /// (SlconLai > 0 &amp;&amp; HanSuDung &gt;= homNayVn &amp;&amp; TrangThaiLo != "DA_HUY" / "HET_HAN") trong bảng LoSanXuatBanh.
        /// Trả về danh sách tên các bánh bị thiếu (nếu có).
        /// </summary>
        public async Task<KetQuaKiemTraTonKhoGioHang> KiemTraTonKhoGioHangAsync(Models.Entities.GioHang gioHang)
        {
            var ketQua = new KetQuaKiemTraTonKhoGioHang();
            DateOnly homNay = LayNgayHienTai();

            var nhuCauBanh = new Dictionary<int, (string TenBanh, int SoLuongCan, int TonKhoThucTe)>();
            var nhuCauVoHop = new Dictionary<int, (string TenVoHop, int SoLuongCan, int TonKhoThucTe)>();

            async Task<int> TinhTonKhoLoConHanAsync(SanPhamBanh banh)
            {
                var cacLo = banh.LoSanXuatBanhs;
                if (cacLo == null || !cacLo.Any())
                {
                    cacLo = await _context.LoSanXuatBanhs
                        .AsNoTracking()
                        .Where(l => l.MaBanh == banh.MaBanh)
                        .ToListAsync();
                }

                if (cacLo.Any())
                {
                    int tonLo = cacLo
                        .Where(l => l.ConKhaDungBan(homNay))
                        .Sum(l => l.SlconLai);
                    return Math.Max(0, Math.Min(Math.Max(0, banh.TongTonKho), tonLo));
                }
                return Math.Max(0, banh.TongTonKho);
            }

            foreach (var ct in gioHang.ChiTietGioHangs)
            {
                if (ct.LoaiSanPham == 1 && ct.MaBanhNavigation != null)
                {
                    var b = ct.MaBanhNavigation;
                    int ton = await TinhTonKhoLoConHanAsync(b);
                    int slCu = nhuCauBanh.ContainsKey(b.MaBanh) ? nhuCauBanh[b.MaBanh].SoLuongCan : 0;
                    nhuCauBanh[b.MaBanh] = (b.TenBanh, slCu + ct.SoLuong, ton);
                }
                else if (ct.LoaiSanPham == 2 && ct.MaCbNavigation != null)
                {
                    if (ct.MaCbNavigation.MaVhNavigation != null)
                    {
                        var vh = ct.MaCbNavigation.MaVhNavigation;
                        int slVoCu = nhuCauVoHop.ContainsKey(vh.MaVh) ? nhuCauVoHop[vh.MaVh].SoLuongCan : 0;
                        nhuCauVoHop[vh.MaVh] = (vh.TenVoHop, slVoCu + ct.SoLuong, Math.Max(0, vh.SltonKhoVo));
                    }
                    foreach (var ctCb in ct.MaCbNavigation.ChiTietComboMaus)
                    {
                        if (ctCb.MaBanhNavigation != null)
                        {
                            var b = ctCb.MaBanhNavigation;
                            int ton = await TinhTonKhoLoConHanAsync(b);
                            int slCu = nhuCauBanh.ContainsKey(b.MaBanh) ? nhuCauBanh[b.MaBanh].SoLuongCan : 0;
                            nhuCauBanh[b.MaBanh] = (b.TenBanh, slCu + (ctCb.SoLuong * ct.SoLuong), ton);
                        }
                    }
                }
                else if (ct.LoaiSanPham == 3 && ct.MaHopTcNavigation != null)
                {
                    if (ct.MaHopTcNavigation.MaVhNavigation != null)
                    {
                        var vh = ct.MaHopTcNavigation.MaVhNavigation;
                        int slVoCu = nhuCauVoHop.ContainsKey(vh.MaVh) ? nhuCauVoHop[vh.MaVh].SoLuongCan : 0;
                        nhuCauVoHop[vh.MaVh] = (vh.TenVoHop, slVoCu + ct.SoLuong, Math.Max(0, vh.SltonKhoVo));
                    }
                    foreach (var ctHop in ct.MaHopTcNavigation.ChiTietHopTuChons)
                    {
                        if (ctHop.MaBanhNavigation != null)
                        {
                            var b = ctHop.MaBanhNavigation;
                            int ton = await TinhTonKhoLoConHanAsync(b);
                            int slCu = nhuCauBanh.ContainsKey(b.MaBanh) ? nhuCauBanh[b.MaBanh].SoLuongCan : 0;
                            nhuCauBanh[b.MaBanh] = (b.TenBanh, slCu + ct.SoLuong, ton);
                        }
                    }
                }
            }

            foreach (var itemBanh in nhuCauBanh.Values)
            {
                if (itemBanh.TonKhoThucTe < itemBanh.SoLuongCan)
                {
                    ketQua.DanhSachTenBanhThieu.Add(itemBanh.TenBanh);
                    string msg = $"Rất tiếc! Sản phẩm {itemBanh.TenBanh} trong giỏ quà của Quý khách vừa hết hàng hoặc không còn đủ số lượng tại kho (cần {itemBanh.SoLuongCan}, kho còn {itemBanh.TonKhoThucTe}). Nguyệt Cát chân thành xin lỗi Quý khách vì sự bất tiện này. Vui lòng điều chỉnh lại số lượng hoặc chọn vị bánh khác.";
                    ketQua.DanhSachCanhBao.Add(msg);
                    ketQua.ThongBaoChiTiet ??= $"Rất tiếc! Sản phẩm {itemBanh.TenBanh} trong giỏ quà của Quý khách vừa hết hàng hoặc không còn đủ số lượng tại kho. Nguyệt Cát chân thành xin lỗi Quý khách vì sự bất tiện này. Vui lòng điều chỉnh lại số lượng hoặc chọn vị bánh khác.";
                }
            }

            foreach (var itemVo in nhuCauVoHop.Values)
            {
                if (itemVo.TonKhoThucTe < itemVo.SoLuongCan)
                {
                    ketQua.DanhSachTenBanhThieu.Add(itemVo.TenVoHop);
                    string msg = $"Rất tiếc! Mẫu vỏ hộp {itemVo.TenVoHop} trong giỏ quà của Quý khách vừa hết hàng hoặc không còn đủ số lượng tại kho (cần {itemVo.SoLuongCan}, kho còn {itemVo.TonKhoThucTe}). Nguyệt Cát chân thành xin lỗi Quý khách vì sự bất tiện này. Vui lòng điều chỉnh lại số lượng hoặc chọn mẫu hộp khác.";
                    ketQua.DanhSachCanhBao.Add(msg);
                    ketQua.ThongBaoChiTiet ??= $"Rất tiếc! Sản phẩm {itemVo.TenVoHop} trong giỏ quà của Quý khách vừa hết hàng hoặc không còn đủ số lượng tại kho. Nguyệt Cát chân thành xin lỗi Quý khách vì sự bất tiện này. Vui lòng điều chỉnh lại số lượng hoặc chọn vị bánh khác.";
                }
            }

            return ketQua;
        }

        /// <summary>
        /// Thực thi trừ kho theo nguyên tắc FEFO (lô hết hạn trước trừ trước) cho một mã bánh cụ thể.
        /// </summary>
        public async Task<List<NhatKyTruLoFefo>> TruTonKhoFefoAsync(
            int maBanh,
            int soLuongCanTru,
            List<NhatKyTruLoFefo>? danhSachLoDaTru = null)
        {
            danhSachLoDaTru ??= new List<NhatKyTruLoFefo>();
            if (soLuongCanTru <= 0) return danhSachLoDaTru;

            var banh = await _context.SanPhamBanhs
                .FromSqlRaw("SELECT * FROM dbo.SanPhamBanh WITH (UPDLOCK, ROWLOCK) WHERE MaBanh = {0}", maBanh)
                .FirstOrDefaultAsync();

            if (banh == null) return danhSachLoDaTru;

            if (_context.Entry(banh).State == EntityState.Unchanged)
            {
                await _context.Entry(banh).ReloadAsync();
            }

            var cacLoLocked = await _context.LoSanXuatBanhs
                .FromSqlRaw(
                    "SELECT * FROM dbo.LoSanXuatBanh WITH (UPDLOCK, ROWLOCK) WHERE MaBanh = {0} AND SLConLai > 0 AND TrangThaiLo NOT IN ('DA_HUY', 'HET_HAN') ORDER BY MaBanh ASC, HanSuDung ASC, MaLo ASC",
                    maBanh)
                .ToListAsync();

            foreach (var lo in cacLoLocked)
            {
                if (_context.Entry(lo).State == EntityState.Unchanged)
                {
                    await _context.Entry(lo).ReloadAsync();
                }
            }

            DateOnly homNay = LayNgayHienTai();
            bool coLoBatKy = cacLoLocked.Count > 0
                || await _context.LoSanXuatBanhs.AsNoTracking().AnyAsync(l => l.MaBanh == maBanh);

            var cacLoHopLe = cacLoLocked
                .Where(l => l.ConKhaDungBan(homNay))
                .OrderBy(l => l.HanSuDung)
                .ThenBy(l => l.MaLo)
                .ToList();

            int tonQuaHanBiKhoa = cacLoLocked
                .Where(l => l.SlconLai > 0 && l.DaQuaHanSuDung(homNay))
                .Sum(l => l.SlconLai);

            int tonLoKhaDung = cacLoHopLe.Sum(l => l.SlconLai);
            int tonKhaDung = coLoBatKy
                ? Math.Max(0, Math.Min(Math.Max(0, banh.TongTonKho), tonLoKhaDung))
                : Math.Max(0, banh.TongTonKho);

            if (tonKhaDung < soLuongCanTru)
            {
                int tonConLai = Math.Max(0, tonKhaDung);
                string msg;
                if (tonQuaHanBiKhoa > 0)
                {
                    msg = $"Sản phẩm {banh.TenBanh} chỉ còn {tonConLai} bánh khả dụng còn hạn (cần {soLuongCanTru}; {tonQuaHanBiKhoa} bánh quá hạn đã bị khóa xuất bán).";
                }
                else
                {
                    msg = tonConLai == 0
                        ? $"Sản phẩm {banh.TenBanh} chỉ còn 0 cái (vừa được máy POS khác bán hết)."
                        : $"Sản phẩm {banh.TenBanh} chỉ còn {tonConLai} cái (cần {soLuongCanTru}, vừa được máy POS khác cập nhật).";
                }
                throw new TonKhoKhongDuException(msg, banh.TenBanh, tonConLai, soLuongCanTru, maBanh: banh.MaBanh);
            }

            int conPhaiTru = soLuongCanTru;
            foreach (var lo in cacLoHopLe)
            {
                if (conPhaiTru <= 0) break;
                int slTruLoNay = Math.Min(lo.SlconLai, conPhaiTru);
                if (slTruLoNay > 0)
                {
                    lo.SlconLai -= slTruLoNay;
                    conPhaiTru -= slTruLoNay;

                    var daCo = danhSachLoDaTru.FirstOrDefault(x => x.MaLo == lo.MaLo && x.MaBanh == banh.MaBanh);
                    if (daCo != null)
                    {
                        daCo.SoLuongDaTru += slTruLoNay;
                    }
                    else
                    {
                        danhSachLoDaTru.Add(new NhatKyTruLoFefo
                        {
                            MaLo = lo.MaLo,
                            MaBanh = banh.MaBanh,
                            SoLuongDaTru = slTruLoNay
                        });
                    }
                }
            }

            banh.TongTonKho = Math.Max(0, banh.TongTonKho - soLuongCanTru);

            return danhSachLoDaTru;
        }

        /// <summary>
        /// Trừ tồn kho mẫu vỏ hộp quà và ghi nhận nhật ký phục vụ Rollback khi quá hạn thanh toán.
        /// </summary>
        public async Task<List<NhatKyTruVoHop>> TruTonKhoVoHopAsync(
            int maVh,
            int soLuongCanTru,
            List<NhatKyTruVoHop>? danhSachVoHopDaTru = null)
        {
            danhSachVoHopDaTru ??= new List<NhatKyTruVoHop>();
            if (soLuongCanTru <= 0) return danhSachVoHopDaTru;

            var voHop = await _context.MauVoHops
                .FromSqlRaw("SELECT * FROM dbo.MauVoHop WITH (UPDLOCK, ROWLOCK) WHERE MaVH = {0}", maVh)
                .FirstOrDefaultAsync();

            if (voHop == null) return danhSachVoHopDaTru;

            if (_context.Entry(voHop).State == EntityState.Unchanged)
            {
                await _context.Entry(voHop).ReloadAsync();
            }

            if (voHop.SltonKhoVo < soLuongCanTru)
            {
                int tonConLai = Math.Max(0, voHop.SltonKhoVo);
                string msg = $"Mẫu vỏ hộp {voHop.TenVoHop} chỉ còn {tonConLai} vỏ (cần {soLuongCanTru}, vừa được máy POS khác bán).";
                throw new TonKhoKhongDuException(msg, voHop.TenVoHop, tonConLai, soLuongCanTru, maVh: voHop.MaVh);
            }

            voHop.SltonKhoVo -= soLuongCanTru;

            var daCo = danhSachVoHopDaTru.FirstOrDefault(x => x.MaVh == voHop.MaVh);
            if (daCo != null)
            {
                daCo.SoLuongDaTru += soLuongCanTru;
            }
            else
            {
                danhSachVoHopDaTru.Add(new NhatKyTruVoHop
                {
                    MaVh = voHop.MaVh,
                    SoLuongDaTru = soLuongCanTru
                });
            }

            return danhSachVoHopDaTru;
        }

        private async Task HoanNhapLoFefoAsync(int maBanh, int soLuongHoan, int? maLoUuTien = null)
        {
            if (soLuongHoan <= 0) return;

            var banh = await _context.SanPhamBanhs.FirstOrDefaultAsync(b => b.MaBanh == maBanh);
            if (banh != null)
            {
                banh.TongTonKho += soLuongHoan;
            }

            DateOnly homNayVn = LayNgayHienTai();
            LoSanXuatBanh? lo = null;
            if (maLoUuTien.HasValue)
            {
                lo = await _context.LoSanXuatBanhs.FirstOrDefaultAsync(l =>
                    l.MaLo == maLoUuTien.Value
                    && l.MaBanh == maBanh
                    && l.HanSuDung >= homNayVn
                    && l.TrangThaiLo != "DA_HUY"
                    && l.TrangThaiLo != "HET_HAN");
            }

            lo ??= await _context.LoSanXuatBanhs
                .Where(l => l.MaBanh == maBanh
                         && l.HanSuDung >= homNayVn
                         && l.TrangThaiLo != "DA_HUY"
                         && l.TrangThaiLo != "HET_HAN"
                         && (l.TrangThaiLo == "DANG_BAN" || l.TrangThaiLo == "SAP_HET_HAN"))
                .OrderBy(l => l.TrangThaiLo == "DANG_BAN" ? 0 : 1)
                .ThenByDescending(l => l.HanSuDung)
                .FirstOrDefaultAsync();

            lo ??= await _context.LoSanXuatBanhs
                .Where(l => l.MaBanh == maBanh
                         && l.HanSuDung >= homNayVn
                         && l.TrangThaiLo != "DA_HUY"
                         && l.TrangThaiLo != "HET_HAN")
                .OrderByDescending(l => l.HanSuDung)
                .FirstOrDefaultAsync();

            if (lo != null)
            {
                lo.SlconLai += soLuongHoan;
            }
        }

        /// <summary>
        /// Hoàn trả toàn bộ tồn kho bánh theo lô FEFO và vỏ hộp cho 3 loại sản phẩm (Bánh lẻ, Combo, Hộp tự chọn)
        /// vào DbContext hiện tại mà không tự mở Transaction hay gọi SaveChangesAsync.
        /// </summary>
        public async Task HoanTraTonKhoTheoDonAsync(DonHang donHang)
        {
            if (donHang.DaRollbackKho)
            {
                return;
            }

            var nhatKyDb = await _context.NhatKyTruKhoDonHangs
                .Where(n => n.MaDh == donHang.MaDh && !n.DaHoanKho)
                .ToListAsync();

            var nhatKyLoDb = nhatKyDb
                .Where(n => n.LoaiDoiTuong == "LO_BANH" && n.MaBanh.HasValue)
                .ToList();
            var nhatKyVoDb = nhatKyDb
                .Where(n => n.LoaiDoiTuong == "VO_HOP" && n.MaVh.HasValue)
                .ToList();

            if (nhatKyLoDb.Count > 0 || nhatKyVoDb.Count > 0)
            {
                foreach (var nkLo in nhatKyLoDb)
                {
                    await HoanNhapLoFefoAsync(nkLo.MaBanh!.Value, nkLo.SoLuongDaTru, nkLo.MaLo);
                    nkLo.DaHoanKho = true;
                }

                if (nhatKyVoDb.Count > 0)
                {
                    foreach (var nkVo in nhatKyVoDb)
                    {
                        var vo = await _context.MauVoHops.FirstOrDefaultAsync(v => v.MaVh == nkVo.MaVh!.Value);
                        if (vo != null)
                        {
                            vo.SltonKhoVo += nkVo.SoLuongDaTru;
                        }
                        nkVo.DaHoanKho = true;
                    }
                }
                else
                {
                    var chiTietsVo = donHang.ChiTietDonHangs != null && donHang.ChiTietDonHangs.Any()
                        ? donHang.ChiTietDonHangs.ToList()
                        : await _context.ChiTietDonHangs.Where(c => c.MaDh == donHang.MaDh).ToListAsync();

                    foreach (var ct in chiTietsVo)
                    {
                        if (ct.LoaiSanPham == 2 && ct.MaCb.HasValue)
                        {
                            var maVh = await _context.ComboMauCoSans.AsNoTracking()
                                .Where(c => c.MaCb == ct.MaCb.Value)
                                .Select(c => (int?)c.MaVh)
                                .FirstOrDefaultAsync();
                            if (maVh.HasValue)
                            {
                                var vo = await _context.MauVoHops.FirstOrDefaultAsync(v => v.MaVh == maVh.Value);
                                if (vo != null) vo.SltonKhoVo += ct.SoLuong;
                            }
                        }
                        else if (ct.LoaiSanPham == 3 && ct.MaHopTc.HasValue)
                        {
                            var maVh = await _context.HopQuaTuChons.AsNoTracking()
                                .Where(h => h.MaHopTc == ct.MaHopTc.Value)
                                .Select(h => (int?)h.MaVh)
                                .FirstOrDefaultAsync();
                            if (maVh.HasValue)
                            {
                                var vo = await _context.MauVoHops.FirstOrDefaultAsync(v => v.MaVh == maVh.Value);
                                if (vo != null) vo.SltonKhoVo += ct.SoLuong;
                            }
                        }
                    }
                }

                donHang.DaRollbackKho = true;
                return;
            }

            var chiTiets = donHang.ChiTietDonHangs != null && donHang.ChiTietDonHangs.Any()
                ? donHang.ChiTietDonHangs.ToList()
                : await _context.ChiTietDonHangs.Where(c => c.MaDh == donHang.MaDh).ToListAsync();

            foreach (var ct in chiTiets)
            {
                if (ct.LoaiSanPham == 1 && ct.MaBanh.HasValue)
                {
                    await HoanNhapLoFefoAsync(ct.MaBanh.Value, ct.SoLuong);
                }
                else if (ct.LoaiSanPham == 2 && ct.MaCb.HasValue)
                {
                    var combo = await _context.ComboMauCoSans
                        .Include(c => c.ChiTietComboMaus)
                        .FirstOrDefaultAsync(c => c.MaCb == ct.MaCb.Value);

                    if (combo != null)
                    {
                        var vo = await _context.MauVoHops.FirstOrDefaultAsync(v => v.MaVh == combo.MaVh);
                        if (vo != null)
                        {
                            vo.SltonKhoVo += ct.SoLuong;
                        }
                        foreach (var ctcb in combo.ChiTietComboMaus)
                        {
                            await HoanNhapLoFefoAsync(ctcb.MaBanh, ctcb.SoLuong * ct.SoLuong);
                        }
                    }
                }
                else if (ct.LoaiSanPham == 3 && ct.MaHopTc.HasValue)
                {
                    var hopTc = await _context.HopQuaTuChons
                        .Include(h => h.ChiTietHopTuChons)
                        .FirstOrDefaultAsync(h => h.MaHopTc == ct.MaHopTc.Value);

                    if (hopTc != null)
                    {
                        var vo = await _context.MauVoHops.FirstOrDefaultAsync(v => v.MaVh == hopTc.MaVh);
                        if (vo != null)
                        {
                            vo.SltonKhoVo += ct.SoLuong;
                        }
                        foreach (var cth in hopTc.ChiTietHopTuChons)
                        {
                            await HoanNhapLoFefoAsync(cth.MaBanh, ct.SoLuong);
                        }
                    }
                }
            }

            donHang.DaRollbackKho = true;
        }

        /// <summary>
        /// Hoàn trả tồn kho về đúng từng lô sản xuất FEFO và mẫu vỏ hộp khi đơn QR MoMo quá hạn 15 phút,
        /// đảm bảo chạy an toàn bên trong Database Transaction (ThucThiTrongGiaoDichAsync / BeginTransactionAsync).
        /// </summary>
        public async Task HoanTraTonKhoRollbackAsync(DonHang donHang)
        {
            if (donHang.TrangThaiDh == "DA_HUY" && (donHang.TrangThaiTt == "HET_HAN_HUY" || donHang.TrangThaiTt == "HET_HAN_15P"))
            {
                return;
            }

            await ThucThiTrongGiaoDichAsync(async () =>
            {
                await HoanTraTonKhoTheoDonAsync(donHang);

                donHang.TrangThaiDh = "DA_HUY";
                donHang.TrangThaiTt = "HET_HAN_HUY";
                donHang.LyDoHuy = "Tự động hủy do quá thời hạn 15 phút chuyển khoản QR";
                donHang.DaRollbackKho = true;

                var cacDotGiao = donHang.DotGiaoHangDaDiems != null && donHang.DotGiaoHangDaDiems.Any()
                    ? donHang.DotGiaoHangDaDiems.ToList()
                    : await _context.DotGiaoHangDaDiems.Where(g => g.MaDh == donHang.MaDh).ToListAsync();

                foreach (var dot in cacDotGiao)
                {
                    dot.TrangThaiGiao = "DA_HUY";
                }

                NguoiDung? ndHoan = null;
                if (donHang.MaNd.HasValue && donHang.SoDiemDaDung > 0 && !donHang.DaHoanDiemKhiHuy)
                {
                    ndHoan = await _context.NguoiDungs.FindAsync(donHang.MaNd.Value);
                    if (ndHoan != null)
                    {
                        ndHoan.DiemTichLuy += donHang.SoDiemDaDung;
                    }
                    donHang.DaHoanDiemKhiHuy = true;
                }

                await _context.SaveChangesAsync();

                if (ndHoan != null)
                {
                    var (hangVipMoi, _, _, _) = await DichVuHoiVien.TinhThongTinHangVipAsync(_context, ndHoan.MaNd, ndHoan.DiemTichLuy);
                    ndHoan.HangTv = hangVipMoi;
                    await _context.SaveChangesAsync();
                }
            });
        }
    }
}

namespace WebBanhTrungThu.Services
{
    public class TonKhoKhongDuException : Exception
    {
        public int? MaBanh { get; }
        public int? MaVh { get; }
        public string TenSanPham { get; }
        public int TonKhoHienTai { get; }
        public int SoLuongCan { get; }

        public TonKhoKhongDuException(
            string message,
            string tenSanPham,
            int tonKhoHienTai,
            int soLuongCan,
            int? maBanh = null,
            int? maVh = null) : base(message)
        {
            TenSanPham = tenSanPham;
            TonKhoHienTai = tonKhoHienTai;
            SoLuongCan = soLuongCan;
            MaBanh = maBanh;
            MaVh = maVh;
        }
    }

    public class KetQuaKiemTraTonKhoGioHang
    {
        public bool HopLe => DanhSachTenBanhThieu.Count == 0 && DanhSachCanhBao.Count == 0;
        public string? TenSanPhamThieu => DanhSachTenBanhThieu.FirstOrDefault();
        public string? ThongBaoChiTiet { get; set; }
        public List<string> DanhSachTenBanhThieu { get; set; } = new();
        public List<string> DanhSachCanhBao { get; set; } = new();
    }
}
