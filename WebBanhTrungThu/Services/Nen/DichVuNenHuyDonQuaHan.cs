using WebBanhTrungThu.Services.Interfaces;

namespace WebBanhTrungThu.Services.Nen
{
    /// <summary>
    /// Tiến trình nền chạy liên tục trong suốt vòng đời ứng dụng, định kỳ mỗi 60 giây
    /// kiểm tra và tự động hủy các đơn hàng QR MoMo quá hạn 15 phút (hoàn kho FEFO & hoàn điểm VIP)
    /// ngay cả khi khách hàng đã đóng trình duyệt, đồng thời mỗi 6 giờ dọn dẹp phiên khách vãng lai quá hạn.
    /// </summary>
    public class DichVuNenHuyDonQuaHan : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ITrangThaiHoatDongNen _trangThaiNen;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DichVuNenHuyDonQuaHan> _logger;

        public DichVuNenHuyDonQuaHan(
            IServiceScopeFactory scopeFactory,
            ITrangThaiHoatDongNen trangThaiNen,
            IConfiguration configuration,
            ILogger<DichVuNenHuyDonQuaHan> logger)
        {
            _scopeFactory = scopeFactory;
            _trangThaiNen = trangThaiNen;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_configuration.GetValue("CauHinhCloud:BatDichVuNen", true))
            {
                _logger.LogInformation("DichVuNenHuyDonQuaHan đang tắt theo cấu hình CauHinhCloud:BatDichVuNen = false.");
                return;
            }

            // Chờ 10 giây để KhoiTaoCsdl hoàn tất di trú bảng/cột trước chu kỳ đầu tiên
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            using var boDem = new PeriodicTimer(TimeSpan.FromSeconds(60));

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    bool canKiemTraQr = _trangThaiNen.CoDonQrDangCho;
                    bool canDonPhien = _trangThaiNen.CanDonDepPhienKhachVangLai(TimeSpan.FromHours(6));

                    if (canKiemTraQr || canDonPhien)
                    {
                        using var scope = _scopeFactory.CreateScope();

                        if (canKiemTraQr)
                        {
                            var dichVuMoMo = scope.ServiceProvider.GetRequiredService<IDichVuCongThanhToanMoMo>();
                            var (soDonDaHuy, soDonConCho) = await dichVuMoMo.KiemTraVaHuyDonQrQuaHanChiTietAsync();
                            _trangThaiNen.CapNhatTrangThaiDonQrDangCho(soDonConCho > 0);

                            if (soDonDaHuy > 0)
                            {
                                _logger.LogInformation("DichVuNenHuyDonQuaHan đã tự động hủy {SoDonDaHuy} đơn QR quá hạn 15 phút.", soDonDaHuy);
                            }
                        }

                        if (canDonPhien)
                        {
                            var dichVuGioHang = scope.ServiceProvider.GetRequiredService<IDichVuGioHang>();
                            int soPhienDaDon = await dichVuGioHang.DonDepPhienKhachVangLaiQuaHanAsync(stoppingToken);
                            _trangThaiNen.DanhDauDaDonDepPhien();

                            if (soPhienDaDon > 0)
                            {
                                _logger.LogInformation(
                                    "DichVuNenHuyDonQuaHan đã dọn dẹp {SoPhienDaDon} phiên khách vãng lai quá hạn.",
                                    soPhienDaDon);
                            }
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi kiểm tra đơn QR quá hạn");
                }

                try
                {
                    if (!await boDem.WaitForNextTickAsync(stoppingToken))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
