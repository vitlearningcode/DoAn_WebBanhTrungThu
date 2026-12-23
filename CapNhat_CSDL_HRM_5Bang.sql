-- =============================================================================
-- PHASE 3 (PORTFOLIO V2): BO SUNG 5 BANG QUAN TRI NHAN SU (HRM) - IDEMPOTENT
-- Tong so bang vat ly: 37 + 5 = 42 bang
-- Dam bao ON DELETE NO ACTION tren cac FK khong phai detail de tranh Error 1785
-- =============================================================================
USE CSDL_BanhTrungThu;
GO

IF OBJECT_ID('dbo.CaLamViec', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CaLamViec (
        MaCa INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenCa NVARCHAR(100) NOT NULL,
        GioBatDau TIME NOT NULL,
        GioKetThuc TIME NOT NULL,
        SoGioCong DECIMAL(5,2) NOT NULL CONSTRAINT DF_CaLamViec_SoGioCong DEFAULT (4.00),
        MauHienThi VARCHAR(20) NOT NULL CONSTRAINT DF_CaLamViec_MauHienThi DEFAULT ('blue'),
        HeSoLuong DECIMAL(4,2) NOT NULL CONSTRAINT DF_CaLamViec_HeSoLuong DEFAULT (1.00),
        DangHoatDong BIT NOT NULL CONSTRAINT DF_CaLamViec_DangHoatDong DEFAULT (1)
    );
END;
GO

IF OBJECT_ID('dbo.LichLamViec', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LichLamViec (
        MaLich INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaNv INT NOT NULL,
        MaCa INT NOT NULL,
        NgayLam DATE NOT NULL,
        LapLaiHangTuan BIT NOT NULL CONSTRAINT DF_LichLamViec_LapLai DEFAULT (0),
        GhiChu NVARCHAR(300) NULL,
        MaNdLap INT NULL,
        NgayTao DATETIME NOT NULL CONSTRAINT DF_LichLamViec_NgayTao DEFAULT (GETDATE()),
        CONSTRAINT UQ_LichLamViec_Nv_Ca_Ngay UNIQUE (MaNv, MaCa, NgayLam),
        CONSTRAINT FK_LichLamViec_HoSoNhanVien FOREIGN KEY (MaNv) REFERENCES dbo.HoSoNhanVien(MaNv) ON DELETE NO ACTION,
        CONSTRAINT FK_LichLamViec_CaLamViec FOREIGN KEY (MaCa) REFERENCES dbo.CaLamViec(MaCa) ON DELETE NO ACTION,
        CONSTRAINT FK_LichLamViec_NguoiDung FOREIGN KEY (MaNdLap) REFERENCES dbo.NguoiDung(MaND) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID('dbo.ThietLapLuongNv', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ThietLapLuongNv (
        MaTll INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaNv INT NOT NULL,
        LoaiLuong VARCHAR(20) NOT NULL CONSTRAINT DF_ThietLapLuongNv_LoaiLuong DEFAULT ('THEO_CA'),
        MucLuong DECIMAL(18,2) NOT NULL CONSTRAINT DF_ThietLapLuongNv_MucLuong DEFAULT (0),
        PhanTramHoaHongPos DECIMAL(5,2) NOT NULL CONSTRAINT DF_ThietLapLuongNv_HoaHong DEFAULT (0),
        PhuCap DECIMAL(18,2) NOT NULL CONSTRAINT DF_ThietLapLuongNv_PhuCap DEFAULT (0),
        GhiChu NVARCHAR(300) NULL,
        NgayCapNhat DATETIME NOT NULL CONSTRAINT DF_ThietLapLuongNv_NgayCapNhat DEFAULT (GETDATE()),
        CONSTRAINT UQ_ThietLapLuongNv_MaNv UNIQUE (MaNv),
        CONSTRAINT FK_ThietLapLuongNv_HoSoNhanVien FOREIGN KEY (MaNv) REFERENCES dbo.HoSoNhanVien(MaNv) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID('dbo.BangLuong', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BangLuong (
        MaBl INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaCodeBl NVARCHAR(30) NOT NULL,
        TenBangLuong NVARCHAR(200) NOT NULL,
        TuNgay DATE NOT NULL,
        DenNgay DATE NOT NULL,
        TongQuyLuong DECIMAL(18,2) NOT NULL CONSTRAINT DF_BangLuong_TongQuyLuong DEFAULT (0),
        TrangThai VARCHAR(20) NOT NULL CONSTRAINT DF_BangLuong_TrangThai DEFAULT ('TAM_TINH'),
        MaPhieuChi INT NULL,
        MaNdLap INT NULL,
        NgayTao DATETIME NOT NULL CONSTRAINT DF_BangLuong_NgayTao DEFAULT (GETDATE()),
        NgayChi DATETIME NULL,
        CONSTRAINT UQ_BangLuong_MaCodeBl UNIQUE (MaCodeBl),
        CONSTRAINT FK_BangLuong_PhieuThuChi FOREIGN KEY (MaPhieuChi) REFERENCES dbo.PhieuThuChi(MaPhieu) ON DELETE NO ACTION,
        CONSTRAINT FK_BangLuong_NguoiDung FOREIGN KEY (MaNdLap) REFERENCES dbo.NguoiDung(MaND) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID('dbo.ChiTietBangLuong', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietBangLuong (
        MaCtbl INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaBl INT NOT NULL,
        MaNv INT NOT NULL,
        SoCaLam INT NOT NULL CONSTRAINT DF_CTBL_SoCaLam DEFAULT (0),
        TongGioCong DECIMAL(8,2) NOT NULL CONSTRAINT DF_CTBL_TongGioCong DEFAULT (0),
        LuongCoBan DECIMAL(18,2) NOT NULL CONSTRAINT DF_CTBL_LuongCoBan DEFAULT (0),
        DoanhSoPos DECIMAL(18,2) NOT NULL CONSTRAINT DF_CTBL_DoanhSoPos DEFAULT (0),
        TienHoaHong DECIMAL(18,2) NOT NULL CONSTRAINT DF_CTBL_TienHoaHong DEFAULT (0),
        ThuongPhuCap DECIMAL(18,2) NOT NULL CONSTRAINT DF_CTBL_ThuongPhuCap DEFAULT (0),
        KhauTru DECIMAL(18,2) NOT NULL CONSTRAINT DF_CTBL_KhauTru DEFAULT (0),
        ThucLinh DECIMAL(18,2) NOT NULL CONSTRAINT DF_CTBL_ThucLinh DEFAULT (0),
        GhiChu NVARCHAR(300) NULL,
        CONSTRAINT FK_CTBL_BangLuong FOREIGN KEY (MaBl) REFERENCES dbo.BangLuong(MaBl) ON DELETE CASCADE,
        CONSTRAINT FK_CTBL_HoSoNhanVien FOREIGN KEY (MaNv) REFERENCES dbo.HoSoNhanVien(MaNv) ON DELETE NO ACTION
    );
END;
GO

-- =============================================================================
-- SEED DU LIEU MAC DINH (CHI NAP KHI BANG RONG)
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.CaLamViec)
BEGIN
    INSERT INTO dbo.CaLamViec (TenCa, GioBatDau, GioKetThuc, SoGioCong, MauHienThi, HeSoLuong, DangHoatDong)
    VALUES
        (N'Ca sáng',  '08:00:00', '12:00:00', 4.00, 'blue',   1.00, 1),
        (N'Ca chiều', '13:00:00', '17:00:00', 4.00, 'green',  1.00, 1),
        (N'Ca tối',   '17:00:00', '21:00:00', 4.00, 'amber',  1.00, 1),
        (N'Ca đêm',   '21:00:00', '01:00:00', 4.00, 'purple', 1.25, 1);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.ThietLapLuongNv)
BEGIN
    INSERT INTO dbo.ThietLapLuongNv (MaNv, LoaiLuong, MucLuong, PhanTramHoaHongPos, PhuCap, GhiChu)
    SELECT MaNv, 'CO_DINH', 12000000, 0, 0, N'Lương cố định tháng chủ cửa hàng / quản trị hệ thống'
    FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV001';

    INSERT INTO dbo.ThietLapLuongNv (MaNv, LoaiLuong, MucLuong, PhanTramHoaHongPos, PhuCap, GhiChu)
    SELECT MaNv, 'THEO_CA', 120000, 1.50, 300000, N'Nhân viên bán hàng quầy POS (ca chuẩn + hoa hồng POS)'
    FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV002';

    INSERT INTO dbo.ThietLapLuongNv (MaNv, LoaiLuong, MucLuong, PhanTramHoaHongPos, PhuCap, GhiChu)
    SELECT MaNv, 'THEO_CA', 110000, 1.00, 200000, N'Nhân viên bán hàng & điều phối giao nhận'
    FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV003';
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.LichLamViec)
BEGIN
    DECLARE @HomNay DATE = CAST(GETDATE() AS DATE);
    DECLARE @Offset INT = (DATEDIFF(DAY, '19000101', @HomNay) % 7);
    DECLARE @ThuHai DATE = DATEADD(DAY, -@Offset, @HomNay);

    DECLARE @Nv1 INT = (SELECT TOP 1 MaNv FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV001');
    DECLARE @Nv2 INT = (SELECT TOP 1 MaNv FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV002');
    DECLARE @Nv3 INT = (SELECT TOP 1 MaNv FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV003');
    DECLARE @NdLap INT = (SELECT TOP 1 MaNd FROM dbo.HoSoNhanVien WHERE MaCodeNv = 'NV001');

    DECLARE @CaSang INT = (SELECT TOP 1 MaCa FROM dbo.CaLamViec WHERE TenCa = N'Ca sáng');
    DECLARE @CaChieu INT = (SELECT TOP 1 MaCa FROM dbo.CaLamViec WHERE TenCa = N'Ca chiều');
    DECLARE @CaToi INT = (SELECT TOP 1 MaCa FROM dbo.CaLamViec WHERE TenCa = N'Ca tối');
    DECLARE @CaDem INT = (SELECT TOP 1 MaCa FROM dbo.CaLamViec WHERE TenCa = N'Ca đêm');

    IF @Nv1 IS NOT NULL AND @CaSang IS NOT NULL
    BEGIN
        INSERT INTO dbo.LichLamViec (MaNv, MaCa, NgayLam, LapLaiHangTuan, GhiChu, MaNdLap)
        VALUES
            (@Nv1, @CaSang, @ThuHai, 1, N'Giám sát vận hành cửa hàng', @NdLap),
            (@Nv1, @CaSang, DATEADD(DAY, 1, @ThuHai), 1, N'Giám sát vận hành cửa hàng', @NdLap),
            (@Nv1, @CaSang, DATEADD(DAY, 2, @ThuHai), 1, N'Giám sát vận hành cửa hàng', @NdLap),
            (@Nv1, @CaChieu, DATEADD(DAY, 2, @ThuHai), 1, N'Họp kiểm kho giữa tuần', @NdLap),
            (@Nv1, @CaSang, DATEADD(DAY, 3, @ThuHai), 1, N'Giám sát vận hành cửa hàng', @NdLap),
            (@Nv1, @CaSang, DATEADD(DAY, 4, @ThuHai), 1, N'Giám sát vận hành cửa hàng', @NdLap);
    END;

    IF @Nv2 IS NOT NULL AND @CaSang IS NOT NULL AND @CaChieu IS NOT NULL AND @CaToi IS NOT NULL
    BEGIN
        INSERT INTO dbo.LichLamViec (MaNv, MaCa, NgayLam, LapLaiHangTuan, GhiChu, MaNdLap)
        VALUES
            (@Nv2, @CaSang, @ThuHai, 1, N'Trực quầy bán hàng POS', @NdLap),
            (@Nv2, @CaChieu, @ThuHai, 1, N'Tăng cường đầu tuần', @NdLap),
            (@Nv2, @CaSang, DATEADD(DAY, 1, @ThuHai), 1, N'Trực quầy bán hàng POS', @NdLap),
            (@Nv2, @CaSang, DATEADD(DAY, 2, @ThuHai), 1, N'Trực quầy bán hàng POS', @NdLap),
            (@Nv2, @CaSang, DATEADD(DAY, 3, @ThuHai), 1, N'Trực quầy bán hàng POS', @NdLap),
            (@Nv2, @CaChieu, DATEADD(DAY, 3, @ThuHai), 1, N'Tư vấn khách doanh nghiệp B2B', @NdLap),
            (@Nv2, @CaSang, DATEADD(DAY, 4, @ThuHai), 1, N'Trực quầy bán hàng POS', @NdLap),
            (@Nv2, @CaSang, DATEADD(DAY, 5, @ThuHai), 1, N'Trực quầy bán hàng POS', @NdLap),
            (@Nv2, @CaToi, DATEADD(DAY, 5, @ThuHai), 1, N'Trực tối cuối tuần', @NdLap);
    END;

    IF @Nv3 IS NOT NULL AND @CaChieu IS NOT NULL AND @CaToi IS NOT NULL AND @CaDem IS NOT NULL
    BEGIN
        INSERT INTO dbo.LichLamViec (MaNv, MaCa, NgayLam, LapLaiHangTuan, GhiChu, MaNdLap)
        VALUES
            (@Nv3, @CaChieu, @ThuHai, 1, N'Trực bán hàng & điều phối giao nhận', @NdLap),
            (@Nv3, @CaChieu, DATEADD(DAY, 1, @ThuHai), 1, N'Trực bán hàng & điều phối giao nhận', @NdLap),
            (@Nv3, @CaToi, DATEADD(DAY, 1, @ThuHai), 1, N'Ca tối giao đơn nội thành', @NdLap),
            (@Nv3, @CaChieu, DATEADD(DAY, 2, @ThuHai), 1, N'Trực bán hàng & điều phối giao nhận', @NdLap),
            (@Nv3, @CaChieu, DATEADD(DAY, 3, @ThuHai), 1, N'Trực bán hàng & điều phối giao nhận', @NdLap),
            (@Nv3, @CaChieu, DATEADD(DAY, 4, @ThuHai), 1, N'Trực bán hàng & điều phối giao nhận', @NdLap),
            (@Nv3, @CaToi, DATEADD(DAY, 4, @ThuHai), 1, N'Ca tối cao điểm', @NdLap),
            (@Nv3, @CaChieu, DATEADD(DAY, 5, @ThuHai), 1, N'Trực bán hàng & điều phối giao nhận', @NdLap),
            (@Nv3, @CaDem, DATEADD(DAY, 5, @ThuHai), 1, N'Kiểm hàng & chốt sổ cuối tuần', @NdLap),
            (@Nv3, @CaChieu, DATEADD(DAY, 6, @ThuHai), 1, N'Trực bán hàng & điều phối giao nhận', @NdLap);
    END;
END;
GO
