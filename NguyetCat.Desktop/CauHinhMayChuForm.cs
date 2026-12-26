using System.Net.Http.Headers;

namespace NguyetCat.Desktop;

public sealed class CauHinhMayChuForm : Form
{
    private static readonly Color MauNenTrang = ColorTranslator.FromHtml("#FFFFFF");
    private static readonly Color MauXanhChuDao = ColorTranslator.FromHtml("#0070F4");
    private static readonly Color MauXanhDamHover = ColorTranslator.FromHtml("#005AD0");
    private static readonly Color MauXanhNhat = ColorTranslator.FromHtml("#EFF6FF");
    private static readonly Color MauVienXanhNhat = ColorTranslator.FromHtml("#BFDBFE");
    private static readonly Color MauNenTheNhe = ColorTranslator.FromHtml("#F8FAFC");
    private static readonly Color MauVienXam = ColorTranslator.FromHtml("#D1D5DB");
    private static readonly Color MauChuChinh = ColorTranslator.FromHtml("#111827");
    private static readonly Color MauChuPhu = ColorTranslator.FromHtml("#4B5563");
    private static readonly Color MauThanhCong = ColorTranslator.FromHtml("#15803D");
    private static readonly Color MauNenThanhCong = ColorTranslator.FromHtml("#F0FDF4");
    private static readonly Color MauLoi = ColorTranslator.FromHtml("#DC2626");
    private static readonly Color MauNenLoi = ColorTranslator.FromHtml("#FEF2F2");

    private static readonly HttpClient HttpKiemTra = TaoHttpClientKiemTra();

    private readonly TextBox _txtServerUrl;
    private readonly RadioButton _radThuNganPos;
    private readonly RadioButton _radQuanTriAdmin;
    private readonly Button _btnKiemTraKetNoi;
    private readonly Panel _pnlHopTrangThai;
    private readonly Label _lblTrangThaiKetNoi;
    private readonly Button _btnLuuVaMo;
    private readonly Button _btnHuy;

    private CancellationTokenSource? _ctsKiemTra;

    public CauHinhMayChu? CauHinhDaLuu { get; private set; }

    public CauHinhMayChuForm(CauHinhMayChu? cauHinhHienTai)
    {
        Text = "Cấu hình kết nối máy chủ - Nguyệt Cát";
        BackColor = MauNenTrang;
        ForeColor = MauChuChinh;
        Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = cauHinhHienTai is null;
        StartPosition = cauHinhHienTai is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        ClientSize = new Size(560, 445);

        Icon? icon = CauHinhMayChu.TaiBieuTuongUngDung();
        if (icon is not null)
        {
            Icon = icon;
        }

        var thanhMauDinh = new Panel
        {
            Dock = DockStyle.Top,
            Height = 4,
            BackColor = MauXanhChuDao
        };

        var khungChinh = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(26, 20, 26, 20),
            BackColor = MauNenTrang
        };
        khungChinh.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        khungChinh.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 0: Tiêu đề
        khungChinh.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 1: Nhãn URL
        khungChinh.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 2: Ô nhập URL
        khungChinh.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 3: Màn hình khởi động
        khungChinh.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 4: Nút kiểm tra kết nối
        khungChinh.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // 5: Trạng thái kết nối
        khungChinh.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 6: Nút Lưu & Hủy

        // 0. Khối tiêu đề
        var pnlTieuDe = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 14)
        };

        var lblTieuDe = new Label
        {
            Text = "Thiết lập kết nối máy chủ Nguyệt Cát",
            Font = new Font("Segoe UI Semibold", 13.5F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = MauChuChinh,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4)
        };

        var lblMoTa = new Label
        {
            Text = "Nhập địa chỉ máy chủ Azure App Service, Cloudflare Tunnel hoặc máy chủ nội bộ.",
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = MauChuPhu,
            AutoSize = true,
            Margin = new Padding(0)
        };

        pnlTieuDe.Controls.Add(lblTieuDe);
        pnlTieuDe.Controls.Add(lblMoTa);

        // 1. Nhãn Địa chỉ máy chủ
        var lblServerUrl = new Label
        {
            Text = "Địa chỉ máy chủ (URL):",
            Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = MauChuChinh,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };

        // 2. Ô nhập Địa chỉ máy chủ
        _txtServerUrl = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10.25F, FontStyle.Regular, GraphicsUnit.Point),
            PlaceholderText = "https://ten-app.azurewebsites.net hoặc http://localhost:5138",
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 0, 16)
        };

        // 3. Khối chọn Màn hình khởi động
        var lblManHinhKhoiDong = new Label
        {
            Text = "Màn hình khởi động:",
            Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = MauChuChinh,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };

        var pnlLuaChon = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = MauNenTheNhe,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(0)
        };
        pnlLuaChon.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _radThuNganPos = new RadioButton
        {
            Text = "Thu ngân POS (/Admin/BanHangPos/DangNhap)",
            AutoSize = true,
            Checked = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = MauChuChinh,
            Margin = new Padding(2, 2, 2, 6),
            Cursor = Cursors.Hand
        };

        _radQuanTriAdmin = new RadioButton
        {
            Text = "Quản trị Admin (/Admin/Dashboard/Index)",
            AutoSize = true,
            Checked = false,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = MauChuChinh,
            Margin = new Padding(2, 2, 2, 2),
            Cursor = Cursors.Hand
        };

        pnlLuaChon.Controls.Add(_radThuNganPos, 0, 0);
        pnlLuaChon.Controls.Add(_radQuanTriAdmin, 0, 1);

        var tblKhoiDong = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 14)
        };
        tblKhoiDong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblKhoiDong.Controls.Add(lblManHinhKhoiDong, 0, 0);
        tblKhoiDong.Controls.Add(pnlLuaChon, 0, 1);

        // 4. Nút Kiểm tra kết nối
        var pnlNutKiemTra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 10)
        };

        _btnKiemTraKetNoi = new Button
        {
            Text = "Kiểm tra kết nối",
            AutoSize = true,
            MinimumSize = new Size(152, 36),
            Padding = new Padding(12, 4, 12, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = MauXanhNhat,
            ForeColor = MauXanhChuDao,
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold, GraphicsUnit.Point),
            Cursor = Cursors.Hand,
            Margin = new Padding(0)
        };
        _btnKiemTraKetNoi.FlatAppearance.BorderColor = MauVienXanhNhat;
        _btnKiemTraKetNoi.FlatAppearance.BorderSize = 1;
        _btnKiemTraKetNoi.Click += BtnKiemTraKetNoi_Click;

        pnlNutKiemTra.Controls.Add(_btnKiemTraKetNoi);

        // 5. Khung hiển thị trạng thái kết nối
        _pnlHopTrangThai = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = MauNenTheNhe,
            Padding = new Padding(12, 10, 12, 10),
            Margin = new Padding(0, 0, 0, 16)
        };

        _lblTrangThaiKetNoi = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Nhấn \"Kiểm tra kết nối\" để xác minh phản hồi từ máy chủ (/healthz).",
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = MauChuPhu,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        _pnlHopTrangThai.Controls.Add(_lblTrangThaiKetNoi);

        // 6. Hàng nút Lưu & Mở ứng dụng / Hủy
        var pnlChanTrang = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0)
        };

        _btnLuuVaMo = new Button
        {
            Text = "Lưu & Mở ứng dụng",
            AutoSize = true,
            MinimumSize = new Size(176, 40),
            Padding = new Padding(16, 6, 16, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = MauXanhChuDao,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold, GraphicsUnit.Point),
            Cursor = Cursors.Hand,
            Margin = new Padding(10, 0, 0, 0)
        };
        _btnLuuVaMo.FlatAppearance.BorderSize = 0;
        _btnLuuVaMo.FlatAppearance.MouseOverBackColor = MauXanhDamHover;
        _btnLuuVaMo.Click += BtnLuuVaMo_Click;

        _btnHuy = new Button
        {
            Text = "Hủy",
            AutoSize = true,
            MinimumSize = new Size(96, 40),
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = MauNenTrang,
            ForeColor = MauChuPhu,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
            Cursor = Cursors.Hand,
            DialogResult = DialogResult.Cancel,
            Margin = new Padding(0)
        };
        _btnHuy.FlatAppearance.BorderColor = MauVienXam;
        _btnHuy.FlatAppearance.BorderSize = 1;

        pnlChanTrang.Controls.Add(_btnLuuVaMo);
        pnlChanTrang.Controls.Add(_btnHuy);

        khungChinh.Controls.Add(pnlTieuDe, 0, 0);
        khungChinh.Controls.Add(lblServerUrl, 0, 1);
        khungChinh.Controls.Add(_txtServerUrl, 0, 2);
        khungChinh.Controls.Add(tblKhoiDong, 0, 3);
        khungChinh.Controls.Add(pnlNutKiemTra, 0, 4);
        khungChinh.Controls.Add(_pnlHopTrangThai, 0, 5);
        khungChinh.Controls.Add(pnlChanTrang, 0, 6);

        Controls.Add(khungChinh);
        Controls.Add(thanhMauDinh);

        AcceptButton = _btnLuuVaMo;
        CancelButton = _btnHuy;

        NapDuLieuHienTai(cauHinhHienTai);
    }

    private void NapDuLieuHienTai(CauHinhMayChu? cauHinh)
    {
        if (cauHinh is null)
        {
            return;
        }

        _txtServerUrl.Text = cauHinh.ServerUrl;
        bool laAdmin = string.Equals(
            CauHinhMayChu.ChuanHoaTrangKhoiDong(cauHinh.TrangKhoiDong),
            CauHinhMayChu.TrangQuanTriAdmin,
            StringComparison.OrdinalIgnoreCase);

        _radQuanTriAdmin.Checked = laAdmin;
        _radThuNganPos.Checked = !laAdmin;
    }

    private string LayTrangKhoiDongDangChon()
    {
        return _radQuanTriAdmin.Checked
            ? CauHinhMayChu.TrangQuanTriAdmin
            : CauHinhMayChu.TrangPosMacDinh;
    }

    private async void BtnKiemTraKetNoi_Click(object? sender, EventArgs e)
    {
        if (!CauHinhMayChu.KiemTraHopLeServerUrl(_txtServerUrl.Text, out _, out string thongBaoLoi))
        {
            CapNhatTrangThai(thongBaoLoi, laThanhCong: false, laDangXuLy: false);
            _txtServerUrl.Focus();
            return;
        }

        string serverChuanHoa = CauHinhMayChu.ChuanHoaServerUrl(_txtServerUrl.Text);
        _txtServerUrl.Text = serverChuanHoa;
        string urlHealthz = $"{serverChuanHoa}/healthz";

        _ctsKiemTra?.Cancel();
        _ctsKiemTra?.Dispose();
        _ctsKiemTra = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        CancellationToken token = _ctsKiemTra.Token;

        _btnKiemTraKetNoi.Enabled = false;
        CapNhatTrangThai($"Đang kiểm tra kết nối tới {urlHealthz} ...", laThanhCong: false, laDangXuLy: true);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, urlHealthz);
            using HttpResponseMessage response = await HttpKiemTra.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                token);

            if (IsDisposed || Disposing)
            {
                return;
            }

            if (response.IsSuccessStatusCode)
            {
                CapNhatTrangThai(
                    $"Kết nối máy chủ thành công (HTTP {(int)response.StatusCode} - Máy chủ sẵn sàng hoạt động).",
                    laThanhCong: true,
                    laDangXuLy: false);
            }
            else
            {
                CapNhatTrangThai(
                    $"Không thể xác nhận máy chủ: Phản hồi mã lỗi HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).",
                    laThanhCong: false,
                    laDangXuLy: false);
            }
        }
        catch (OperationCanceledException)
        {
            if (!IsDisposed && !Disposing)
            {
                CapNhatTrangThai(
                    "Hết thời gian chờ phản hồi (quá 8 giây). Máy chủ chưa bật hoặc đang khởi động lại trên Azure.",
                    laThanhCong: false,
                    laDangXuLy: false);
            }
        }
        catch (HttpRequestException ex)
        {
            if (!IsDisposed && !Disposing)
            {
                CapNhatTrangThai(
                    $"Lỗi kết nối mạng tới máy chủ: {ex.Message}",
                    laThanhCong: false,
                    laDangXuLy: false);
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing)
            {
                CapNhatTrangThai(
                    $"Không thể kiểm tra kết nối: {ex.Message}",
                    laThanhCong: false,
                    laDangXuLy: false);
            }
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                _btnKiemTraKetNoi.Enabled = true;
            }
        }
    }

    private void BtnLuuVaMo_Click(object? sender, EventArgs e)
    {
        if (!CauHinhMayChu.KiemTraHopLeServerUrl(_txtServerUrl.Text, out _, out string thongBaoLoi))
        {
            CapNhatTrangThai(thongBaoLoi, laThanhCong: false, laDangXuLy: false);
            _txtServerUrl.Focus();
            return;
        }

        var cauHinhMoi = new CauHinhMayChu
        {
            ServerUrl = CauHinhMayChu.ChuanHoaServerUrl(_txtServerUrl.Text),
            TrangKhoiDong = LayTrangKhoiDongDangChon()
        };

        try
        {
            CauHinhMayChu.LuuCauHinh(cauHinhMoi);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Không thể ghi tệp cấu hình vào thư mục người dùng:\n{ex.Message}",
                "Lỗi lưu cấu hình",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        CauHinhDaLuu = cauHinhMoi;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void CapNhatTrangThai(string noiDung, bool laThanhCong, bool laDangXuLy)
    {
        _lblTrangThaiKetNoi.Text = noiDung;

        if (laDangXuLy)
        {
            _pnlHopTrangThai.BackColor = MauXanhNhat;
            _lblTrangThaiKetNoi.ForeColor = MauXanhChuDao;
        }
        else if (laThanhCong)
        {
            _pnlHopTrangThai.BackColor = MauNenThanhCong;
            _lblTrangThaiKetNoi.ForeColor = MauThanhCong;
        }
        else
        {
            _pnlHopTrangThai.BackColor = MauNenLoi;
            _lblTrangThaiKetNoi.ForeColor = MauLoi;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _ctsKiemTra?.Cancel();
        _ctsKiemTra?.Dispose();
        _ctsKiemTra = null;
        base.OnFormClosing(e);
    }

    private static HttpClient TaoHttpClientKiemTra()
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectTimeout = TimeSpan.FromSeconds(6)
        };

        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(8)
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("NguyetCatDesktop", "1.0"));
        return client;
    }
}
