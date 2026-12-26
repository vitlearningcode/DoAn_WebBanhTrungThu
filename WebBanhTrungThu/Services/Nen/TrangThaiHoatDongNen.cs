namespace WebBanhTrungThu.Services.Nen
{
    /// <summary>
    /// Trạng thái hoạt động trong bộ nhớ (thread-safe Singleton) giúp tiến trình nền
    /// chỉ truy vấn SQL Server khi thực sự có đơn QR đang chờ hoặc có hoạt động người dùng mới.
    /// </summary>
    public interface ITrangThaiHoatDongNen
    {
        bool CoDonQrDangCho { get; }
        DateTime LanHoatDongCuoiUtc { get; }
        DateTime LanDonDepPhienCuoiUtc { get; }

        void DanhDauCoDonQrMoi();
        void CapNhatTrangThaiDonQrDangCho(bool conDonCho);
        void GhiNhanHoatDongNguoiDung();
        bool CanDonDepPhienKhachVangLai(TimeSpan chuKy);
        void DanhDauDaDonDepPhien();
    }

    public sealed class TrangThaiHoatDongNen : ITrangThaiHoatDongNen
    {
        // Khởi tạo = 1 để khi app khởi động sẽ quét kiểm tra 1 lần duy nhất
        private int _coDonQrDangCho = 1;
        private long _lanHoatDongCuoiUtcTicks = DateTime.UtcNow.Ticks;
        private long _lanDonDepPhienCuoiUtcTicks = DateTime.MinValue.Ticks;

        public bool CoDonQrDangCho => Volatile.Read(ref _coDonQrDangCho) == 1;

        public DateTime LanHoatDongCuoiUtc =>
            new DateTime(Interlocked.Read(ref _lanHoatDongCuoiUtcTicks), DateTimeKind.Utc);

        public DateTime LanDonDepPhienCuoiUtc =>
            new DateTime(Interlocked.Read(ref _lanDonDepPhienCuoiUtcTicks), DateTimeKind.Utc);

        public void DanhDauCoDonQrMoi()
        {
            Interlocked.Exchange(ref _coDonQrDangCho, 1);
        }

        public void CapNhatTrangThaiDonQrDangCho(bool conDonCho)
        {
            Interlocked.Exchange(ref _coDonQrDangCho, conDonCho ? 1 : 0);
        }

        public void GhiNhanHoatDongNguoiDung()
        {
            Interlocked.Exchange(ref _lanHoatDongCuoiUtcTicks, DateTime.UtcNow.Ticks);
        }

        public bool CanDonDepPhienKhachVangLai(TimeSpan chuKy)
        {
            var bayGio = DateTime.UtcNow;
            var lanDonCuoi = LanDonDepPhienCuoiUtc;
            var lanHoatDongCuoi = LanHoatDongCuoiUtc;
            return (bayGio - lanDonCuoi) >= chuKy && lanHoatDongCuoi > lanDonCuoi;
        }

        public void DanhDauDaDonDepPhien()
        {
            Interlocked.Exchange(ref _lanDonDepPhienCuoiUtcTicks, DateTime.UtcNow.Ticks);
        }
    }
}
