-- ============================================================================
-- LamMoi_NgayDuLieu_CSDL_BanhTrungThu.sql
-- Làm mới ngày dữ liệu & hạn sử dụng FEFO cho CSDL_BanhTrungThu
-- - Idempotent, chạy an toàn trong 1 giao dịch BEGIN TRAN ... COMMIT
-- - KHÔNG sửa/xóa KhoHinhAnh, LienKetHinhAnh hay bất kỳ cột MaAnhChinh nào
-- - KHÔNG làm thay đổi bất kỳ số tiền VND hay số lượng tồn nào
-- ============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRAN;

    DECLARE @Now DATETIME = GETDATE();
    DECLARE @Today DATE = CAST(@Now AS DATE);
    -- Thứ Hai của tuần hiện tại (không phụ thuộc @@DATEFIRST)
    DECLARE @CurrentMonday DATE = DATEADD(DAY, -(DATEDIFF(DAY, '19000101', @Today) % 7), @Today);
    DECLARE @CurrentSunday DATE = DATEADD(DAY, 6, @CurrentMonday);

    -- ------------------------------------------------------------------------
    -- 1. Làm mới dbo.LoSanXuatBanh (FEFO) & đồng bộ SanPhamBanh.TongTonKho
    -- ------------------------------------------------------------------------
    -- Giữ lô cận date demo KD-08 & DK-08 (XA_CAN_DATE / PhanTramGiamCanDate > 0)
    -- ở trạng thái cận hạn (+5 ngày) để cảnh báo FEFO trên Dashboard luôn hoạt động
    UPDATE l
    SET l.NgaySanXuat = DATEADD(DAY, -25, @Today),
        l.HanSuDung   = DATEADD(DAY, 5, @Today),
        l.TrangThaiLo = 'XA_CAN_DATE'
    FROM dbo.LoSanXuatBanh l
    INNER JOIN dbo.SanPhamBanh sp ON l.MaBanh = sp.MaBanh
    WHERE sp.MaSKU IN ('KD-08', 'DK-08')
      AND (l.TrangThaiLo = 'XA_CAN_DATE' OR l.PhanTramGiamCanDate > 0)
      AND l.TrangThaiLo <> 'DA_HUY';

    -- Cập nhật các lô đang hoạt động còn lại sang hạn mới hợp lệ
    UPDATE l
    SET l.NgaySanXuat = DATEADD(DAY, -10, @Today),
        l.HanSuDung   = DATEADD(DAY, 45 + (l.MaLo % 20), @Today),
        l.TrangThaiLo = 'DANG_BAN'
    FROM dbo.LoSanXuatBanh l
    INNER JOIN dbo.SanPhamBanh sp ON l.MaBanh = sp.MaBanh
    WHERE l.TrangThaiLo <> 'DA_HUY'
      AND NOT (
          sp.MaSKU IN ('KD-08', 'DK-08')
          AND (l.TrangThaiLo = 'XA_CAN_DATE' OR l.PhanTramGiamCanDate > 0)
      );

    -- Đồng bộ chính xác SanPhamBanh.TongTonKho (không chạm MaAnhChinh)
    UPDATE sp
    SET sp.TongTonKho = ISNULL(agg.ActiveSum, 0)
    FROM dbo.SanPhamBanh sp
    LEFT JOIN (
        SELECT MaBanh, SUM(SLConLai) AS ActiveSum
        FROM dbo.LoSanXuatBanh
        WHERE HanSuDung > GETDATE()
          AND TrangThaiLo IN ('DANG_BAN', 'XA_CAN_DATE')
        GROUP BY MaBanh
    ) agg ON sp.MaBanh = agg.MaBanh;

    -- ------------------------------------------------------------------------
    -- 2. Làm mới dbo.MaKhuyenMai
    -- ------------------------------------------------------------------------
    UPDATE dbo.MaKhuyenMai
    SET NgayBatDau        = DATEADD(DAY, -15, @Now),
        NgayKetThuc       = DATEADD(DAY, 90, @Now),
        TrangThaiKichHoat = 1;

    -- ------------------------------------------------------------------------
    -- 3. Dịch chuyển mốc thời gian vận hành & kế toán (bảo toàn 100% số tiền)
    -- ------------------------------------------------------------------------
    DECLARE @MaxNgayDat DATETIME = (SELECT MAX(NgayDat) FROM dbo.DonHang);
    DECLARE @OffsetDays INT = CASE
        WHEN @MaxNgayDat IS NOT NULL
            THEN DATEDIFF(DAY, CAST(@MaxNgayDat AS DATE), CAST(DATEADD(DAY, -1, @Now) AS DATE))
        ELSE 0
    END;

    IF @OffsetDays <> 0
    BEGIN
        UPDATE dbo.DonHang
        SET NgayDat             = DATEADD(DAY, @OffsetDays, NgayDat),
            ThoiGianCapNhatCuoi = CASE WHEN ThoiGianCapNhatCuoi IS NOT NULL THEN DATEADD(DAY, @OffsetDays, ThoiGianCapNhatCuoi) ELSE NULL END,
            HanThanhToanQr      = CASE WHEN HanThanhToanQr IS NOT NULL THEN DATEADD(DAY, @OffsetDays, HanThanhToanQr) ELSE NULL END;

        UPDATE dbo.DotGiaoHang_DaDiem
        SET NgayHenGiao = DATEADD(DAY, @OffsetDays, NgayHenGiao);

        UPDATE dbo.PhieuNhapKho
        SET NgayNhap = DATEADD(DAY, @OffsetDays, NgayNhap);

        UPDATE dbo.PhieuXuatKho
        SET NgayXuat = DATEADD(DAY, @OffsetDays, NgayXuat);

        UPDATE dbo.PhieuKiemKho
        SET NgayKiem = DATEADD(DAY, @OffsetDays, NgayKiem);

        UPDATE dbo.PhieuThuChi
        SET NgayLap = DATEADD(DAY, @OffsetDays, NgayLap);

        UPDATE dbo.PhieuKhoVoHop
        SET NgayGiaoDich = DATEADD(DAY, @OffsetDays, NgayGiaoDich);
    END;

    -- ------------------------------------------------------------------------
    -- 4. Làm mới lịch làm việc tuần hiện tại (LichLamViec) & BangLuong TAM_TINH
    -- ------------------------------------------------------------------------
    DECLARE @MinNgayLam DATE = (SELECT MIN(NgayLam) FROM dbo.LichLamViec);

    IF @MinNgayLam IS NOT NULL
    BEGIN
        DECLARE @MinWeekMonday DATE = DATEADD(DAY, -(DATEDIFF(DAY, '19000101', @MinNgayLam) % 7), @MinNgayLam);
        DECLARE @HrmShiftDays INT = DATEDIFF(DAY, @MinWeekMonday, @CurrentMonday);

        IF @HrmShiftDays <> 0
        BEGIN
            -- Dịch chuyển 2 bước để tránh xung đột tạm thời trên UQ_LichLamViec_Nv_Ca_Ngay (MaNv, MaCa, NgayLam)
            UPDATE dbo.LichLamViec
            SET NgayLam = DATEADD(DAY, 10000, NgayLam);

            UPDATE dbo.LichLamViec
            SET NgayLam = DATEADD(DAY, @HrmShiftDays - 10000, NgayLam);
        END;
    END;

    UPDATE dbo.BangLuong
    SET TuNgay  = @CurrentMonday,
        DenNgay = @CurrentSunday
    WHERE TrangThai = 'TAM_TINH';

    COMMIT TRAN;

    SELECT
        @Now           AS ThoiGianThucThi,
        @OffsetDays    AS SoNgayDichChuyenVanHanh,
        @CurrentMonday AS ThuHaiTuanHienTai,
        @CurrentSunday AS ChuNhatTuanHienTai;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
