using System.Diagnostics;
using System.Net;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace NguyetCat.Desktop;

public sealed class MainForm : Form
{
    private const string LinkTaiWebView2Runtime = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";
    private static readonly Color MauNenSang = ColorTranslator.FromHtml("#F5F6F8");

    private readonly WebView2 _webView;
    private CauHinhMayChu _cauHinh;
    private CoreWebView2Environment? _moiTruongWebView;

    private string _urlMucTieuGanNhat;
    private bool _dangNapHtmlTrangLoi;
    private bool _dangHienThiTrangLoi;
    private bool _dangMoHopThoaiCauHinh;

    private bool _dangToanManHinhKiosk;
    private FormWindowState _trangThaiTruocKiosk = FormWindowState.Maximized;
    private Rectangle _kichThuocTruocKiosk;

    public MainForm(CauHinhMayChu cauHinhBanDau)
    {
        _cauHinh = cauHinhBanDau ?? throw new ArgumentNullException(nameof(cauHinhBanDau));
        _urlMucTieuGanNhat = _cauHinh.LayUrlKhoiDongDayDu();

        Text = "Nguyệt Cát - Quản Lý & Bán Hàng POS";
        MinimumSize = new Size(1024, 680);
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = MauNenSang;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;

        Icon? icon = CauHinhMayChu.TaiBieuTuongUngDung();
        if (icon is not null)
        {
            Icon = icon;
        }

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = MauNenSang
        };
        _webView.KeyDown += WebView_KeyDown;

        Controls.Add(_webView);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await KhoiTaoWebView2Async();
    }

    private async Task KhoiTaoWebView2Async()
    {
        try
        {
            string thuMucDuLieuWebView = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NguyetCatPOS",
                "WebView2Data");
            Directory.CreateDirectory(thuMucDuLieuWebView);

            _moiTruongWebView = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: thuMucDuLieuWebView);

            await _webView.EnsureCoreWebView2Async(_moiTruongWebView);

            CoreWebView2 core = _webView.CoreWebView2;
            ApDungCaiDatWebView(core);

            core.PermissionRequested += CoreWebView2_PermissionRequested;
            core.NewWindowRequested += CoreWebView2_NewWindowRequested;
            core.NavigationStarting += CoreWebView2_NavigationStarting;
            core.NavigationCompleted += CoreWebView2_NavigationCompleted;
            core.WebMessageReceived += CoreWebView2_WebMessageReceived;

            DieuHuongToiUrl(_cauHinh.LayUrlKhoiDongDayDu());
        }
        catch (Exception ex) when (LaLoiThieuWebView2Runtime(ex))
        {
            XuLyThieuWebView2Runtime();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Không thể khởi tạo trình hiển thị ứng dụng Nguyệt Cát POS:\n{ex.Message}",
                "Lỗi khởi tạo ứng dụng",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Close();
        }
    }

    private static bool LaLoiThieuWebView2Runtime(Exception ex)
    {
        return ex is WebView2RuntimeNotFoundException
            || ex.InnerException is WebView2RuntimeNotFoundException;
    }

    private void XuLyThieuWebView2Runtime()
    {
        DialogResult luaChon = MessageBox.Show(
            this,
            "Máy tính chưa cài đặt thành phần Microsoft Edge WebView2 Runtime cần thiết để chạy ứng dụng Nguyệt Cát POS.\n\n"
            + "Bạn có muốn mở trang tải xuống chính thức của Microsoft ngay bây giờ không?",
            "Thiếu Microsoft Edge WebView2 Runtime",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (luaChon == DialogResult.Yes)
        {
            MoTrinhDuyetMacDinh(LinkTaiWebView2Runtime);
        }

        Close();
    }

    private static void ApDungCaiDatWebView(CoreWebView2 core)
    {
        CoreWebView2Settings settings = core.Settings;
        settings.AreDefaultContextMenusEnabled = true;
        settings.IsStatusBarEnabled = false;
        settings.AreDefaultScriptDialogsEnabled = true;
        settings.IsWebMessageEnabled = true;
        settings.IsBuiltInErrorPageEnabled = false;

#if DEBUG
        settings.AreDevToolsEnabled = true;
#else
        settings.AreDevToolsEnabled = false;
#endif
    }

    private void DieuHuongToiUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || _webView.CoreWebView2 is null)
        {
            return;
        }

        _urlMucTieuGanNhat = url;
        _dangHienThiTrangLoi = false;
        _webView.CoreWebView2.Navigate(url);
    }

    private void TaiLaiTrangHienTai()
    {
        if (_webView.CoreWebView2 is null)
        {
            return;
        }

        if (_dangHienThiTrangLoi)
        {
            string urlThuLai = !string.IsNullOrWhiteSpace(_urlMucTieuGanNhat)
                ? _urlMucTieuGanNhat
                : _cauHinh.LayUrlKhoiDongDayDu();
            DieuHuongToiUrl(urlThuLai);
            return;
        }

        _webView.CoreWebView2.Reload();
    }

    private void CoreWebView2_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.Uri)
            && (e.Uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            _urlMucTieuGanNhat = e.Uri;
            _dangHienThiTrangLoi = false;
        }
    }

    private void CoreWebView2_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (_dangNapHtmlTrangLoi)
        {
            _dangNapHtmlTrangLoi = false;
            _dangHienThiTrangLoi = true;
            return;
        }

        if (e.IsSuccess)
        {
            _dangHienThiTrangLoi = false;
            return;
        }

        if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled
            || e.WebErrorStatus == CoreWebView2WebErrorStatus.ConnectionAborted)
        {
            return;
        }

        // Nếu máy chủ web đang trực tuyến và trả về trang lỗi nghiệp vụ/phân quyền (400..501), giữ nguyên phản hồi từ máy chủ
        if (e.HttpStatusCode >= 400 && e.HttpStatusCode < 502)
        {
            return;
        }

        if (_webView.CoreWebView2 is null)
        {
            return;
        }

        _dangNapHtmlTrangLoi = true;
        string htmlDuPhong = TaoHtmlTrangMatKetNoi(_urlMucTieuGanNhat, e.WebErrorStatus, e.HttpStatusCode);
        _webView.NavigateToString(htmlDuPhong);
    }

    private void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!_dangHienThiTrangLoi)
        {
            return;
        }

        string? thongDiep;
        try
        {
            thongDiep = e.TryGetWebMessageAsString();
        }
        catch
        {
            return;
        }

        if (string.Equals(thongDiep, "THU_KET_NOI_LAI", StringComparison.Ordinal))
        {
            BeginInvoke(TaiLaiTrangHienTai);
        }
        else if (string.Equals(thongDiep, "DOI_DIA_CHI_MAY_CHU", StringComparison.Ordinal))
        {
            BeginInvoke(MoHopThoaiCauHinhMayChu);
        }
    }

    private void CoreWebView2_PermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        if (LaCungOriginCauHinh(e.Uri)
            && (e.PermissionKind == CoreWebView2PermissionKind.Camera
                || e.PermissionKind == CoreWebView2PermissionKind.ClipboardRead))
        {
            e.State = CoreWebView2PermissionState.Allow;
            e.Handled = true;
        }
    }

    private async void CoreWebView2_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        bool laCuaSoNoiBo = string.IsNullOrWhiteSpace(e.Uri)
            || e.Uri.Equals("about:blank", StringComparison.OrdinalIgnoreCase);

        Uri? targetUri = null;
        if (!laCuaSoNoiBo && Uri.TryCreate(e.Uri, UriKind.Absolute, out targetUri))
        {
            laCuaSoNoiBo = LaCungHostCauHinh(targetUri);
        }

        if (laCuaSoNoiBo)
        {
            if (_moiTruongWebView is null)
            {
                return;
            }

            CoreWebView2Deferral deferral = e.GetDeferral();
            try
            {
                var cuaSoIn = new Form
                {
                    Text = "Nguyệt Cát - Xem & In chứng từ",
                    Size = new Size(980, 740),
                    MinimumSize = new Size(480, 420),
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = MauNenSang,
                    AutoScaleMode = AutoScaleMode.Dpi
                };

                if (Icon is not null)
                {
                    cuaSoIn.Icon = Icon;
                }

                var webViewPhu = new WebView2
                {
                    Dock = DockStyle.Fill,
                    DefaultBackgroundColor = MauNenSang
                };
                cuaSoIn.Controls.Add(webViewPhu);
                cuaSoIn.Show(this);

                await webViewPhu.EnsureCoreWebView2Async(_moiTruongWebView);
                CoreWebView2 corePhu = webViewPhu.CoreWebView2;
                ApDungCaiDatWebView(corePhu);

                corePhu.PermissionRequested += CoreWebView2_PermissionRequested;
                corePhu.WindowCloseRequested += (_, _) => cuaSoIn.Close();
                corePhu.DocumentTitleChanged += (_, _) =>
                {
                    string tieuDeTrang = corePhu.DocumentTitle;
                    if (!string.IsNullOrWhiteSpace(tieuDeTrang))
                    {
                        cuaSoIn.Text = $"{tieuDeTrang} - Nguyệt Cát";
                    }
                };
                corePhu.NewWindowRequested += (_, argsPhu) =>
                {
                    if (Uri.TryCreate(argsPhu.Uri, UriKind.Absolute, out Uri? uriNgoai)
                        && !LaCungHostCauHinh(uriNgoai))
                    {
                        argsPhu.Handled = true;
                        MoTrinhDuyetMacDinh(uriNgoai.AbsoluteUri);
                    }
                };

                e.NewWindow = corePhu;
                e.Handled = true;
            }
            catch
            {
                // Nếu cửa sổ phụ bị đóng sớm, giải phóng deferral an toàn
            }
            finally
            {
                deferral.Complete();
            }

            return;
        }

        e.Handled = true;
        if (targetUri is not null
            && (targetUri.Scheme == Uri.UriSchemeHttp || targetUri.Scheme == Uri.UriSchemeHttps))
        {
            MoTrinhDuyetMacDinh(targetUri.AbsoluteUri);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (ThuXuLyPhimTat(e))
        {
            return;
        }

        base.OnKeyDown(e);
    }

    private void WebView_KeyDown(object? sender, KeyEventArgs e)
    {
        // WebView2 WinForms chuyển tiếp sự kiện AcceleratorKeyPressed của Chromium sang KeyDown;
        // đặt e.Handled = true sẽ báo cho CoreWebView2 chặn hành vi mặc định và ưu tiên phím tắt ứng dụng.
        ThuXuLyPhimTat(e);
    }

    private bool ThuXuLyPhimTat(KeyEventArgs e)
    {
        if (e.Handled)
        {
            return true;
        }

        // Ctrl + Shift + U: Mở hộp thoại cấu hình máy chủ bất cứ lúc nào
        if (e.Control && e.Shift && !e.Alt && e.KeyCode == Keys.U)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            BeginInvoke(MoHopThoaiCauHinhMayChu);
            return true;
        }

        // F5 hoặc Ctrl + R: Tải lại trang hiện tại
        if ((!e.Alt && !e.Shift && e.KeyCode == Keys.F5)
            || (e.Control && !e.Shift && !e.Alt && e.KeyCode == Keys.R))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            BeginInvoke(TaiLaiTrangHienTai);
            return true;
        }

        // F11: Bật / tắt chế độ toàn màn hình Kiosk cho quầy thu ngân POS
        if (!e.Control && !e.Shift && !e.Alt && e.KeyCode == Keys.F11)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            BeginInvoke(ChuyenDoiToanManHinhKiosk);
            return true;
        }

        return false;
    }

    private void MoHopThoaiCauHinhMayChu()
    {
        if (_dangMoHopThoaiCauHinh || IsDisposed)
        {
            return;
        }

        _dangMoHopThoaiCauHinh = true;
        try
        {
            using var hopThoai = new CauHinhMayChuForm(_cauHinh);
            if (hopThoai.ShowDialog(this) == DialogResult.OK && hopThoai.CauHinhDaLuu is not null)
            {
                _cauHinh = hopThoai.CauHinhDaLuu;
                DieuHuongToiUrl(_cauHinh.LayUrlKhoiDongDayDu());
            }
        }
        finally
        {
            _dangMoHopThoaiCauHinh = false;
        }
    }

    private void ChuyenDoiToanManHinhKiosk()
    {
        SuspendLayout();
        try
        {
            if (!_dangToanManHinhKiosk)
            {
                _trangThaiTruocKiosk = WindowState;
                _kichThuocTruocKiosk = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

                // Đưa về Normal trước khi bỏ viền để Windows phủ kín toàn bộ thanh Taskbar
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
                WindowState = FormWindowState.Maximized;
                _dangToanManHinhKiosk = true;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = FormWindowState.Normal;
                if (_kichThuocTruocKiosk.Width >= MinimumSize.Width && _kichThuocTruocKiosk.Height >= MinimumSize.Height)
                {
                    Bounds = _kichThuocTruocKiosk;
                }

                WindowState = _trangThaiTruocKiosk;
                _dangToanManHinhKiosk = false;
            }
        }
        finally
        {
            ResumeLayout();
        }
    }

    private bool LaCungOriginCauHinh(string? requestUri)
    {
        if (!Uri.TryCreate(requestUri, UriKind.Absolute, out Uri? uriYeuCau)
            || !Uri.TryCreate(_cauHinh.ServerUrl, UriKind.Absolute, out Uri? uriMayChu))
        {
            return false;
        }

        return string.Equals(uriYeuCau.Scheme, uriMayChu.Scheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(uriYeuCau.Host, uriMayChu.Host, StringComparison.OrdinalIgnoreCase)
            && uriYeuCau.Port == uriMayChu.Port;
    }

    private bool LaCungHostCauHinh(Uri targetUri)
    {
        if (!Uri.TryCreate(_cauHinh.ServerUrl, UriKind.Absolute, out Uri? uriMayChu))
        {
            return false;
        }

        return string.Equals(targetUri.Host, uriMayChu.Host, StringComparison.OrdinalIgnoreCase);
    }

    private static void MoTrinhDuyetMacDinh(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch
        {
            // Bỏ qua nếu hệ điều hành không có trình duyệt mặc định
        }
    }

    private static string TaoHtmlTrangMatKetNoi(
        string urlMucTieu,
        CoreWebView2WebErrorStatus maLoiWebView,
        int maHttp)
    {
        string urlAnToan = WebUtility.HtmlEncode(urlMucTieu);
        string chiTietKyThuat = maHttp > 0
            ? $"Mã phản hồi máy chủ: HTTP {maHttp} ({WebUtility.HtmlEncode(maLoiWebView.ToString())})"
            : $"Trạng thái kết nối: {WebUtility.HtmlEncode(maLoiWebView.ToString())}";

        return $$"""
<!DOCTYPE html>
<html lang="vi">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Mất kết nối máy chủ - Nguyệt Cát POS</title>
    <style>
        * { box-sizing: border-box; margin: 0; padding: 0; }
        body {
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, sans-serif;
            background-color: #F5F6F8;
            color: #111827;
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 24px;
            user-select: none;
        }
        .card {
            background: #FFFFFF;
            width: 100%;
            max-width: 560px;
            border-radius: 14px;
            border: 1px solid #E5E7EB;
            box-shadow: 0 12px 32px rgba(17, 24, 39, 0.06);
            overflow: hidden;
        }
        .top-bar {
            height: 5px;
            background: #0070F4;
        }
        .content {
            padding: 32px 36px 28px;
        }
        .brand-row {
            display: flex;
            align-items: center;
            gap: 12px;
            margin-bottom: 20px;
        }
        .brand-badge {
            width: 42px;
            height: 42px;
            border-radius: 10px;
            background: #0070F4;
            color: #FFFFFF;
            font-weight: 700;
            font-size: 16px;
            letter-spacing: 0.5px;
            display: flex;
            align-items: center;
            justify-content: center;
            flex-shrink: 0;
        }
        .brand-name {
            font-size: 14px;
            font-weight: 600;
            color: #4B5563;
            text-transform: uppercase;
            letter-spacing: 0.6px;
        }
        h1 {
            font-size: 19px;
            line-height: 1.45;
            font-weight: 700;
            color: #111827;
            margin-bottom: 12px;
        }
        p.desc {
            font-size: 14.5px;
            line-height: 1.6;
            color: #4B5563;
            margin-bottom: 18px;
        }
        .info-box {
            background: #F8FAFC;
            border: 1px solid #E2E8F0;
            border-radius: 8px;
            padding: 12px 14px;
            margin-bottom: 24px;
            font-size: 13px;
            color: #334155;
            word-break: break-all;
        }
        .info-box div + div {
            margin-top: 6px;
            color: #64748B;
            font-size: 12.5px;
        }
        .actions {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
        }
        button {
            font-family: inherit;
            font-size: 14.5px;
            font-weight: 600;
            padding: 11px 20px;
            border-radius: 8px;
            cursor: pointer;
            transition: background-color 0.15s ease, border-color 0.15s ease;
        }
        .btn-primary {
            background: #0070F4;
            color: #FFFFFF;
            border: 1px solid #0070F4;
            flex: 1;
            min-width: 170px;
        }
        .btn-primary:hover {
            background: #005AD0;
            border-color: #005AD0;
        }
        .btn-primary:disabled {
            background: #93C5FD;
            border-color: #93C5FD;
            cursor: wait;
        }
        .btn-secondary {
            background: #FFFFFF;
            color: #1F2937;
            border: 1px solid #D1D5DB;
            flex: 1;
            min-width: 170px;
        }
        .btn-secondary:hover {
            background: #F9FAFB;
            border-color: #9CA3AF;
        }
        .shortcuts {
            margin-top: 22px;
            padding-top: 16px;
            border-top: 1px solid #F1F5F9;
            font-size: 12.5px;
            color: #6B7280;
            display: flex;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 8px;
        }
        kbd {
            background: #F3F4F6;
            border: 1px solid #D1D5DB;
            border-radius: 4px;
            padding: 1px 6px;
            font-family: Consolas, monospace;
            font-size: 11.5px;
            color: #374151;
        }
    </style>
</head>
<body>
    <div class="card">
        <div class="top-bar"></div>
        <div class="content">
            <div class="brand-row">
                <div class="brand-badge">NC</div>
                <div class="brand-name">Nguyệt Cát - Quản Lý &amp; Bán Hàng POS</div>
            </div>
            <h1>Không thể kết nối tới máy chủ (hoặc máy chủ Azure đang khởi động lại trong 15-30 giây)</h1>
            <p class="desc">
                Vui lòng kiểm tra kết nối mạng Internet, đảm bảo dịch vụ máy chủ đã bật hoặc chờ giây lát để máy chủ đám mây hoàn tất khởi động rồi nhấn thử lại.
            </p>
            <div class="info-box">
                <div><strong>Địa chỉ đang kết nối:</strong> {{urlAnToan}}</div>
                <div>{{chiTietKyThuat}}</div>
            </div>
            <div class="actions">
                <button type="button" id="btnRetry" class="btn-primary" onclick="thuKetNoiLai()">Thử kết nối lại</button>
                <button type="button" id="btnConfig" class="btn-secondary" onclick="doiDiaChiMayChu()">Đổi địa chỉ máy chủ</button>
            </div>
            <div class="shortcuts">
                <span><kbd>F5</kbd> Thử lại</span>
                <span><kbd>Ctrl + Shift + U</kbd> Cấu hình máy chủ</span>
                <span><kbd>F11</kbd> Toàn màn hình</span>
            </div>
        </div>
    </div>
    <script>
        function thuKetNoiLai() {
            var btn = document.getElementById('btnRetry');
            if (btn) {
                btn.disabled = true;
                btn.innerText = 'Đang kết nối lại...';
            }
            if (window.chrome && window.chrome.webview) {
                window.chrome.webview.postMessage('THU_KET_NOI_LAI');
            }
        }
        function doiDiaChiMayChu() {
            if (window.chrome && window.chrome.webview) {
                window.chrome.webview.postMessage('DOI_DIA_CHI_MAY_CHU');
            }
        }
    </script>
</body>
</html>
""";
    }
}
