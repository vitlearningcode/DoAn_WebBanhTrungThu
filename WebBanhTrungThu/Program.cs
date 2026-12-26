using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;
using WebBanhTrungThu.Data;
using WebBanhTrungThu.Hubs;
using WebBanhTrungThu.Middlewares;
using WebBanhTrungThu.Services;
using WebBanhTrungThu.Services.GiaoDien;
using WebBanhTrungThu.Services.GioHang;
using WebBanhTrungThu.Services.Interfaces;
using WebBanhTrungThu.Services.Nen;
using WebBanhTrungThu.Services.QuanTri;
using WebBanhTrungThu.Services.TaiKhoan;
using WebBanhTrungThu.Services.ThanhToan;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký MVC Controllers và Views
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// 2. Đăng ký DbContext kết nối tới SQL Server (42 bảng nghiệp vụ SQL-First, hỗ trợ Azure SQL Serverless Retry)
builder.Services.AddDbContext<CSDLBanhTrungThuContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ChuoiKetNoiCSDL"),
        sql =>
        {
            sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            sql.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(15),
                errorNumbersToAdd: null);
            sql.CommandTimeout(60);
        }));

// 3. Đăng ký các Service nghiệp vụ theo chuẩn Dependency Inversion (Interface -> Implementation)
builder.Services.AddSingleton<ITrangThaiHoatDongNen, TrangThaiHoatDongNen>();
builder.Services.AddScoped<IDichVuHinhAnh, DichVuHinhAnh>();
builder.Services.AddScoped<IDichVuHoiVien, DichVuHoiVien>();
builder.Services.AddScoped<IDichVuHopQuaTuChon, DichVuHopQuaTuChon>();
builder.Services.AddScoped<IDichVuKhuyenMaiGioHang, DichVuKhuyenMaiGioHang>();
builder.Services.AddScoped<IDichVuGioHang, DichVuGioHang>();
builder.Services.AddScoped<IDichVuBaoMatCaptcha, DichVuBaoMatCaptcha>();
builder.Services.AddScoped<IDichVuTinhGiaDonHang, DichVuTinhGiaDonHang>();
builder.Services.AddScoped<IDichVuTonKhoFefo, DichVuTonKhoFefo>();
builder.Services.AddScoped<IDichVuCongThanhToanMoMo, DichVuCongThanhToanMoMo>();
builder.Services.AddScoped<IDichVuThanhToan, DichVuThanhToan>();
builder.Services.AddHostedService<DichVuNenHuyDonQuaHan>();
builder.Services.AddScoped<IDichVuQuanTriSanPham, DichVuQuanTriSanPham>();
builder.Services.AddScoped<IDichVuQuanTriBangGia, DichVuQuanTriBangGia>();
builder.Services.AddScoped<IDichVuQuanTriKhoFefo, DichVuQuanTriKhoFefo>();
builder.Services.AddScoped<IDichVuBaoCaoKhoMisDss, DichVuBaoCaoKhoMisDss>();
builder.Services.AddScoped<IDichVuQuanTriDonHang, DichVuQuanTriDonHang>();
builder.Services.AddScoped<IDichVuBanHangPos, DichVuBanHangPos>();
builder.Services.AddScoped<IDichVuTrangChu, DichVuTrangChu>();
builder.Services.AddScoped<IDichVuChiTietSanPham, DichVuChiTietSanPham>();
builder.Services.AddScoped<IDichVuThongKeVaSoQuy, DichVuThongKeVaSoQuy>();
builder.Services.AddScoped<IDichVuCongNo, DichVuCongNo>();
builder.Services.AddScoped<IDichVuCauHinhHeThong, DichVuCauHinhHeThong>();
builder.Services.AddScoped<IDichVuCaiDatHeThong, DichVuCaiDatHeThong>();
builder.Services.AddScoped<IDichVuNhapKho, DichVuNhapKho>();
builder.Services.AddScoped<IDichVuNhaCungCap, DichVuNhaCungCap>();
builder.Services.AddScoped<IDichVuXuatKho, DichVuXuatKho>();
builder.Services.AddScoped<IDichVuKiemKho, DichVuKiemKho>();
builder.Services.AddScoped<IDichVuQuanTriNhanVien, DichVuQuanTriNhanVien>();
builder.Services.AddScoped<IDichVuHrm, DichVuHrm>();
builder.Services.AddScoped<IDichVuQuanTriVoHop, DichVuQuanTriVoHop>();

// 4. Cấu hình Cookie Authentication thuần
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "NguyetCat_ThanhVienAuth";
        options.LoginPath = "/TaiKhoan/DangNhap";
        options.LogoutPath = "/TaiKhoan/DangXuat";
        options.AccessDeniedPath = "/TaiKhoan/TuChoiTruyCap";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);
                if (!int.TryParse(idClaim, out int maNd) || maNd <= 0 || string.IsNullOrWhiteSpace(roleClaim))
                {
                    return;
                }

                var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                string cacheKey = $"auth_state_{maNd}";

                var authState = await cache.GetOrCreateAsync(cacheKey, async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(20);
                    var db = context.HttpContext.RequestServices.GetRequiredService<CSDLBanhTrungThuContext>();
                    return await db.NguoiDungs
                        .AsNoTracking()
                        .Where(u => u.MaNd == maNd)
                        .Select(u => new
                        {
                            u.TrangThai,
                            u.MaVt,
                            TrangThaiLamViec = u.HoSoNhanVien != null ? u.HoSoNhanVien.TrangThaiLamViec : null
                        })
                        .FirstOrDefaultAsync();
                });

                var staffRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "ADMIN", "QUAN_TRI", "NHAN_VIEN", "THU_NGAN", "NV_BAN_HANG", "GIAO_HANG"
                };

                bool invalid = authState == null
                    || !authState.TrangThai
                    || !string.Equals((authState.MaVt ?? string.Empty).Trim(), roleClaim.Trim(), StringComparison.OrdinalIgnoreCase)
                    || (staffRoles.Contains(roleClaim.Trim())
                        && authState.TrangThaiLamViec != null
                        && !string.Equals(authState.TrangThaiLamViec.Trim(), "DANG_LAM_VIEC", StringComparison.OrdinalIgnoreCase));

                if (invalid)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });

// 4.1. Đăng ký chính sách phân quyền Policy-Based Authorization (.NET 8)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ChinhSachQuanTriHeThong", policy =>
        policy.RequireRole("ADMIN", "QUAN_TRI"));

    options.AddPolicy("ChinhSachTacNghiepBanHang", policy =>
        policy.RequireRole("ADMIN", "QUAN_TRI", "NHAN_VIEN", "THU_NGAN", "NV_BAN_HANG", "GIAO_HANG"));
});

// 5. Đăng ký Session, MemoryCache, SignalR, ForwardedHeaders & HttpContextAccessor
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSignalR();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// 6. Khởi tạo & Chuẩn hóa dữ liệu CSDL khi khởi động (Tách riêng sang Data/KhoiTaoCsdl.cs)
await KhoiTaoCsdl.KhoiTaoVaChuanHoaDuLieuAsync(app);

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// 7. Ánh xạ thư mục kho ảnh trên ổ cứng máy tính thành đường dẫn "/kho-anh-may" (an toàn trên cloud/Linux)
var duongDanAoKhoAnh = builder.Configuration["CauHinhKhoAnh:DuongDanAo"] ?? "/kho-anh-may";
var cauHinhThuMucAnh = builder.Configuration["CauHinhKhoAnh:ThuMucODiaMay"];
var thuMucDuPhong = Path.Combine(app.Environment.ContentRootPath, "App_Data", "KhoAnhMay");
string thuMucODia;

if (string.IsNullOrWhiteSpace(cauHinhThuMucAnh))
{
    thuMucODia = thuMucDuPhong;
}
else if (!Path.IsPathRooted(cauHinhThuMucAnh))
{
    thuMucODia = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, cauHinhThuMucAnh));
}
else
{
    thuMucODia = cauHinhThuMucAnh;
}

static bool DamBaoThuMucCoTheGhi(string path)
{
    Directory.CreateDirectory(path);
    string probeFile = Path.Combine(path, ".write-probe-" + Guid.NewGuid().ToString("N"));
    using (File.Create(probeFile)) { }
    File.Delete(probeFile);
    return true;
}

try
{
    DamBaoThuMucCoTheGhi(thuMucODia);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Không thể khởi tạo/ghi vào thư mục kho ảnh cấu hình '{ThuMuc}'. Tự động chuyển sang thư mục dự phòng '{DuPhong}'.", thuMucODia, thuMucDuPhong);
    thuMucODia = thuMucDuPhong;
    try
    {
        Directory.CreateDirectory(thuMucODia);
    }
    catch (Exception fallbackEx)
    {
        app.Logger.LogWarning(fallbackEx, "Không thể tạo thư mục kho ảnh dự phòng '{DuPhong}'. Bỏ qua ánh xạ /kho-anh-may.", thuMucODia);
        thuMucODia = string.Empty;
    }
}

if (!string.IsNullOrEmpty(thuMucODia))
{
    try
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(thuMucODia),
            RequestPath = duongDanAoKhoAnh
        });
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Không thể ánh xạ PhysicalFileProvider cho thư mục kho ảnh '{ThuMuc}'.", thuMucODia);
    }
}

var trangThaiHoatDongNen = app.Services.GetRequiredService<ITrangThaiHoatDongNen>();
app.Use((context, next) =>
{
    var path = context.Request.Path;
    if (!path.StartsWithSegments("/healthz")
        && !path.StartsWithSegments("/css")
        && !path.StartsWithSegments("/js")
        && !path.StartsWithSegments("/images")
        && !path.StartsWithSegments("/lib")
        && !path.StartsWithSegments("/kho-anh-may")
        && !path.StartsWithSegments("/favicon"))
    {
        trangThaiHoatDongNen.GhiNhanHoatDongNguoiDung();
    }

    return next(context);
});

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// 8. Kích hoạt Middleware tự động cấp mã Phiên Khách Vãng Lai (Guest Cart)
app.UseMiddleware<PhienKhachVangLaiMiddleware>();

// 9. Cấu hình Route cho phân khu Admin (Areas), SignalR Hub, Health Check (zero-DB) và trang khách hàng
app.MapGet("/healthz", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }));
app.MapHub<PosRealtimeHub>("/hubs/pos-realtime");

app.MapControllerRoute(
    name: "pos_login_alias",
    pattern: "pos/login",
    defaults: new { area = "Admin", controller = "BanHangPos", action = "DangNhap" });

app.MapControllerRoute(
    name: "admin_soquy",
    pattern: "Admin/SoQuy",
    defaults: new { area = "Admin", controller = "SoQuyAdmin", action = "Index" });

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
