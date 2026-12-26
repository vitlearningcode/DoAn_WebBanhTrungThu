using System.Globalization;
using System.Text.Json;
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
        private const string KHOA_CAU_HINH_NGAY_LAM_NGHI = "CAU_HINH_NGAY_LAM_NGHI";

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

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
            var cfgNgay = await LayCauHinhNgayLamNghiAsync();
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
                    luongDuKien = TinhLuongDuKienTuan(tll, cacLichCuaNv, cfgNgay);
                }

                tongLuongTuan += luongDuKien;
                dongTheoNhanVien.Add(new DongLichNhanVienViewModel
                {
                    MaNv = nv.MaNv,
                    MaCodeNv = nv.MaCodeNv,
                    HoTen = NhanVienItemViewModel.LamSachHoTen(nv.MaNdNavigation?.HoTen ?? nv.MaCodeNv),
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
                    HoTen = NhanVienItemViewModel.LamSachHoTen(n.MaNdNavigation?.HoTen ?? n.MaCodeNv),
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

            var dsCaHopLe = await _db.CaLamViecs
                .AsNoTracking()
                .Where(c => dsMaCa.Contains(c.MaCa) && c.DangHoatDong)
                .ToListAsync();
            if (dsCaHopLe.Count == 0)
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
            string? loiTrungGio = null;

            await ThucThiTrongGiaoDichAsync(async () =>
            {
                var lichDaCo = await _db.LichLamViecs
                    .AsNoTracking()
                    .Include(l => l.MaCaNavigation)
                    .Where(l => dsMaNvHopLe.Contains(l.MaNv) && dsNgay.Contains(l.NgayLam))
                    .Select(l => new
                    {
                        l.MaNv,
                        l.MaCa,
                        l.NgayLam,
                        l.MaCaNavigation.TenCa,
                        l.MaCaNavigation.GioBatDau,
                        l.MaCaNavigation.GioKetThuc
                    })
                    .ToListAsync();

                var setDaCo = lichDaCo
                    .Select(x => (x.MaNv, x.MaCa, x.NgayLam))
                    .ToHashSet();

                var lichTheoNvNgay = lichDaCo
                    .GroupBy(x => (x.MaNv, x.NgayLam))
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => (x.MaCa, x.TenCa, x.GioBatDau, x.GioKetThuc)).ToList());

                var thoiDiemTao = LayThoiGianHeThong();
                var dsThemMoi = new List<LichLamViec>();

                foreach (var maNv in dsMaNvHopLe)
                {
                    foreach (var ngay in dsNgay)
                    {
                        var keyNvNgay = (maNv, ngay);
                        if (!lichTheoNvNgay.TryGetValue(keyNvNgay, out var cacCaTrongNgay))
                        {
                            cacCaTrongNgay = new List<(int MaCa, string TenCa, TimeOnly GioBatDau, TimeOnly GioKetThuc)>();
                            lichTheoNvNgay[keyNvNgay] = cacCaTrongNgay;
                        }

                        foreach (var ca in dsCaHopLe)
                        {
                            if (setDaCo.Contains((maNv, ca.MaCa, ngay)))
                            {
                                soBoQua++;
                                continue;
                            }

                            var caTrung = cacCaTrongNgay.FirstOrDefault(cu =>
                                CoTrungKhungGio(ca.GioBatDau, ca.GioKetThuc, cu.GioBatDau, cu.GioKetThuc));
                            if (caTrung.MaCa > 0)
                            {
                                soBoQua++;
                                loiTrungGio ??= $"Trùng khung giờ với ca {caTrung.TenCa} ({caTrung.GioBatDau:HH\\:mm}-{caTrung.GioKetThuc:HH\\:mm}).";
                                continue;
                            }

                            dsThemMoi.Add(new LichLamViec
                            {
                                MaNv = maNv,
                                MaCa = ca.MaCa,
                                NgayLam = ngay,
                                LapLaiHangTuan = req.LapLaiHangTuan,
                                GhiChu = ghiChuChuan,
                                MaNdLap = maNdLap,
                                NgayTao = thoiDiemTao
                            });
                            setDaCo.Add((maNv, ca.MaCa, ngay));
                            cacCaTrongNgay.Add((ca.MaCa, ca.TenCa, ca.GioBatDau, ca.GioKetThuc));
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
                if (loiTrungGio != null)
                {
                    return (false, loiTrungGio, 0);
                }
                return (true, "Các ca được chọn đã tồn tại trong lịch làm việc, không phát sinh trùng lặp.", 0);
            }

            string tb = soBoQua > 0
                ? $"Đã thêm {soDaThem} lịch làm việc (bỏ qua {soBoQua} ca trùng/trùng khung giờ{(loiTrungGio != null ? $": {loiTrungGio}" : "")})."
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

        public async Task<(byte[] NoiDung, string TenFile)> TaiMauImportLichLamViecAsync()
        {
            var homNay = LayNgayHienTai();
            var dauTuan = LayThuHaiCuaTuan(homNay);

            var dsNvMau = await _db.HoSoNhanViens
                .AsNoTracking()
                .Include(h => h.MaNdNavigation)
                .Where(h => h.TrangThaiLamViec == "DANG_LAM_VIEC" && h.MaNdNavigation.TrangThai)
                .OrderBy(h => h.MaCodeNv)
                .Select(h => h.MaCodeNv)
                .ToListAsync();

            var dsCaMau = await _db.CaLamViecs
                .AsNoTracking()
                .Where(c => c.DangHoatDong)
                .OrderBy(c => c.GioBatDau)
                .Select(c => c.TenCa)
                .ToListAsync();

            string nvMau1 = dsNvMau.Contains("NV002", StringComparer.OrdinalIgnoreCase)
                ? "NV002"
                : (dsNvMau.Count > 1 ? dsNvMau[1] : (dsNvMau.FirstOrDefault() ?? "NV002"));
            string nvMau2 = dsNvMau.Contains("NV003", StringComparer.OrdinalIgnoreCase)
                ? "NV003"
                : (dsNvMau.Count > 2 ? dsNvMau[2] : (dsNvMau.FirstOrDefault() ?? "NV003"));
            string caMau1 = dsCaMau.FirstOrDefault() ?? "Ca sáng";
            string caMau2 = dsCaMau.Count > 1 ? dsCaMau[1] : caMau1;

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("MauImportLich");

            string[] headers = { "MaCodeNv", "NgayLam (dd/MM/yyyy)", "TenCa", "GhiChu" };
            for (int c = 0; c < headers.Length; c++)
            {
                ws.Cell(1, c + 1).Value = headers[c];
            }

            var headerRange = ws.Range(1, 1, 1, 4);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0070F4");
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(2, 1).Value = nvMau1;
            ws.Cell(2, 2).Value = dauTuan.ToString("dd/MM/yyyy");
            ws.Cell(2, 3).Value = caMau1;
            ws.Cell(2, 4).Value = "Trực quầy POS buổi sáng";

            ws.Cell(3, 1).Value = nvMau2;
            ws.Cell(3, 2).Value = dauTuan.AddDays(1).ToString("dd/MM/yyyy");
            ws.Cell(3, 3).Value = caMau2;
            ws.Cell(3, 4).Value = "Hỗ trợ đóng gói đơn hàng";

            ws.Range(1, 1, 3, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            ws.Range(1, 1, 3, 4).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return (ms.ToArray(), "Mau_Import_LichLamViec.xlsx");
        }

        public async Task<(bool Ok, string ThongBao, int SoDaNhap, int SoBoQua)> ImportExcelLichLamViecAsync(
            Stream fileStream,
            int? maNdLap)
        {
            XLWorkbook wb;
            try
            {
                wb = new XLWorkbook(fileStream);
            }
            catch
            {
                return (false, "Không thể đọc file Excel. Vui lòng sử dụng đúng file mẫu .xlsx.", 0, 0);
            }

            using (wb)
            {
                var ws = wb.Worksheets.FirstOrDefault();
                if (ws == null)
                {
                    return (false, "File Excel không có trang tính dữ liệu nào.", 0, 0);
                }

                var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
                if (lastRow < 2)
                {
                    return (false, "File Excel chưa có dòng dữ liệu lịch làm việc nào.", 0, 0);
                }

                var mapNv = await _db.HoSoNhanViens
                    .AsNoTracking()
                    .Include(h => h.MaNdNavigation)
                    .Where(h => h.TrangThaiLamViec == "DANG_LAM_VIEC" && h.MaNdNavigation.TrangThai)
                    .ToDictionaryAsync(h => h.MaCodeNv.Trim().ToUpperInvariant(), h => h.MaNv);

                var mapCa = await _db.CaLamViecs
                    .AsNoTracking()
                    .Where(c => c.DangHoatDong)
                    .ToDictionaryAsync(c => c.TenCa.Trim().ToUpperInvariant(), c => c);

                var dsUngVien = new List<(int MaNv, CaLamViec Ca, DateOnly NgayLam, string? GhiChu)>();
                int soBoQua = 0;

                for (int r = 2; r <= lastRow; r++)
                {
                    string maCode = ws.Cell(r, 1).GetString().Trim().ToUpperInvariant();
                    string tenCa = ws.Cell(r, 3).GetString().Trim().ToUpperInvariant();
                    string ghiChuRaw = ws.Cell(r, 4).GetString().Trim();
                    var cellNgay = ws.Cell(r, 2);

                    if (string.IsNullOrWhiteSpace(maCode) && string.IsNullOrWhiteSpace(tenCa) && cellNgay.IsEmpty())
                    {
                        continue;
                    }

                    if (!mapNv.TryGetValue(maCode, out int maNv) || !mapCa.TryGetValue(tenCa, out var caInfo))
                    {
                        soBoQua++;
                        continue;
                    }

                    DateOnly ngayLam;
                    bool ngayHopLe = false;
                    if (cellNgay.DataType == XLDataType.DateTime)
                    {
                        ngayLam = DateOnly.FromDateTime(cellNgay.GetDateTime());
                        ngayHopLe = true;
                    }
                    else
                    {
                        string ngayText = cellNgay.GetString().Trim();
                        string[] fmts = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
                        ngayHopLe = DateOnly.TryParseExact(ngayText, fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out ngayLam);
                        if (!ngayHopLe && double.TryParse(ngayText, NumberStyles.Any, CultureInfo.InvariantCulture, out double oaDate) && oaDate > 1000)
                        {
                            try
                            {
                                ngayLam = DateOnly.FromDateTime(DateTime.FromOADate(oaDate));
                                ngayHopLe = true;
                            }
                            catch
                            {
                                ngayHopLe = false;
                            }
                        }
                    }

                    if (!ngayHopLe)
                    {
                        soBoQua++;
                        continue;
                    }

                    string? ghiChu = string.IsNullOrWhiteSpace(ghiChuRaw) ? null : ghiChuRaw;
                    if (ghiChu != null && ghiChu.Length > 300) ghiChu = ghiChu[..300];
                    dsUngVien.Add((maNv, caInfo, ngayLam, ghiChu));
                }

                if (dsUngVien.Count == 0)
                {
                    return (true, $"Đã nhập 0 ca, bỏ qua {soBoQua} dòng trùng/không hợp lệ.", 0, soBoQua);
                }

                int soDaNhap = 0;
                await ThucThiTrongGiaoDichAsync(async () =>
                {
                    var dsNgayCan = dsUngVien.Select(x => x.NgayLam).Distinct().ToList();
                    var dsNvCan = dsUngVien.Select(x => x.MaNv).Distinct().ToList();
                    var daCoDb = await _db.LichLamViecs
                        .AsNoTracking()
                        .Include(l => l.MaCaNavigation)
                        .Where(l => dsNvCan.Contains(l.MaNv) && dsNgayCan.Contains(l.NgayLam))
                        .Select(l => new
                        {
                            l.MaNv,
                            l.MaCa,
                            l.NgayLam,
                            l.MaCaNavigation.TenCa,
                            l.MaCaNavigation.GioBatDau,
                            l.MaCaNavigation.GioKetThuc
                        })
                        .ToListAsync();

                    var setDaCo = daCoDb.Select(x => (x.MaNv, x.MaCa, x.NgayLam)).ToHashSet();
                    var lichTheoNvNgay = daCoDb
                        .GroupBy(x => (x.MaNv, x.NgayLam))
                        .ToDictionary(
                            g => g.Key,
                            g => g.Select(x => (x.MaCa, x.TenCa, x.GioBatDau, x.GioKetThuc)).ToList());

                    var now = LayThoiGianHeThong();
                    var dsThem = new List<LichLamViec>();

                    foreach (var item in dsUngVien)
                    {
                        var key = (item.MaNv, item.Ca.MaCa, item.NgayLam);
                        if (setDaCo.Contains(key))
                        {
                            soBoQua++;
                            continue;
                        }

                        var keyNvNgay = (item.MaNv, item.NgayLam);
                        if (!lichTheoNvNgay.TryGetValue(keyNvNgay, out var cacCaTrongNgay))
                        {
                            cacCaTrongNgay = new List<(int MaCa, string TenCa, TimeOnly GioBatDau, TimeOnly GioKetThuc)>();
                            lichTheoNvNgay[keyNvNgay] = cacCaTrongNgay;
                        }

                        bool biTrungGio = cacCaTrongNgay.Any(cu =>
                            CoTrungKhungGio(item.Ca.GioBatDau, item.Ca.GioKetThuc, cu.GioBatDau, cu.GioKetThuc));
                        if (biTrungGio)
                        {
                            soBoQua++;
                            continue;
                        }

                        setDaCo.Add(key);
                        cacCaTrongNgay.Add((item.Ca.MaCa, item.Ca.TenCa, item.Ca.GioBatDau, item.Ca.GioKetThuc));
                        dsThem.Add(new LichLamViec
                        {
                            MaNv = item.MaNv,
                            MaCa = item.Ca.MaCa,
                            NgayLam = item.NgayLam,
                            LapLaiHangTuan = false,
                            GhiChu = item.GhiChu,
                            MaNdLap = maNdLap,
                            NgayTao = now
                        });
                    }

                    if (dsThem.Count > 0)
                    {
                        _db.LichLamViecs.AddRange(dsThem);
                        await _db.SaveChangesAsync();
                        soDaNhap = dsThem.Count;
                    }
                });

                return (true, $"Đã nhập {soDaNhap} ca, bỏ qua {soBoQua} dòng trùng/không hợp lệ.", soDaNhap, soBoQua);
            }
        }

        public async Task<CauHinhNgayLamNghiViewModel> LayCauHinhNgayLamNghiAsync()
        {
            var banGhi = await _db.CauHinhHeThongs
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.KhoaCauHinh == KHOA_CAU_HINH_NGAY_LAM_NGHI);

            if (banGhi != null && !string.IsNullOrWhiteSpace(banGhi.GiaTriJson))
            {
                try
                {
                    var cfg = JsonSerializer.Deserialize<CauHinhNgayLamNghiViewModel>(banGhi.GiaTriJson, _jsonOpts);
                    if (cfg != null)
                    {
                        cfg.NgayLamTrongTuan ??= new List<int> { 1, 2, 3, 4, 5, 6, 0 };
                        cfg.DanhSachNgayLe ??= new List<NgayLeItemViewModel>();
                        if (cfg.HeSoCuoiTuan < 0.5m || cfg.HeSoCuoiTuan > 10m) cfg.HeSoCuoiTuan = 1.0m;
                        if (cfg.HeSoNgayLe < 0.5m || cfg.HeSoNgayLe > 10m) cfg.HeSoNgayLe = 2.0m;
                        return cfg;
                    }
                }
                catch
                {
                    // Fallback về mặc định nếu JSON cũ lỗi
                }
            }

            return TaoCauHinhNgayLamNghiMacDinh();
        }

        public async Task<(bool Ok, string ThongBao)> LuuCauHinhNgayLamNghiAsync(
            LuuNgayLamNghiRequest req,
            int? maNdCapNhat)
        {
            if (req.HeSoCuoiTuan < 0.5m || req.HeSoCuoiTuan > 10m)
            {
                return (false, "Hệ số lương cuối tuần phải từ 0.5 đến 10.");
            }
            if (req.HeSoNgayLe < 0.5m || req.HeSoNgayLe > 10m)
            {
                return (false, "Hệ số lương ngày lễ phải từ 0.5 đến 10.");
            }

            var ngayLam = (req.NgayLamTrongTuan ?? new List<int>())
                .Where(d => d >= 0 && d <= 6)
                .Distinct()
                .ToList();

            var dsNgayLe = new List<NgayLeItemViewModel>();
            int countDates = req.NgayLeDates?.Count ?? 0;
            int countNames = req.NgayLeNames?.Count ?? 0;
            int maxLen = Math.Max(countDates, countNames);
            var setNgay = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < maxLen; i++)
            {
                string rawNgay = i < countDates ? ChuanHoaChuoi(req.NgayLeDates![i]) : string.Empty;
                string rawTen = i < countNames ? ChuanHoaChuoi(req.NgayLeNames![i]) : string.Empty;
                if (string.IsNullOrWhiteSpace(rawNgay) && string.IsNullOrWhiteSpace(rawTen)) continue;

                string? ngayChuan = ChuanHoaChuoiNgayLe(rawNgay);
                if (ngayChuan == null)
                {
                    return (false, $"Ngày lễ \"{rawNgay}\" không hợp lệ. Vui lòng nhập theo định dạng dd/MM hoặc dd/MM/yyyy.");
                }
                if (!setNgay.Add(ngayChuan)) continue;

                dsNgayLe.Add(new NgayLeItemViewModel
                {
                    Ngay = ngayChuan,
                    TenNgayLe = string.IsNullOrWhiteSpace(rawTen) ? "Ngày nghỉ lễ" : (rawTen.Length > 100 ? rawTen[..100] : rawTen)
                });
            }

            var cfg = new CauHinhNgayLamNghiViewModel
            {
                NgayLamTrongTuan = ngayLam,
                HeSoCuoiTuan = Math.Round(req.HeSoCuoiTuan, 2),
                HeSoNgayLe = Math.Round(req.HeSoNgayLe, 2),
                DanhSachNgayLe = dsNgayLe
            };

            string json = JsonSerializer.Serialize(cfg, _jsonOpts);
            var now = LayThoiGianHeThong();
            var banGhi = await _db.CauHinhHeThongs.FirstOrDefaultAsync(c => c.KhoaCauHinh == KHOA_CAU_HINH_NGAY_LAM_NGHI);
            if (banGhi == null)
            {
                _db.CauHinhHeThongs.Add(new CauHinhHeThong
                {
                    KhoaCauHinh = KHOA_CAU_HINH_NGAY_LAM_NGHI,
                    GiaTriJson = json,
                    MoTa = "Cấu hình ngày làm việc trong tuần, hệ số cuối tuần/ngày lễ và danh sách ngày lễ HRM",
                    NgayCapNhat = now,
                    MaNdCapNhat = maNdCapNhat
                });
            }
            else
            {
                banGhi.GiaTriJson = json;
                banGhi.NgayCapNhat = now;
                banGhi.MaNdCapNhat = maNdCapNhat;
            }

            await _db.SaveChangesAsync();
            return (true, "Đã lưu cấu hình ngày làm việc & ngày lễ thành công.");
        }

        public async Task<ThietLapNhanVienViewModel> XayDungTrangThietLapAsync(string muc = "khoitao")
        {
            string mucChuan = (muc ?? "khoitao").Trim().ToLowerInvariant();
            if (mucChuan != "khoitao" && mucChuan != "ca" && mucChuan != "luong" && mucChuan != "ngaynghi" && mucChuan != "chamcong")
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
            var cfgNgay = await LayCauHinhNgayLamNghiAsync();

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
                CauHinhNgayLamNghi = cfgNgay,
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
                        HoTen = NhanVienItemViewModel.LamSachHoTen(h.MaNdNavigation?.HoTen ?? h.MaCodeNv),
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

            if (gioBd == gioKt)
            {
                return (false, "Giờ kết thúc không được trùng với giờ bắt đầu.");
            }

            TimeSpan thoiLuong = gioKt > gioBd
                ? gioKt.ToTimeSpan() - gioBd.ToTimeSpan()
                : TimeSpan.FromHours(24) - gioBd.ToTimeSpan() + gioKt.ToTimeSpan();

            decimal soGioCong = req.SoGioCong <= 0
                ? (decimal)thoiLuong.TotalHours
                : req.SoGioCong;

            if (soGioCong <= 0 || soGioCong > 24)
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
                    SoGioCong = Math.Round(soGioCong, 2),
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
            ca.SoGioCong = Math.Round(soGioCong, 2);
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

        public async Task<BangLuongTrangViewModel> XayDungTrangBangLuongAsync(
            string? tuKhoa = null,
            string locTrangThai = "ALL",
            int? maBlChon = null)
        {
            var homNay = LayNgayHienTai();
            var dauTuan = LayThuHaiCuaTuan(homNay);
            var cuoiTuan = dauTuan.AddDays(6);
            var dauThang = new DateOnly(homNay.Year, homNay.Month, 1);
            var cuoiThang = dauThang.AddMonths(1).AddDays(-1);

            string ttChuan = (locTrangThai ?? "ALL").Trim().ToUpperInvariant();
            if (ttChuan != "TAM_TINH" && ttChuan != "DA_CHOT" && ttChuan != "DA_CHI")
            {
                ttChuan = "ALL";
            }
            string tkChuan = ChuanHoaChuoi(tuKhoa);

            var dsBangAll = await _db.BangLuongs
                .AsNoTracking()
                .Include(b => b.ChiTietBangLuongs)
                .Include(b => b.MaPhieuChiNavigation)
                .OrderByDescending(b => b.NgayTao)
                .ThenByDescending(b => b.MaBl)
                .ToListAsync();

            var dsBangLoc = dsBangAll.AsEnumerable();
            if (ttChuan != "ALL")
            {
                dsBangLoc = dsBangLoc.Where(b => string.Equals(b.TrangThai, ttChuan, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(tkChuan))
            {
                dsBangLoc = dsBangLoc.Where(b =>
                    b.MaCodeBl.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || b.TenBangLuong.Contains(tkChuan, StringComparison.OrdinalIgnoreCase)
                    || (b.MaPhieuChiNavigation?.MaPhieuHienThi ?? string.Empty).Contains(tkChuan, StringComparison.OrdinalIgnoreCase));
            }

            var danhSachHienThi = dsBangLoc.ToList();

            int? maBlThucChon = null;
            if (maBlChon.HasValue && dsBangAll.Any(b => b.MaBl == maBlChon.Value))
            {
                maBlThucChon = maBlChon.Value;
            }
            else if (danhSachHienThi.Count > 0)
            {
                maBlThucChon = danhSachHienThi[0].MaBl;
            }

            BangLuongChiTietViewModel? chiTietDangChon = null;
            if (maBlThucChon.HasValue)
            {
                chiTietDangChon = await TaiChiTietBangLuongViewModelAsync(maBlThucChon.Value);
            }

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
                TongBangLuong = dsBangAll.Count,
                SoTamTinh = dsBangAll.Count(b => b.TrangThai == "TAM_TINH"),
                SoDaChot = dsBangAll.Count(b => b.TrangThai == "DA_CHOT"),
                SoDaChi = dsBangAll.Count(b => b.TrangThai == "DA_CHI"),
                TongQuyLuongDaChi = dsBangAll.Where(b => b.TrangThai == "DA_CHI").Sum(b => b.TongQuyLuong),
                SoNhanVienDaThietLapLuong = soNvCoLuong,
                SoNhanVienDangLam = soNvDangLam,
                SoLichTuanNay = soLichTuanNay,
                TuKhoa = tuKhoa,
                LocTrangThai = ttChuan,
                MaBlChon = maBlThucChon,
                DauTuanMacDinh = dauTuan,
                CuoiTuanMacDinh = cuoiTuan,
                DauThangMacDinh = dauThang,
                CuoiThangMacDinh = cuoiThang,
                DanhSachBangLuong = danhSachHienThi.Select(b => new BangLuongItemViewModel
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
                    MaPhieuChiHienThi = b.MaPhieuChiNavigation?.MaPhieuHienThi,
                    NgayTao = b.NgayTao,
                    NgayChi = b.NgayChi
                }).ToList(),
                BangLuongDangChon = chiTietDangChon
            };
        }

        public async Task<(bool Ok, string ThongBao, int? MaBlMoi)> TaoBangLuongAsync(
            TaoBangLuongRequest req,
            int? maNdLap)
        {
            string ten = ChuanHoaChuoi(req.TenBangLuong);
            if (string.IsNullOrWhiteSpace(ten))
            {
                return (false, "Vui lòng nhập tên bảng lương.", null);
            }
            if (ten.Length > 200) ten = ten[..200];

            if (!DateOnly.TryParseExact(req.TuNgay?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tuNgay)
                || !DateOnly.TryParseExact(req.DenNgay?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var denNgay))
            {
                return (false, "Khoảng ngày tính lương không hợp lệ (định dạng yyyy-MM-dd).", null);
            }

            if (denNgay < tuNgay)
            {
                return (false, "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.", null);
            }

            return await ThucThiTrongGiaoDichAsync<(bool Ok, string ThongBao, int? MaBlMoi)>(async () =>
            {
                var bangTrung = await _db.BangLuongs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b =>
                        (b.TrangThai == "DA_CHOT" || b.TrangThai == "DA_CHI")
                        && b.TuNgay <= denNgay
                        && b.DenNgay >= tuNgay);
                if (bangTrung != null)
                {
                    return (false, $"Kỳ lương bị trùng thời gian với bảng lương {bangTrung.MaCodeBl} ({bangTrung.TuNgay:dd/MM/yyyy} - {bangTrung.DenNgay:dd/MM/yyyy}) đã chốt/chi.", null);
                }

                var dsTinhToan = await TinhChiTietLuongNhanVienAsync(tuNgay, denNgay);
                if (dsTinhToan.Count == 0)
                {
                    return (false, "Không có nhân viên đang làm việc để tạo bảng lương.", null);
                }

                string prefix = $"BL-{tuNgay:yyyyMM}-";
                var maCu = await _db.BangLuongs
                    .AsNoTracking()
                    .Where(b => b.MaCodeBl.StartsWith(prefix))
                    .Select(b => b.MaCodeBl)
                    .ToListAsync();

                int maxSeq = 0;
                foreach (var code in maCu)
                {
                    if (code.Length > prefix.Length && int.TryParse(code[prefix.Length..], out int seq) && seq > maxSeq)
                    {
                        maxSeq = seq;
                    }
                }
                string maCodeBl = $"{prefix}{(maxSeq + 1):D3}";

                var now = LayThoiGianHeThong();
                var bl = new BangLuong
                {
                    MaCodeBl = maCodeBl,
                    TenBangLuong = ten,
                    TuNgay = tuNgay,
                    DenNgay = denNgay,
                    TrangThai = "TAM_TINH",
                    MaNdLap = maNdLap,
                    NgayTao = now,
                    TongQuyLuong = dsTinhToan.Sum(x => x.ThucLinh)
                };

                foreach (var ct in dsTinhToan)
                {
                    bl.ChiTietBangLuongs.Add(new ChiTietBangLuong
                    {
                        MaNv = ct.MaNv,
                        SoCaLam = ct.SoCaLam,
                        TongGioCong = ct.TongGioCong,
                        LuongCoBan = ct.LuongCoBan,
                        DoanhSoPos = ct.DoanhSoPos,
                        TienHoaHong = ct.TienHoaHong,
                        ThuongPhuCap = ct.ThuongPhuCap,
                        KhauTru = 0m,
                        ThucLinh = ct.ThucLinh,
                        GhiChu = ct.GhiChu
                    });
                }

                _db.BangLuongs.Add(bl);
                await _db.SaveChangesAsync();

                return (true, $"Đã tạo bảng lương {maCodeBl} ({dsTinhToan.Count} nhân viên, tổng quỹ {bl.TongQuyLuong:N0} đ).", bl.MaBl);
            });
        }

        public async Task<(bool Ok, string ThongBao)> CapNhatChiTietLuongAsync(CapNhatChiTietLuongRequest req)
        {
            if (req.ThuongPhuCap < 0 || req.KhauTru < 0)
            {
                return (false, "Thưởng/phụ cấp và khấu trừ không được nhỏ hơn 0.");
            }

            return await ThucThiTrongGiaoDichAsync(async () =>
            {
                var bl = await _db.BangLuongs
                    .FromSqlRaw("SELECT * FROM dbo.BangLuong WITH (UPDLOCK, ROWLOCK) WHERE MaBl = {0}", req.MaBl)
                    .FirstOrDefaultAsync();
                if (bl == null)
                {
                    return (false, "Không tìm thấy bảng lương.");
                }
                if (_db.Entry(bl).State == EntityState.Unchanged)
                {
                    await _db.Entry(bl).ReloadAsync();
                }
                if (string.Equals(bl.TrangThai, "DA_CHI", StringComparison.OrdinalIgnoreCase) || bl.MaPhieuChi.HasValue)
                {
                    return (false, $"Bảng lương {bl.MaCodeBl} đã chi trả, không thể chỉnh sửa (bất biến kế toán).");
                }
                if (!string.Equals(bl.TrangThai, "TAM_TINH", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Chỉ được chỉnh sửa thưởng/khấu trừ khi bảng lương ở trạng thái Tạm tính.");
                }

                await _db.Entry(bl).Collection(b => b.ChiTietBangLuongs).LoadAsync();

                var ct = bl.ChiTietBangLuongs.FirstOrDefault(x => x.MaCtbl == req.MaCtbl);
                if (ct == null)
                {
                    return (false, "Không tìm thấy dòng chi tiết lương nhân viên.");
                }

                ct.ThuongPhuCap = Math.Round(req.ThuongPhuCap, 0);
                ct.KhauTru = Math.Round(req.KhauTru, 0);
                string? ghiChu = string.IsNullOrWhiteSpace(req.GhiChu) ? null : req.GhiChu.Trim();
                if (ghiChu != null && ghiChu.Length > 300) ghiChu = ghiChu[..300];
                ct.GhiChu = ghiChu;
                ct.ThucLinh = Math.Max(0m, ct.LuongCoBan + ct.TienHoaHong + ct.ThuongPhuCap - ct.KhauTru);

                bl.TongQuyLuong = bl.ChiTietBangLuongs.Sum(x => x.ThucLinh);
                await _db.SaveChangesAsync();

                return (true, $"Đã cập nhật chi tiết lương. Tổng quỹ bảng lương {bl.MaCodeBl}: {bl.TongQuyLuong:N0} đ.");
            });
        }

        public async Task<(bool Ok, string ThongBao)> TinhLaiBangLuongAsync(int maBl)
        {
            return await ThucThiTrongGiaoDichAsync(async () =>
            {
                var bl = await _db.BangLuongs
                    .FromSqlRaw("SELECT * FROM dbo.BangLuong WITH (UPDLOCK, ROWLOCK) WHERE MaBl = {0}", maBl)
                    .FirstOrDefaultAsync();
                if (bl == null)
                {
                    return (false, "Không tìm thấy bảng lương.");
                }
                if (_db.Entry(bl).State == EntityState.Unchanged)
                {
                    await _db.Entry(bl).ReloadAsync();
                }
                if (string.Equals(bl.TrangThai, "DA_CHI", StringComparison.OrdinalIgnoreCase) || bl.MaPhieuChi.HasValue)
                {
                    return (false, $"Bảng lương {bl.MaCodeBl} đã chi trả, không thể tính lại (bất biến kế toán).");
                }
                if (!string.Equals(bl.TrangThai, "TAM_TINH", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Chỉ được tính lại bảng lương ở trạng thái Tạm tính.");
                }

                await _db.Entry(bl).Collection(b => b.ChiTietBangLuongs).LoadAsync();

                var dsMoi = await TinhChiTietLuongNhanVienAsync(bl.TuNgay, bl.DenNgay);
                var mapCu = bl.ChiTietBangLuongs.ToDictionary(x => x.MaNv);

                foreach (var tinh in dsMoi)
                {
                    if (mapCu.TryGetValue(tinh.MaNv, out var ctCu))
                    {
                        ctCu.SoCaLam = tinh.SoCaLam;
                        ctCu.TongGioCong = tinh.TongGioCong;
                        ctCu.LuongCoBan = tinh.LuongCoBan;
                        ctCu.DoanhSoPos = tinh.DoanhSoPos;
                        ctCu.TienHoaHong = tinh.TienHoaHong;
                        ctCu.ThuongPhuCap = tinh.ThuongPhuCap;
                        if (string.IsNullOrWhiteSpace(ctCu.GhiChu))
                        {
                            ctCu.GhiChu = tinh.GhiChu;
                        }
                        ctCu.ThucLinh = Math.Max(0m, ctCu.LuongCoBan + ctCu.TienHoaHong + ctCu.ThuongPhuCap - ctCu.KhauTru);
                    }
                    else
                    {
                        bl.ChiTietBangLuongs.Add(new ChiTietBangLuong
                        {
                            MaNv = tinh.MaNv,
                            SoCaLam = tinh.SoCaLam,
                            TongGioCong = tinh.TongGioCong,
                            LuongCoBan = tinh.LuongCoBan,
                            DoanhSoPos = tinh.DoanhSoPos,
                            TienHoaHong = tinh.TienHoaHong,
                            ThuongPhuCap = tinh.ThuongPhuCap,
                            KhauTru = 0m,
                            ThucLinh = tinh.ThucLinh,
                            GhiChu = tinh.GhiChu
                        });
                    }
                }

                bl.TongQuyLuong = bl.ChiTietBangLuongs.Sum(x => x.ThucLinh);
                await _db.SaveChangesAsync();

                return (true, $"Đã tính lại bảng lương {bl.MaCodeBl} theo ca làm việc & doanh số POS mới nhất ({bl.TongQuyLuong:N0} đ).");
            });
        }

        public async Task<(bool Ok, string ThongBao)> ChotBangLuongAsync(int maBl)
        {
            return await ThucThiTrongGiaoDichAsync(async () =>
            {
                var bl = await _db.BangLuongs
                    .Include(b => b.ChiTietBangLuongs)
                    .FirstOrDefaultAsync(b => b.MaBl == maBl);
                if (bl == null)
                {
                    return (false, "Không tìm thấy bảng lương.");
                }
                if (!string.Equals(bl.TrangThai, "TAM_TINH", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Chỉ được chốt bảng lương đang ở trạng thái Tạm tính.");
                }
                if (bl.ChiTietBangLuongs.Count == 0)
                {
                    return (false, "Bảng lương chưa có dữ liệu nhân viên, không thể chốt.");
                }

                bl.TongQuyLuong = bl.ChiTietBangLuongs.Sum(x => x.ThucLinh);
                bl.TrangThai = "DA_CHOT";
                await _db.SaveChangesAsync();

                return (true, $"Đã chốt bảng lương {bl.MaCodeBl}. Số liệu đã được khóa và sẵn sàng chi trả Sổ quỹ.");
            });
        }

        public async Task<(bool Ok, string ThongBao)> ThanhToanBangLuongAsync(int maBl, string phuongThuc)
        {
            string ptChuan = string.Equals(phuongThuc?.Trim(), "TIEN_MAT", StringComparison.OrdinalIgnoreCase)
                ? "TIEN_MAT"
                : "CHUYEN_KHOAN";

            return await ThucThiTrongGiaoDichAsync(async () =>
            {
                var bl = await _db.BangLuongs
                    .FromSqlRaw("SELECT * FROM dbo.BangLuong WITH (UPDLOCK, ROWLOCK) WHERE MaBl = {0}", maBl)
                    .FirstOrDefaultAsync();
                if (bl == null)
                {
                    return (false, "Không tìm thấy bảng lương.");
                }
                if (_db.Entry(bl).State == EntityState.Unchanged)
                {
                    await _db.Entry(bl).ReloadAsync();
                }
                if (string.Equals(bl.TrangThai, "DA_CHI", StringComparison.OrdinalIgnoreCase) || bl.MaPhieuChi.HasValue)
                {
                    return (false, $"Bảng lương {bl.MaCodeBl} đã được chi trả trước đó, không thể tạo phiếu chi trùng.");
                }
                if (!string.Equals(bl.TrangThai, "DA_CHOT", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Vui lòng chốt bảng lương (Đã chốt) trước khi thực hiện thanh toán.");
                }

                await _db.Entry(bl).Collection(b => b.ChiTietBangLuongs).LoadAsync();

                string maPhieuHienThi = $"PCH-LUONG-{bl.MaCodeBl}";
                bool daCoPhieu = await _db.PhieuThuChis.AnyAsync(p => p.MaPhieuHienThi == maPhieuHienThi);
                if (daCoPhieu)
                {
                    return (false, $"Phiếu chi {maPhieuHienThi} đã tồn tại trên Sổ quỹ, hệ thống đã chặn chi trùng.");
                }

                var now = LayThoiGianHeThong();
                string ghiChu = $"Thanh toán {bl.TenBangLuong}";
                if (ghiChu.Length > 500) ghiChu = ghiChu[..500];

                var phieuChi = new PhieuThuChi
                {
                    MaPhieuHienThi = maPhieuHienThi,
                    LoaiPhieu = "CHI",
                    HangMuc = "Chi trả lương nhân viên",
                    SoTien = bl.TongQuyLuong,
                    PhuongThuc = ptChuan,
                    NguoiNopNhan = $"Tập thể nhân viên ({bl.ChiTietBangLuongs.Count} NV)",
                    GhiChu = ghiChu,
                    NgayLap = now
                };

                _db.PhieuThuChis.Add(phieuChi);
                await _db.SaveChangesAsync();

                bl.TrangThai = "DA_CHI";
                bl.MaPhieuChi = phieuChi.MaPhieu;
                bl.NgayChi = now;
                await _db.SaveChangesAsync();

                return (true, $"Đã thanh toán bảng lương {bl.MaCodeBl} ({bl.TongQuyLuong:N0} đ) và tạo phiếu chi {maPhieuHienThi} trên Sổ quỹ.");
            });
        }

        public async Task<(bool Ok, string ThongBao)> XoaBangLuongAsync(int maBl)
        {
            return await ThucThiTrongGiaoDichAsync(async () =>
            {
                var bl = await _db.BangLuongs
                    .FromSqlRaw("SELECT * FROM dbo.BangLuong WITH (UPDLOCK, ROWLOCK) WHERE MaBl = {0}", maBl)
                    .FirstOrDefaultAsync();
                if (bl == null)
                {
                    return (false, "Không tìm thấy bảng lương cần xóa.");
                }
                if (_db.Entry(bl).State == EntityState.Unchanged)
                {
                    await _db.Entry(bl).ReloadAsync();
                }
                if (string.Equals(bl.TrangThai, "DA_CHI", StringComparison.OrdinalIgnoreCase) || bl.MaPhieuChi.HasValue)
                {
                    return (false, $"Không thể xóa bảng lương {bl.MaCodeBl} đã chi trả (bất biến kế toán).");
                }
                if (!string.Equals(bl.TrangThai, "TAM_TINH", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Không thể xóa bảng lương đã chốt hoặc đã chi trả tài chính.");
                }

                string code = bl.MaCodeBl;
                _db.BangLuongs.Remove(bl);
                await _db.SaveChangesAsync();

                return (true, $"Đã xóa bảng lương tạm {code}.");
            });
        }

        public async Task<(byte[]? NoiDung, string TenFile, string? Loi)> XuatExcelBangLuongAsync(int maBl)
        {
            var bl = await TaiChiTietBangLuongViewModelAsync(maBl);
            if (bl == null)
            {
                return (null, string.Empty, "Không tìm thấy bảng lương cần xuất Excel.");
            }

            string nhanTt = bl.TrangThai switch
            {
                "DA_CHI" => "Đã chi",
                "DA_CHOT" => "Đã chốt",
                _ => "Tạm tính"
            };

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("BangLuong");

            ws.Cell(1, 1).Value = $"BẢNG LƯƠNG NHÂN VIÊN - {bl.MaCodeBl}";
            ws.Range(1, 1, 1, 13).Merge();
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(2, 1).Value = $"{bl.TenBangLuong} | Kỳ: {bl.TuNgay:dd/MM/yyyy} - {bl.DenNgay:dd/MM/yyyy} | Trạng thái: {nhanTt}";
            ws.Range(2, 1, 2, 13).Merge();
            ws.Cell(2, 1).Style.Font.Italic = true;
            ws.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int headerRow = 4;
            string[] headers =
            {
                "STT", "Mã NV", "Họ tên", "Chức vụ", "Số ca", "Giờ công",
                "Lương cơ bản", "Doanh số POS", "Hoa hồng POS",
                "Thưởng / Phụ cấp", "Khấu trừ", "Thực lĩnh", "Ghi chú"
            };
            for (int c = 0; c < headers.Length; c++)
            {
                ws.Cell(headerRow, c + 1).Value = headers[c];
            }

            var headerRange = ws.Range(headerRow, 1, headerRow, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0070F4");
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int r = headerRow + 1;
            int stt = 1;
            foreach (var ct in bl.DanhSachChiTiet)
            {
                ws.Cell(r, 1).Value = stt++;
                ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(r, 2).Value = ct.MaCodeNv;
                ws.Cell(r, 3).Value = ct.HoTen;
                ws.Cell(r, 4).Value = ct.ChucVu;
                ws.Cell(r, 5).Value = ct.SoCaLam;
                ws.Cell(r, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(r, 6).Value = ct.TongGioCong;
                ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0.##";
                ws.Cell(r, 7).Value = ct.LuongCoBan;
                ws.Cell(r, 8).Value = ct.DoanhSoPos;
                ws.Cell(r, 9).Value = ct.TienHoaHong;
                ws.Cell(r, 10).Value = ct.ThuongPhuCap;
                ws.Cell(r, 11).Value = ct.KhauTru;
                ws.Cell(r, 12).Value = ct.ThucLinh;
                ws.Cell(r, 12).Style.Font.Bold = true;
                for (int col = 7; col <= 12; col++)
                {
                    ws.Cell(r, col).Style.NumberFormat.Format = "#,##0";
                }
                ws.Cell(r, 13).Value = ct.GhiChu ?? string.Empty;
                r++;
            }

            ws.Cell(r, 1).Value = "TỔNG CỘNG";
            ws.Range(r, 1, r, 4).Merge();
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 5).Value = bl.TongSoCa;
            ws.Cell(r, 5).Style.Font.Bold = true;
            ws.Cell(r, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(r, 6).Value = bl.TongGioCong;
            ws.Cell(r, 6).Style.Font.Bold = true;
            ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0.##";
            ws.Cell(r, 7).Value = bl.TongLuongCoBan;
            ws.Cell(r, 8).Value = bl.TongDoanhSoPos;
            ws.Cell(r, 9).Value = bl.TongTienHoaHong;
            ws.Cell(r, 10).Value = bl.TongThuongPhuCap;
            ws.Cell(r, 11).Value = bl.TongKhauTru;
            ws.Cell(r, 12).Value = bl.TongQuyLuong;
            for (int col = 7; col <= 12; col++)
            {
                ws.Cell(r, col).Style.Font.Bold = true;
                ws.Cell(r, col).Style.NumberFormat.Format = "#,##0";
            }

            ws.Range(headerRow, 1, r, headers.Length).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            ws.Range(headerRow, 1, r, headers.Length).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return (ms.ToArray(), $"BangLuong_{bl.MaCodeBl}.xlsx", null);
        }

        public async Task<InPhieuLuongViewModel?> XayDungTrangInPhieuLuongAsync(int maBl, int? maCtbl = null)
        {
            var bl = await TaiChiTietBangLuongViewModelAsync(maBl);
            if (bl == null)
            {
                return null;
            }

            bool laInCaNhan = maCtbl.HasValue;
            var dsIn = laInCaNhan
                ? bl.DanhSachChiTiet.Where(x => x.MaCtbl == maCtbl!.Value).ToList()
                : bl.DanhSachChiTiet;

            if (laInCaNhan && dsIn.Count == 0)
            {
                return null;
            }

            return new InPhieuLuongViewModel
            {
                BangLuong = bl,
                DanhSachPhieuIn = dsIn,
                LaInCaNhan = laInCaNhan,
                NgayIn = LayThoiGianHeThong()
            };
        }

        private async Task<BangLuongChiTietViewModel?> TaiChiTietBangLuongViewModelAsync(int maBl)
        {
            var bl = await _db.BangLuongs
                .AsNoTracking()
                .Include(b => b.MaPhieuChiNavigation)
                .Include(b => b.MaNdLapNavigation)
                .Include(b => b.ChiTietBangLuongs)
                    .ThenInclude(ct => ct.MaNvNavigation)
                        .ThenInclude(nv => nv.MaNdNavigation)
                .Include(b => b.ChiTietBangLuongs)
                    .ThenInclude(ct => ct.MaNvNavigation)
                        .ThenInclude(nv => nv.ThietLapLuongNv)
                .FirstOrDefaultAsync(b => b.MaBl == maBl);

            if (bl == null) return null;

            var dsCt = bl.ChiTietBangLuongs
                .OrderBy(ct => ct.MaNvNavigation.MaCodeNv)
                .Select(ct => new ChiTietBangLuongItemViewModel
                {
                    MaCtbl = ct.MaCtbl,
                    MaBl = ct.MaBl,
                    MaNv = ct.MaNv,
                    MaCodeNv = ct.MaNvNavigation?.MaCodeNv ?? string.Empty,
                    HoTen = NhanVienItemViewModel.LamSachHoTen(ct.MaNvNavigation?.MaNdNavigation?.HoTen ?? ct.MaNvNavigation?.MaCodeNv ?? string.Empty),
                    ChucVu = ct.MaNvNavigation?.ChucVu ?? string.Empty,
                    ChiNhanh = ct.MaNvNavigation?.ChiNhanh ?? string.Empty,
                    LoaiLuong = ct.MaNvNavigation?.ThietLapLuongNv?.LoaiLuong ?? string.Empty,
                    MucLuong = ct.MaNvNavigation?.ThietLapLuongNv?.MucLuong ?? 0m,
                    PhanTramHoaHongPos = ct.MaNvNavigation?.ThietLapLuongNv?.PhanTramHoaHongPos ?? 0m,
                    SoCaLam = ct.SoCaLam,
                    TongGioCong = ct.TongGioCong,
                    LuongCoBan = ct.LuongCoBan,
                    DoanhSoPos = ct.DoanhSoPos,
                    TienHoaHong = ct.TienHoaHong,
                    ThuongPhuCap = ct.ThuongPhuCap,
                    KhauTru = ct.KhauTru,
                    ThucLinh = ct.ThucLinh,
                    GhiChu = ct.GhiChu
                })
                .ToList();

            return new BangLuongChiTietViewModel
            {
                MaBl = bl.MaBl,
                MaCodeBl = bl.MaCodeBl,
                TenBangLuong = bl.TenBangLuong,
                TuNgay = bl.TuNgay,
                DenNgay = bl.DenNgay,
                TongQuyLuong = bl.TongQuyLuong,
                TrangThai = bl.TrangThai,
                MaPhieuChi = bl.MaPhieuChi,
                MaPhieuChiHienThi = bl.MaPhieuChiNavigation?.MaPhieuHienThi,
                PhuongThucChi = bl.MaPhieuChiNavigation?.PhuongThuc,
                NgayTao = bl.NgayTao,
                NgayChi = bl.NgayChi,
                TenNguoiLap = bl.MaNdLapNavigation?.HoTen,
                TongSoCa = dsCt.Sum(x => x.SoCaLam),
                TongGioCong = dsCt.Sum(x => x.TongGioCong),
                TongLuongCoBan = dsCt.Sum(x => x.LuongCoBan),
                TongDoanhSoPos = dsCt.Sum(x => x.DoanhSoPos),
                TongTienHoaHong = dsCt.Sum(x => x.TienHoaHong),
                TongThuongPhuCap = dsCt.Sum(x => x.ThuongPhuCap),
                TongKhauTru = dsCt.Sum(x => x.KhauTru),
                DanhSachChiTiet = dsCt
            };
        }

        private async Task<List<KetQuaTinhLuongNv>> TinhChiTietLuongNhanVienAsync(DateOnly tuNgay, DateOnly denNgay)
        {
            var dsLich = await _db.LichLamViecs
                .AsNoTracking()
                .Include(l => l.MaCaNavigation)
                .Where(l => l.NgayLam >= tuNgay && l.NgayLam <= denNgay)
                .ToListAsync();

            var tuDt = tuNgay.ToDateTime(TimeOnly.MinValue);
            var denDtExclusive = denNgay.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var dsDonPos = await _db.DonHangs
                .AsNoTracking()
                .Where(d => d.MaNdLap != null
                    && d.KenhBan == "POS_TAI_QUAY"
                    && d.TrangThaiDh != "DA_HUY"
                    && d.NgayDat >= tuDt
                    && d.NgayDat < denDtExclusive)
                .Select(d => new { d.MaNdLap, d.TongThanhToanCuoi })
                .ToListAsync();

            var maNvCoLich = dsLich.Select(l => l.MaNv).ToHashSet();
            var maNdCoDon = dsDonPos.Select(d => d.MaNdLap!.Value).ToHashSet();

            var dsNvAll = await _db.HoSoNhanViens
                .AsNoTracking()
                .Include(h => h.MaNdNavigation)
                .Include(h => h.ThietLapLuongNv)
                .OrderBy(h => h.MaCodeNv)
                .ToListAsync();

            var dsNv = dsNvAll
                .Where(h => string.Equals(h.TrangThaiLamViec, "DANG_LAM_VIEC", StringComparison.OrdinalIgnoreCase)
                    || maNvCoLich.Contains(h.MaNv)
                    || maNdCoDon.Contains(h.MaNd))
                .ToList();

            var lichTheoNv = dsLich.ToLookup(l => l.MaNv);
            var doanhSoTheoNd = dsDonPos
                .GroupBy(d => d.MaNdLap!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.TongThanhToanCuoi));

            int soNgayTrongKy = denNgay.DayNumber - tuNgay.DayNumber + 1;
            var cfgNgay = await LayCauHinhNgayLamNghiAsync();
            var ketQua = new List<KetQuaTinhLuongNv>();

            foreach (var nv in dsNv)
            {
                var cacLich = lichTheoNv[nv.MaNv].ToList();
                int soCa = cacLich.Count;
                decimal tongGio = cacLich.Sum(l => l.MaCaNavigation.SoGioCong);
                var tll = nv.ThietLapLuongNv;

                decimal luongCoBan = 0m;
                decimal doanhSoPos = doanhSoTheoNd.TryGetValue(nv.MaNd, out var ds) ? ds : 0m;
                decimal tienHoaHong = 0m;
                decimal phuCap = 0m;
                string? ghiChu = null;

                if (tll == null)
                {
                    ghiChu = "Chưa thiết lập lương";
                }
                else
                {
                    luongCoBan = (tll.LoaiLuong ?? "THEO_CA").ToUpperInvariant() switch
                    {
                        "THEO_GIO" => Math.Round(cacLich.Sum(l => tll.MucLuong * l.MaCaNavigation.SoGioCong * l.MaCaNavigation.HeSoLuong * TinhHeSoNgay(l.NgayLam, cfgNgay)), 0),
                        "CO_DINH" => soNgayTrongKy >= 26
                            ? Math.Round(tll.MucLuong, 0)
                            : Math.Round(tll.MucLuong * soNgayTrongKy / 30m, 0),
                        _ => Math.Round(cacLich.Sum(l => tll.MucLuong * l.MaCaNavigation.HeSoLuong * TinhHeSoNgay(l.NgayLam, cfgNgay)), 0)
                    };
                    tienHoaHong = Math.Round(doanhSoPos * (tll.PhanTramHoaHongPos / 100m), 0);
                    phuCap = Math.Round(tll.PhuCap, 0);
                }

                decimal thucLinh = Math.Max(0m, luongCoBan + tienHoaHong + phuCap);
                ketQua.Add(new KetQuaTinhLuongNv(
                    nv.MaNv,
                    soCa,
                    tongGio,
                    luongCoBan,
                    doanhSoPos,
                    tienHoaHong,
                    phuCap,
                    thucLinh,
                    ghiChu));
            }

            return ketQua;
        }

        private sealed record KetQuaTinhLuongNv(
            int MaNv,
            int SoCaLam,
            decimal TongGioCong,
            decimal LuongCoBan,
            decimal DoanhSoPos,
            decimal TienHoaHong,
            decimal ThuongPhuCap,
            decimal ThucLinh,
            string? GhiChu);

        private static bool CoTrungKhungGio(TimeOnly startA, TimeOnly endA, TimeOnly startB, TimeOnly endB)
        {
            int sA = startA.Hour * 60 + startA.Minute;
            int eA = endA.Hour * 60 + endA.Minute;
            if (eA <= sA) eA += 1440;

            int sB = startB.Hour * 60 + startB.Minute;
            int eB = endB.Hour * 60 + endB.Minute;
            if (eB <= sB) eB += 1440;

            return sA < eB && sB < eA;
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
                HoTenNv = NhanVienItemViewModel.LamSachHoTen(l.MaNvNavigation?.MaNdNavigation?.HoTen ?? l.MaNvNavigation?.MaCodeNv ?? string.Empty),
                MaCa = l.MaCa,
                TenCa = l.MaCaNavigation?.TenCa ?? string.Empty,
                KhungGio = l.MaCaNavigation != null
                    ? $"{l.MaCaNavigation.GioBatDau:HH\\:mm} - {l.MaCaNavigation.GioKetThuc:HH\\:mm}"
                    : string.Empty,
                MauHienThi = ChuanHoaMau(l.MaCaNavigation?.MauHienThi),
                HeSoLuong = l.MaCaNavigation?.HeSoLuong ?? 1.00m,
                LapLaiHangTuan = l.LapLaiHangTuan,
                GhiChu = l.GhiChu
            };
        }

        private static decimal TinhLuongDuKienTuan(
            ThietLapLuongNv tll,
            List<LichLamViec> dsLich,
            CauHinhNgayLamNghiViewModel cfgNgay)
        {
            return tll.LoaiLuong.ToUpperInvariant() switch
            {
                "CO_DINH" => Math.Round(tll.MucLuong / 4m, 0),
                "THEO_GIO" => Math.Round(dsLich.Sum(l => tll.MucLuong * l.MaCaNavigation.SoGioCong * l.MaCaNavigation.HeSoLuong * TinhHeSoNgay(l.NgayLam, cfgNgay)), 0),
                _ => Math.Round(dsLich.Sum(l => tll.MucLuong * l.MaCaNavigation.HeSoLuong * TinhHeSoNgay(l.NgayLam, cfgNgay)), 0)
            };
        }

        private static decimal TinhHeSoNgay(DateOnly ngay, CauHinhNgayLamNghiViewModel cfg)
        {
            string ddMm = ngay.ToString("dd'/'MM", CultureInfo.InvariantCulture);
            string ddMmYyyy = ngay.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);
            if (cfg.DanhSachNgayLe.Any(x =>
                string.Equals(x.Ngay, ddMmYyyy, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.Ngay, ddMm, StringComparison.OrdinalIgnoreCase)))
            {
                return cfg.HeSoNgayLe;
            }

            if (ngay.DayOfWeek == DayOfWeek.Saturday || ngay.DayOfWeek == DayOfWeek.Sunday)
            {
                return cfg.HeSoCuoiTuan;
            }

            return 1.0m;
        }

        private static CauHinhNgayLamNghiViewModel TaoCauHinhNgayLamNghiMacDinh()
        {
            return new CauHinhNgayLamNghiViewModel
            {
                NgayLamTrongTuan = new List<int> { 1, 2, 3, 4, 5, 6, 0 },
                HeSoCuoiTuan = 1.0m,
                HeSoNgayLe = 2.0m,
                DanhSachNgayLe = new List<NgayLeItemViewModel>
                {
                    new() { Ngay = "01/01", TenNgayLe = "Tết Dương lịch" },
                    new() { Ngay = "30/04", TenNgayLe = "Giải phóng miền Nam" },
                    new() { Ngay = "01/05", TenNgayLe = "Quốc tế Lao động" },
                    new() { Ngay = "02/09", TenNgayLe = "Quốc khánh" },
                    new() { Ngay = "25/09/2026", TenNgayLe = "Tết Trung Thu" }
                }
            };
        }

        private static string? ChuanHoaChuoiNgayLe(string? raw)
        {
            string s = (raw ?? string.Empty).Trim();
            if (DateOnly.TryParseExact(s, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fullDate))
            {
                return fullDate.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);
            }
            if (DateOnly.TryParseExact($"{s}/2024", new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM/yyyy", "d-M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var shortDate))
            {
                return shortDate.ToString("dd'/'MM", CultureInfo.InvariantCulture);
            }
            return null;
        }
    }
}
