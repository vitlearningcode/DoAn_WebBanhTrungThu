using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Models.Entities;
using WebBanhTrungThu.Services.CoSo;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.ViewModels;

namespace WebBanhTrungThu.Services.QuanTri
{
    public class DichVuHrm : DichVuCoSo, IDichVuHrm
    {
        private static readonly HashSet<string> _mauHopLe = new(StringComparer.OrdinalIgnoreCase)
        {
            "blue", "green", "amber", "purple"
        };

        private static readonly HashSet<string> _loaiLuongHopLe = new(StringComparer.OrdinalIgnoreCase)
        {
            "THEO_CA", "THEO_GIO", "CO_DINH"
        };

        private static readonly string[] _tenThuNgan =
        {
            "Chủ nhật", "Thứ hai", "Thứ ba", "Thứ tư", "Thứ năm", "Thứ sáu", "Thứ bảy"
        };

        public DichVuHrm(CSDLBanhTrungThuContext db) : base(db)
        {
        }

        public async Task<LichLamViecTrangViewModel> XayDungTrangLichLamViecAsync(
            DateOnly? ngayMoc,
            string cheDo = "NHAN_VIEN",
            string? tuKhoa = null)
        {
            var homNay = LayNgayHienTai();
            var moc = ngayMoc ?? homNay;
            var dauTuan = LayThuHaiCuaTuan(moc);
            var cuoiTuan = dauTuan.AddDays(6);

            string cheDoChuan = string.Equals(cheDo, "CA_LAM", StringComparison.OrdinalIgnoreCase)
                ? "CA_LAM"
                : "NHAN_VIEN";

            string tkChuan = ChuanHoaChuoi(tuKhoa);

            var dsNgay = Enumerable.Range(0, 7)
                .Select(i =>
                {
                    var d = dauTuan.AddDays(i);
                    string thu = _tenThuNgan[(int)d.DayOfWeek];
                    return new NgayTrongTuanItem
                    {
                        Ngay = d,
                        TenThuNgan = $"{thu} {d:dd}",
                        TenThuDayDu = $"{thu}, {d:dd/MM/yyyy}",
                        LaHomNay = d == homNay
                    };
                })
                .ToList();

            var dsCaHoatDong = await _db.CaLamViecs
                .AsNoTracking()
                .Where(c => c.DangHoatDong)
                .OrderBy(c => c.GioBatDau)
                .ThenBy(c => c.MaCa)
                .ToListAsync();

            var dsNhanVienHoatDong = await _db.HoSoNhanViens
                .AsNoTracking()
                .Include(h => h.MaNdNavigation)
                .Include(h => h.ThietLapLuongNv)
                .Where(h => h.TrangThaiLamViec == "DANG_LAM_VIEC" && h.MaNdNavigation.TrangThai)
                .OrderBy(h => h.MaCodeNv)
                .ToListAsync();

            var dsLichTuan = await _db.LichLamViecs
                .AsNoTracking()
                .Include(l => l.MaCaNavigation)
                .Include(l => l.MaNvNavigation)
                    .ThenInclude(h => h.MaNdNavigation)
                .Where(l => l.NgayLam >= dauTuan && l.NgayLam <= cuoiTuan)
                .OrderBy(l => l.MaCaNavigation.GioBatDau)
                .ThenBy(l => l.MaNvNavigation.MaCodeNv)
                .ToListAsync();

            var dsNhanVienLoc = dsNhanVienHoatDong.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(tkChuan))
            {
                dsNhanVienLoc = dsNhanVienLoc.Where(n =>
                    n.MaCodeNv.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || (n.MaNdNavigation?.HoTen ?? string.Empty).Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || (n.ChucVu ?? string.Empty).Contains(tkChuan, StringComparison.OrdinalIgnoreCase));
            }

            var lichTheoNv = dsLichTuan.ToLookup(l => l.MaNv);
            var dongTheoNhanVien = new List<DongLichNhanVienViewModel>();
            decimal tongLuongTuan = 0m;

            foreach (var nv in dsNhanVienLoc)
            {
                var cacLichCuaNv = lichTheoNv[nv.MaNv].ToList();
                var caTheoNgay = new Dictionary<DateOnly, List<OAssignCaItemViewModel>>();
                foreach (var ng in dsNgay)
                {
                    caTheoNgay[ng.Ngay] = cacLichCuaNv
                        .Where(l => l.NgayLam == ng.Ngay)
                        .Select(l => ChuyenSangOAssign(l))
                        .ToList();
                }

                var tll = nv.ThietLapLuongNv;
                decimal luongDuKien = 0m;
                if (tll != null)
                {
                    luongDuKien = TinhLuongDuKienTuan(tll, cacLichCuaNv);
                }

                tongLuongTuan += luongDuKien;
                dongTheoNhanVien.Add(new DongLichNhanVienViewModel
                {
                    MaNv = nv.MaNv,
                    MaCodeNv = nv.MaCodeNv,
                    HoTen = nv.MaNdNavigation?.HoTen ?? nv.MaCodeNv,
                    ChucVu = nv.ChucVu,
                    DaThietLapLuong = tll != null,
                    LoaiLuong = tll?.LoaiLuong ?? string.Empty,
                    LuongDuKienTuan = luongDuKien,
                    SoCaTrongTuan = cacLichCuaNv.Count,
                    TongGioTuan = cacLichCuaNv.Sum(x => x.MaCaNavigation.SoGioCong),
                    CaTheoNgay = caTheoNgay
                });
            }

            var dsLichChoCa = string.IsNullOrWhiteSpace(tkChuan)
                ? dsLichTuan
                : dsLichTuan.Where(l =>
                    l.MaNvNavigation.MaCodeNv.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || (l.MaNvNavigation.MaNdNavigation?.HoTen ?? string.Empty).Contains(tkChuan, StringComparison.OrdinalIgnoreCase)).ToList();

            var lichTheoCa = dsLichChoCa.ToLookup(l => l.MaCa);
            var dongTheoCa = dsCaHoatDong.Select(ca =>
            {
                var cacLichCuaCa = lichTheoCa[ca.MaCa].ToList();
                var nvTheoNgay = new Dictionary<DateOnly, List<OAssignCaItemViewModel>>();
                foreach (var ng in dsNgay)
                {
                    nvTheoNgay[ng.Ngay] = cacLichCuaCa
                        .Where(l => l.NgayLam == ng.Ngay)
                        .Select(l => ChuyenSangOAssign(l))
                        .ToList();
                }

                return new DongLichTheoCaViewModel
                {
                    MaCa = ca.MaCa,
                    TenCa = ca.TenCa,
                    KhungGio = $"{ca.GioBatDau:HH\\:mm} - {ca.GioKetThuc:HH\\:mm}",
                    SoGioCong = ca.SoGioCong,
                    MauHienThi = ChuanHoaMau(ca.MauHienThi),
                    HeSoLuong = ca.HeSoLuong,
                    TongLuotPhanCa = cacLichCuaCa.Count,
                    NhanVienTheoNgay = nvTheoNgay
                };
            }).ToList();

            var ngayGiuaTuan = dauTuan.AddDays(3);
            int soTuanIso = ISOWeek.GetWeekOfYear(dauTuan.ToDateTime(TimeOnly.MinValue));

            return new LichLamViecTrangViewModel
            {
                NgayMoc = moc,
                DauTuan = dauTuan,
                CuoiTuan = cuoiTuan,
                SoTuanTrongNam = soTuanIso,
                ThangHienThi = ngayGiuaTuan.Month,
                NamHienThi = ngayGiuaTuan.Year,
                CheDoXem = cheDoChuan,
                TuKhoa = tuKhoa,
                TongLuongDuKienTuan = tongLuongTuan,
                TongSoCaTrongTuan = dsLichTuan.Count,
                DanhSachNgay = dsNgay,
                DanhSachCaHoatDong = dsCaHoatDong.Select(c => new CaLamViecNganGonViewModel
                {
                    MaCa = c.MaCa,
                    TenCa = c.TenCa,
                    GioBatDau = c.GioBatDau.ToString("HH:mm"),
                    GioKetThuc = c.GioKetThuc.ToString("HH:mm"),
                    SoGioCong = c.SoGioCong,
                    MauHienThi = ChuanHoaMau(c.MauHienThi),
                    HeSoLuong = c.HeSoLuong
                }).ToList(),
                DanhSachNhanVienHoatDong = dsNhanVienHoatDong.Select(n => new NhanVienLuaChonItem
                {
                    MaNv = n.MaNv,
                    MaCodeNv = n.MaCodeNv,
                    HoTen = n.MaNdNavigation?.HoTen ?? n.MaCodeNv,
                    ChucVu = n.ChucVu
                }).ToList(),
                DongTheoNhanVien = dongTheoNhanVien,
                DongTheoCa = dongTheoCa
            };
        }

        public async Task<(bool Ok, string ThongBao, int SoLichDaThem)> ThemLichLamViecAsync(
            ThemLichLamViecRequest req,
            int? maNdLap)
        {
            if (req.MaNv <= 0)
            {
                return (false, "Vui lòng chọn nhân viên cần xếp ca.", 0);
            }

            if (!DateOnly.TryParseExact(req.NgayLam?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var ngayGoc))
            {
                return (false, "Ngày làm việc không hợp lệ.", 0);
            }

            var dsMaCa = (req.DanhSachMaCa ?? new List<int>())
                .Where(id => id > 0)
                .Distinct()
                .ToList();
            if (dsMaCa.Count == 0)
            {
                return (false, "Vui lòng chọn ít nhất 1 ca làm việc.", 0);
            }

            var dsMaNv = new List<int> { req.MaNv };
            if (req.DanhSachMaNvKhac != null && req.DanhSachMaNvKhac.Count > 0)
            {
                dsMaNv.AddRange(req.DanhSachMaNvKhac.Where(id => id > 0));
            }
            dsMaNv = dsMaNv.Distinct().ToList();

            var dsMaNvHopLe = await _db.HoSoNhanViens
                .AsNoTracking()
                .Where(h => dsMaNv.Contains(h.MaNv))
                .Select(h => h.MaNv)
                .ToListAsync();
            if (dsMaNvHopLe.Count == 0)
            {
                return (false, "Không tìm thấy hồ sơ nhân viên hợp lệ.", 0);
            }

            var dsMaCaHopLe = await _db.CaLamViecs
                .AsNoTracking()
                .Where(c => dsMaCa.Contains(c.MaCa) && c.DangHoatDong)
                .Select(c => c.MaCa)
                .ToListAsync();
            if (dsMaCaHopLe.Count == 0)
            {
                return (false, "Các ca làm việc được chọn không còn hoạt động.", 0);
            }

            int soTuan = req.LapLaiHangTuan ? 4 : 1;
            var dsNgay = Enumerable.Range(0, soTuan)
                .Select(t => ngayGoc.AddDays(t * 7))
                .ToList();

            string? ghiChuChuan = string.IsNullOrWhiteSpace(req.GhiChu) ? null : req.GhiChu.Trim();
            if (ghiChuChuan != null && ghiChuChuan.Length > 300)
            {
                ghiChuChuan = ghiChuChuan[..300];
            }

            int soDaThem = 0;
            int soBoQua = 0;

            await ThucThiTrongGiaoDichAsync(async () =>
            {
                var lichDaCo = await _db.LichLamViecs
                    .AsNoTracking()
                    .Where(l => dsMaNvHopLe.Contains(l.MaNv) && dsMaCaHopLe.Contains(l.MaCa) && dsNgay.Contains(l.NgayLam))
                    .Select(l => new { l.MaNv, l.MaCa, l.NgayLam })
                    .ToListAsync();

                var setDaCo = lichDaCo
                    .Select(x => (x.MaNv, x.MaCa, x.NgayLam))
                    .ToHashSet();

                var thoiDiemTao = LayThoiGianHeThong();
                var dsThemMoi = new List<LichLamViec>();

                foreach (var maNv in dsMaNvHopLe)
                {
                    foreach (var ngay in dsNgay)
                    {
                        foreach (var maCa in dsMaCaHopLe)
                        {
                            if (setDaCo.Contains((maNv, maCa, ngay)))
                            {
                                soBoQua++;
                                continue;
                            }

                            dsThemMoi.Add(new LichLamViec
                            {
                                MaNv = maNv,
                                MaCa = maCa,
                                NgayLam = ngay,
                                LapLaiHangTuan = req.LapLaiHangTuan,
                                GhiChu = ghiChuChuan,
                                MaNdLap = maNdLap,
                                NgayTao = thoiDiemTao
                            });
                            setDaCo.Add((maNv, maCa, ngay));
                        }
                    }
                }

                if (dsThemMoi.Count > 0)
                {
                    _db.LichLamViecs.AddRange(dsThemMoi);
                    await _db.SaveChangesAsync();
                    soDaThem = dsThemMoi.Count;
                }
            });

            if (soDaThem == 0)
            {
                return (true, "Các ca được chọn đã tồn tại trong lịch làm việc, không phát sinh trùng lặp.", 0);
            }

            string tb = soBoQua > 0
                ? $"Đã thêm {soDaThem} lịch làm việc (bỏ qua {soBoQua} ca đã tồn tại)."
                : $"Đã thêm thành công {soDaThem} lịch làm việc.";
            return (true, tb, soDaThem);
        }

        public async Task<(bool Ok, string ThongBao)> XoaLichLamViecAsync(int maLich)
        {
            var lich = await _db.LichLamViecs.FirstOrDefaultAsync(l => l.MaLich == maLich);
            if (lich == null)
            {
                return (false, "Không tìm thấy ca làm việc cần xóa.");
            }

            _db.LichLamViecs.Remove(lich);
            await _db.SaveChangesAsync();
            return (true, "Đã xóa ca làm việc khỏi lịch tuần.");
        }

        public async Task<(byte[] NoiDung, string TenFile)> XuatExcelLichLamViecAsync(DateOnly? ngayMoc)
        {
            var vm = await XayDungTrangLichLamViecAsync(ngayMoc, "NHAN_VIEN", null);

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("LichLamViec");

            ws.Cell(1, 1).Value = $"LỊCH LÀM VIỆC TUẦN {vm.SoTuanTrongNam} (THÁNG {vm.ThangHienThi}/{vm.NamHienThi})";
            ws.Range(1, 1, 1, 11).Merge();
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(2, 1).Value = $"Từ ngày {vm.DauTuan:dd/MM/yyyy} đến {vm.CuoiTuan:dd/MM/yyyy}";
            ws.Range(2, 1, 2, 11).Merge();
            ws.Cell(2, 1).Style.Font.Italic = true;
            ws.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int headerRow = 4;
            ws.Cell(headerRow, 1).Value = "Mã NV";
            ws.Cell(headerRow, 2).Value = "Họ tên nhân viên";
            for (int i = 0; i < vm.DanhSachNgay.Count; i++)
            {
                ws.Cell(headerRow, 3 + i).Value = vm.DanhSachNgay[i].TenThuNgan;
            }
            ws.Cell(headerRow, 10).Value = "Tổng ca";
            ws.Cell(headerRow, 11).Value = "Lương dự kiến (VNĐ)";

            var headerRange = ws.Range(headerRow, 1, headerRow, 11);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0070F4");
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int r = headerRow + 1;
            foreach (var row in vm.DongTheoNhanVien)
            {
                ws.Cell(r, 1).Value = row.MaCodeNv;
                ws.Cell(r, 2).Value = row.HoTen;
                for (int i = 0; i < vm.DanhSachNgay.Count; i++)
                {
                    var ngay = vm.DanhSachNgay[i].Ngay;
                    var cacCa = row.CaTheoNgay.TryGetValue(ngay, out var list) ? list : new List<OAssignCaItemViewModel>();
                    ws.Cell(r, 3 + i).Value = string.Join("\n", cacCa.Select(c => $"{c.TenCa} ({c.KhungGio})"));
                    ws.Cell(r, 3 + i).Style.Alignment.WrapText = true;
                }
                ws.Cell(r, 10).Value = row.SoCaTrongTuan;
                ws.Cell(r, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(r, 11).Value = row.DaThietLapLuong ? row.LuongDuKienTuan : 0m;
                ws.Cell(r, 11).Style.NumberFormat.Format = "#,##0";
                r++;
            }

            ws.Cell(r, 1).Value = "TỔNG CỘNG";
            ws.Range(r, 1, r, 9).Merge();
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 10).Value = vm.TongSoCaTrongTuan;
            ws.Cell(r, 10).Style.Font.Bold = true;
            ws.Cell(r, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(r, 11).Value = vm.TongLuongDuKienTuan;
            ws.Cell(r, 11).Style.Font.Bold = true;
            ws.Cell(r, 11).Style.NumberFormat.Format = "#,##0";

            ws.Range(headerRow, 1, r, 11).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            ws.Range(headerRow, 1, r, 11).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            string tenFile = $"LichLamViec_Tuan{vm.SoTuanTrongNam}_{vm.DauTuan:yyyyMMdd}.xlsx";
            return (ms.ToArray(), tenFile);
        }

        public async Task<ThietLapNhanVienViewModel> XayDungTrangThietLapAsync(string muc = "khoitao")
        {
            string mucChuan = (muc ?? "khoitao").Trim().ToLowerInvariant();
            if (mucChuan != "khoitao" && mucChuan != "ca" && mucChuan != "luong" && mucChuan != "chamcong")
            {
                mucChuan = "khoitao";
            }

            var homNay = LayNgayHienTai();
            var dauTuan = LayThuHaiCuaTuan(homNay);
            var cuoiTuan = dauTuan.AddDays(6);

            var dsHoSo = await _db.HoSoNhanViens
                .AsNoTracking()
                .Include(h => h.MaNdNavigation)
                .Include(h => h.ThietLapLuongNv)
                .OrderBy(h => h.MaCodeNv)
                .ToListAsync();

            var dsHoSoHoatDong = dsHoSo
                .Where(h => h.TrangThaiLamViec == "DANG_LAM_VIEC" && h.MaNdNavigation.TrangThai)
                .ToList();

            var dsCa = await _db.CaLamViecs
                .AsNoTracking()
                .OrderBy(c => c.GioBatDau)
                .ThenBy(c => c.MaCa)
                .ToListAsync();

            var demLichTheoCa = await _db.LichLamViecs
                .AsNoTracking()
                .GroupBy(l => l.MaCa)
                .Select(g => new { g.Key, Dem = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Dem);

            var soNvCoLichTuanNay = await _db.LichLamViecs
                .AsNoTracking()
                .Where(l => l.NgayLam >= dauTuan && l.NgayLam <= cuoiTuan)
                .Select(l => l.MaNv)
                .Distinct()
                .CountAsync();

            var soBangLuong = await _db.BangLuongs.AsNoTracking().CountAsync();

            return new ThietLapNhanVienViewModel
            {
                MucDangChon = mucChuan,
                TongNhanVien = dsHoSo.Count,
                SoNhanVienDangLam = dsHoSoHoatDong.Count,
                SoCaLamViec = dsCa.Count,
                SoCaDangHoatDong = dsCa.Count(c => c.DangHoatDong),
                SoNhanVienCoLichTuanNay = soNvCoLichTuanNay,
                SoNhanVienDaThietLapLuong = dsHoSoHoatDong.Count(h => h.ThietLapLuongNv != null),
                SoBangLuong = soBangLuong,
                DanhSachCa = dsCa.Select(c => new CaLamViecItemViewModel
                {
                    MaCa = c.MaCa,
                    TenCa = c.TenCa,
                    GioBatDau = c.GioBatDau.ToString("HH:mm"),
                    GioKetThuc = c.GioKetThuc.ToString("HH:mm"),
                    SoGioCong = c.SoGioCong,
                    MauHienThi = ChuanHoaMau(c.MauHienThi),
                    HeSoLuong = c.HeSoLuong,
                    DangHoatDong = c.DangHoatDong,
                    SoLuotDaXep = demLichTheoCa.TryGetValue(c.MaCa, out var dem) ? dem : 0
                }).ToList(),
                DanhSachLuongNv = dsHoSoHoatDong.Select(h =>
                {
                    var tll = h.ThietLapLuongNv;
                    return new ThietLapLuongNvItemViewModel
                    {
                        MaNv = h.MaNv,
                        MaCodeNv = h.MaCodeNv,
                        HoTen = h.MaNdNavigation?.HoTen ?? h.MaCodeNv,
                        ChucVu = h.ChucVu,
                        ChiNhanh = h.ChiNhanh,
                        DaThietLap = tll != null,
                        LoaiLuong = tll?.LoaiLuong ?? "THEO_CA",
                        MucLuong = tll?.MucLuong ?? 0m,
                        PhanTramHoaHongPos = tll?.PhanTramHoaHongPos ?? 0m,
                        PhuCap = tll?.PhuCap ?? 0m,
                        GhiChu = tll?.GhiChu,
                        NgayCapNhat = tll?.NgayCapNhat
                    };
                }).ToList()
            };
        }

        public async Task<(bool Ok, string ThongBao)> LuuCaLamViecAsync(LuuCaLamViecRequest req)
        {
            string tenCa = ChuanHoaChuoi(req.TenCa);
            if (string.IsNullOrWhiteSpace(tenCa))
            {
                return (false, "Tên ca làm việc không được để trống.");
            }
            if (tenCa.Length > 100)
            {
                tenCa = tenCa[..100];
            }

            if (!TimeOnly.TryParseExact(req.GioBatDau?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gioBd)
                && !TimeOnly.TryParse(req.GioBatDau?.Trim(), CultureInfo.InvariantCulture, out gioBd))
            {
                return (false, "Giờ bắt đầu không hợp lệ (định dạng HH:mm).");
            }

            if (!TimeOnly.TryParseExact(req.GioKetThuc?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gioKt)
                && !TimeOnly.TryParse(req.GioKetThuc?.Trim(), CultureInfo.InvariantCulture, out gioKt))
            {
                return (false, "Giờ kết thúc không hợp lệ (định dạng HH:mm).");
            }

            if (req.SoGioCong <= 0 || req.SoGioCong > 24)
            {
                return (false, "Số giờ công phải lớn hơn 0 và không quá 24 giờ.");
            }

            if (req.HeSoLuong <= 0 || req.HeSoLuong > 10)
            {
                return (false, "Hệ số lương phải lớn hơn 0 và không quá 10.");
            }

            string mau = ChuanHoaMau(req.MauHienThi);

            if (req.MaCa <= 0)
            {
                _db.CaLamViecs.Add(new CaLamViec
                {
                    TenCa = tenCa,
                    GioBatDau = gioBd,
                    GioKetThuc = gioKt,
                    SoGioCong = Math.Round(req.SoGioCong, 2),
                    MauHienThi = mau,
                    HeSoLuong = Math.Round(req.HeSoLuong, 2),
                    DangHoatDong = req.DangHoatDong
                });
                await _db.SaveChangesAsync();
                return (true, $"Đã tạo ca làm việc \"{tenCa}\".");
            }

            var ca = await _db.CaLamViecs.FirstOrDefaultAsync(c => c.MaCa == req.MaCa);
            if (ca == null)
            {
                return (false, "Không tìm thấy ca làm việc cần cập nhật.");
            }

            ca.TenCa = tenCa;
            ca.GioBatDau = gioBd;
            ca.GioKetThuc = gioKt;
            ca.SoGioCong = Math.Round(req.SoGioCong, 2);
            ca.MauHienThi = mau;
            ca.HeSoLuong = Math.Round(req.HeSoLuong, 2);
            ca.DangHoatDong = req.DangHoatDong;
            await _db.SaveChangesAsync();
            return (true, $"Đã cập nhật ca làm việc \"{tenCa}\".");
        }

        public async Task<(bool Ok, string ThongBao)> ChuyenTrangThaiCaAsync(int maCa)
        {
            var ca = await _db.CaLamViecs.FirstOrDefaultAsync(c => c.MaCa == maCa);
            if (ca == null)
            {
                return (false, "Không tìm thấy ca làm việc.");
            }

            ca.DangHoatDong = !ca.DangHoatDong;
            await _db.SaveChangesAsync();
            string tt = ca.DangHoatDong ? "kích hoạt lại" : "tạm ngừng";
            return (true, $"Đã {tt} ca làm việc \"{ca.TenCa}\".");
        }

        public async Task<(bool Ok, string ThongBao)> LuuThietLapLuongAsync(LuuThietLapLuongRequest req)
        {
            var nv = await _db.HoSoNhanViens
                .AsNoTracking()
                .Include(h => h.MaNdNavigation)
                .FirstOrDefaultAsync(h => h.MaNv == req.MaNv);
            if (nv == null)
            {
                return (false, "Không tìm thấy hồ sơ nhân viên.");
            }

            string loai = (req.LoaiLuong ?? "THEO_CA").Trim().ToUpperInvariant();
            if (!_loaiLuongHopLe.Contains(loai))
            {
                return (false, "Hình thức tính lương không hợp lệ.");
            }

            if (req.MucLuong < 0 || req.PhuCap < 0)
            {
                return (false, "Mức lương và phụ cấp không được âm.");
            }

            if (req.PhanTramHoaHongPos < 0 || req.PhanTramHoaHongPos > 100)
            {
                return (false, "Phần trăm hoa hồng POS phải từ 0 đến 100%.");
            }

            string? ghiChu = string.IsNullOrWhiteSpace(req.GhiChu) ? null : req.GhiChu.Trim();
            if (ghiChu != null && ghiChu.Length > 300)
            {
                ghiChu = ghiChu[..300];
            }

            var tll = await _db.ThietLapLuongNvs.FirstOrDefaultAsync(x => x.MaNv == req.MaNv);
            if (tll == null)
            {
                tll = new ThietLapLuongNv
                {
                    MaNv = req.MaNv,
                    LoaiLuong = loai,
                    MucLuong = Math.Round(req.MucLuong, 2),
                    PhanTramHoaHongPos = Math.Round(req.PhanTramHoaHongPos, 2),
                    PhuCap = Math.Round(req.PhuCap, 2),
                    GhiChu = ghiChu,
                    NgayCapNhat = LayThoiGianHeThong()
                };
                _db.ThietLapLuongNvs.Add(tll);
            }
            else
            {
                tll.LoaiLuong = loai;
                tll.MucLuong = Math.Round(req.MucLuong, 2);
                tll.PhanTramHoaHongPos = Math.Round(req.PhanTramHoaHongPos, 2);
                tll.PhuCap = Math.Round(req.PhuCap, 2);
                tll.GhiChu = ghiChu;
                tll.NgayCapNhat = LayThoiGianHeThong();
            }

            await _db.SaveChangesAsync();
            return (true, $"Đã lưu thiết lập lương cho nhân viên {nv.MaNdNavigation?.HoTen ?? nv.MaCodeNv}.");
        }

        public async Task<BangLuongTrangViewModel> XayDungTrangBangLuongAsync()
        {
            var homNay = LayNgayHienTai();
            var dauTuan = LayThuHaiCuaTuan(homNay);
            var cuoiTuan = dauTuan.AddDays(6);

            var dsBang = await _db.BangLuongs
                .AsNoTracking()
                .Include(b => b.ChiTietBangLuongs)
                .OrderByDescending(b => b.NgayTao)
                .ThenByDescending(b => b.MaBl)
                .ToListAsync();

            var soNvDangLam = await _db.HoSoNhanViens
                .AsNoTracking()
                .Include(h => h.MaNdNavigation)
                .CountAsync(h => h.TrangThaiLamViec == "DANG_LAM_VIEC" && h.MaNdNavigation.TrangThai);

            var soNvCoLuong = await _db.ThietLapLuongNvs
                .AsNoTracking()
                .Include(t => t.MaNvNavigation)
                    .ThenInclude(h => h.MaNdNavigation)
                .CountAsync(t => t.MaNvNavigation.TrangThaiLamViec == "DANG_LAM_VIEC" && t.MaNvNavigation.MaNdNavigation.TrangThai);

            var soLichTuanNay = await _db.LichLamViecs
                .AsNoTracking()
                .CountAsync(l => l.NgayLam >= dauTuan && l.NgayLam <= cuoiTuan);

            return new BangLuongTrangViewModel
            {
                TongBangLuong = dsBang.Count,
                SoTamTinh = dsBang.Count(b => b.TrangThai == "TAM_TINH"),
                SoDaChot = dsBang.Count(b => b.TrangThai == "DA_CHOT"),
                SoDaChi = dsBang.Count(b => b.TrangThai == "DA_CHI"),
                TongQuyLuongDaChi = dsBang.Where(b => b.TrangThai == "DA_CHI").Sum(b => b.TongQuyLuong),
                SoNhanVienDaThietLapLuong = soNvCoLuong,
                SoNhanVienDangLam = soNvDangLam,
                SoLichTuanNay = soLichTuanNay,
                DanhSachBangLuong = dsBang.Select(b => new BangLuongItemViewModel
                {
                    MaBl = b.MaBl,
                    MaCodeBl = b.MaCodeBl,
                    TenBangLuong = b.TenBangLuong,
                    TuNgay = b.TuNgay,
                    DenNgay = b.DenNgay,
                    TongQuyLuong = b.TongQuyLuong,
                    TrangThai = b.TrangThai,
                    SoNhanVien = b.ChiTietBangLuongs.Count,
                    MaPhieuChi = b.MaPhieuChi,
                    NgayTao = b.NgayTao,
                    NgayChi = b.NgayChi
                }).ToList()
            };
        }

        private static DateOnly LayThuHaiCuaTuan(DateOnly ngay)
        {
            int buTru = ((int)ngay.DayOfWeek + 6) % 7;
            return ngay.AddDays(-buTru);
        }

        private static string ChuanHoaMau(string? mau)
        {
            string m = (mau ?? "blue").Trim().ToLowerInvariant();
            return _mauHopLe.Contains(m) ? m : "blue";
        }

        private static OAssignCaItemViewModel ChuyenSangOAssign(LichLamViec l)
        {
            return new OAssignCaItemViewModel
            {
                MaLich = l.MaLich,
                MaNv = l.MaNv,
                MaCodeNv = l.MaNvNavigation?.MaCodeNv ?? string.Empty,
                HoTenNv = l.MaNvNavigation?.MaNdNavigation?.HoTen ?? l.MaNvNavigation?.MaCodeNv ?? string.Empty,
                MaCa = l.MaCa,
                TenCa = l.MaCaNavigation?.TenCa ?? string.Empty,
                KhungGio = l.MaCaNavigation != null
                    ? $"{l.MaCaNavigation.GioBatDau:HH\\:mm} - {l.MaCaNavigation.GioKetThuc:HH\\:mm}"
                    : string.Empty,
                MauHienThi = ChuanHoaMau(l.MaCaNavigation?.MauHienThi),
                LapLaiHangTuan = l.LapLaiHangTuan,
                GhiChu = l.GhiChu
            };
        }

        private static decimal TinhLuongDuKienTuan(ThietLapLuongNv tll, List<LichLamViec> dsLich)
        {
            return tll.LoaiLuong.ToUpperInvariant() switch
            {
                "CO_DINH" => Math.Round(tll.MucLuong / 4m, 0),
                "THEO_GIO" => Math.Round(dsLich.Sum(l => tll.MucLuong * l.MaCaNavigation.SoGioCong * l.MaCaNavigation.HeSoLuong), 0),
                _ => Math.Round(dsLich.Sum(l => tll.MucLuong * l.MaCaNavigation.HeSoLuong), 0)
            };
        }
    }
}
