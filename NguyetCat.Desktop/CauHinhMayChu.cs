using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace NguyetCat.Desktop;

public sealed class CauHinhMayChu
{
    public const string TrangPosMacDinh = "/Admin/BanHangPos/DangNhap";
    public const string TrangQuanTriAdmin = "/Admin/Dashboard/Index";
    public const string TenThuMucUngDung = "NguyetCatPOS";
    public const string TenTepCauHinh = "server.json";

    private static readonly JsonSerializerOptions TuyChonJson = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string ServerUrl { get; set; } = string.Empty;

    public string TrangKhoiDong { get; set; } = TrangPosMacDinh;

    public static string LayThuMucDuLieuNguoiDung()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            TenThuMucUngDung);
    }

    public static string LayDuongDanCauHinhNguoiDung()
    {
        return Path.Combine(LayThuMucDuLieuNguoiDung(), TenTepCauHinh);
    }

    public static IEnumerable<string> LayCacDuongDanCauHinhCanhExe()
    {
        if (!string.IsNullOrWhiteSpace(Environment.ProcessPath))
        {
            string? thuMucExe = Path.GetDirectoryName(Environment.ProcessPath);
            if (!string.IsNullOrWhiteSpace(thuMucExe))
            {
                yield return Path.Combine(thuMucExe, TenTepCauHinh);
            }
        }

        if (!string.IsNullOrWhiteSpace(AppContext.BaseDirectory))
        {
            yield return Path.Combine(AppContext.BaseDirectory, TenTepCauHinh);
        }
    }

    public static string LayThuMucDuLieuWebView2()
    {
        return Path.Combine(LayThuMucDuLieuNguoiDung(), "WebView2Data");
    }

    public static string ChuanHoaServerUrl(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return string.Empty;
        }

        string daCatKhoangTrang = rawUrl.Trim().TrimEnd('/');

        if (Uri.TryCreate(daCatKhoangTrang, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrWhiteSpace(uri.Host))
        {
            string path = uri.AbsolutePath;
            if (path.StartsWith("/Admin/", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/Admin", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/pos/", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/healthz", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/TaiKhoan/", StringComparison.OrdinalIgnoreCase))
            {
                return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
            }
        }

        return daCatKhoangTrang;
    }

    public static string ChuanHoaTrangKhoiDong(string? rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            return TrangPosMacDinh;
        }

        string daCat = rawPath.Trim();
        if (daCat.Equals(TrangQuanTriAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return TrangQuanTriAdmin;
        }

        if (daCat.Equals(TrangPosMacDinh, StringComparison.OrdinalIgnoreCase))
        {
            return TrangPosMacDinh;
        }

        return "/" + daCat.TrimStart('/');
    }

    public static bool KiemTraHopLeServerUrl(string? rawUrl, out Uri? serverUri, out string thongBaoLoi)
    {
        serverUri = null;
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            thongBaoLoi = "Vui lòng nhập địa chỉ máy chủ (URL).";
            return false;
        }

        string banNhap = rawUrl.Trim();
        if (!banNhap.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !banNhap.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            thongBaoLoi = "Địa chỉ máy chủ phải bắt đầu bằng http:// hoặc https://.";
            return false;
        }

        string chuanHoa = ChuanHoaServerUrl(banNhap);
        if (!Uri.TryCreate(chuanHoa, UriKind.Absolute, out Uri? parsedUri)
            || (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(parsedUri.Host))
        {
            thongBaoLoi = "Định dạng địa chỉ máy chủ (URL) không hợp lệ. Ví dụ đúng: https://ten-app.azurewebsites.net hoặc http://localhost:5138";
            return false;
        }

        if (!string.IsNullOrEmpty(parsedUri.Query) || !string.IsNullOrEmpty(parsedUri.Fragment))
        {
            thongBaoLoi = "Địa chỉ gốc của máy chủ không được chứa tham số truy vấn (?) hoặc dấu neo (#).";
            return false;
        }

        serverUri = parsedUri;
        thongBaoLoi = string.Empty;
        return true;
    }

    public string KetHopDuongDan(string duongDanCon)
    {
        string goc = ChuanHoaServerUrl(ServerUrl);
        string nhanh = "/" + (duongDanCon ?? string.Empty).Trim().TrimStart('/');
        return $"{goc}{nhanh}";
    }

    public string LayUrlKhoiDongDayDu()
    {
        return KetHopDuongDan(ChuanHoaTrangKhoiDong(TrangKhoiDong));
    }

    public string LayUrlKiemTraSucKhoe()
    {
        return KetHopDuongDan("/healthz");
    }

    public static CauHinhMayChu? TaiCauHinhKhoiDong()
    {
        // 1. Ưu tiên đọc %LocalAppData%\NguyetCatPOS\server.json
        string duongDanNguoiDung = LayDuongDanCauHinhNguoiDung();
        CauHinhMayChu? tuNguoiDung = DocVaXacThucTepCauHinh(duongDanNguoiDung);
        if (tuNguoiDung is not null)
        {
            return tuNguoiDung;
        }

        // 2. Dự phòng đọc server.json đặt cạnh NguyetCat.Desktop.exe (Environment.ProcessPath & AppContext.BaseDirectory)
        foreach (string duongDanCanhExe in LayCacDuongDanCauHinhCanhExe().Distinct(StringComparer.OrdinalIgnoreCase))
        {
            CauHinhMayChu? tuCanhExe = DocVaXacThucTepCauHinh(duongDanCanhExe);
            if (tuCanhExe is not null)
            {
                try
                {
                    LuuCauHinh(tuCanhExe);
                }
                catch
                {
                    // Vẫn cho phép chạy tiếp trực tiếp từ cấu hình cạnh file .exe nếu thư mục người dùng hạn chế quyền ghi
                }

                return tuCanhExe;
            }
        }

        // 3. Chưa có cấu hình hợp lệ -> trả về null để mở hộp thoại CauHinhMayChuForm
        return null;
    }

    public static void LuuCauHinh(CauHinhMayChu cauHinh)
    {
        ArgumentNullException.ThrowIfNull(cauHinh);

        var banLuu = new CauHinhMayChu
        {
            ServerUrl = ChuanHoaServerUrl(cauHinh.ServerUrl),
            TrangKhoiDong = ChuanHoaTrangKhoiDong(cauHinh.TrangKhoiDong)
        };

        string thuMuc = LayThuMucDuLieuNguoiDung();
        Directory.CreateDirectory(thuMuc);

        string noiDungJson = JsonSerializer.Serialize(banLuu, TuyChonJson);
        File.WriteAllText(LayDuongDanCauHinhNguoiDung(), noiDungJson, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        cauHinh.ServerUrl = banLuu.ServerUrl;
        cauHinh.TrangKhoiDong = banLuu.TrangKhoiDong;
    }

    private static CauHinhMayChu? DocVaXacThucTepCauHinh(string duongDan)
    {
        try
        {
            if (!File.Exists(duongDan))
            {
                return null;
            }

            string json = File.ReadAllText(duongDan, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            CauHinhMayChu? cauHinh = JsonSerializer.Deserialize<CauHinhMayChu>(json, TuyChonJson);
            if (cauHinh is null)
            {
                return null;
            }

            if (!KiemTraHopLeServerUrl(cauHinh.ServerUrl, out _, out _))
            {
                return null;
            }

            cauHinh.ServerUrl = ChuanHoaServerUrl(cauHinh.ServerUrl);
            cauHinh.TrangKhoiDong = ChuanHoaTrangKhoiDong(cauHinh.TrangKhoiDong);
            return cauHinh;
        }
        catch
        {
            return null;
        }
    }

    public static Icon? TaiBieuTuongUngDung()
    {
        try
        {
            Assembly asm = typeof(CauHinhMayChu).Assembly;
            using Stream? stream = asm.GetManifestResourceStream("NguyetCat.Desktop.app.ico");
            if (stream is not null)
            {
                return new Icon(stream);
            }
        }
        catch
        {
            // Bỏ qua nếu không đọc được tài nguyên nhúng
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(Environment.ProcessPath) && File.Exists(Environment.ProcessPath))
            {
                return Icon.ExtractAssociatedIcon(Environment.ProcessPath);
            }
        }
        catch
        {
            // Bỏ qua
        }

        return null;
    }
}
