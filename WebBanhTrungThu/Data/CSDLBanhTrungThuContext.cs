using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using WebBanhTrungThu.Models.Entities;

namespace WebBanhTrungThu.Data;

public partial class CSDLBanhTrungThuContext : DbContext
{
    public CSDLBanhTrungThuContext()
    {
    }

    public CSDLBanhTrungThuContext(DbContextOptions<CSDLBanhTrungThuContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BangChietKhauSiB2b> BangChietKhauSiB2bs { get; set; }

    public virtual DbSet<CauHinhLandingPage> CauHinhLandingPages { get; set; }

    public virtual DbSet<ChiTietComboMau> ChiTietComboMaus { get; set; }

    public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }

    public virtual DbSet<ChiTietGioHang> ChiTietGioHangs { get; set; }

    public virtual DbSet<ChiTietHopTuChon> ChiTietHopTuChons { get; set; }

    public virtual DbSet<ComboMauCoSan> ComboMauCoSans { get; set; }

    public virtual DbSet<DanhMucBanh> DanhMucBanhs { get; set; }

    public virtual DbSet<DonHang> DonHangs { get; set; }

    public virtual DbSet<DotGiaoHangDaDiem> DotGiaoHangDaDiems { get; set; }

    public virtual DbSet<GioHang> GioHangs { get; set; }

    public virtual DbSet<HopQuaTuChon> HopQuaTuChons { get; set; }

    public virtual DbSet<KhoHinhAnh> KhoHinhAnhs { get; set; }

    public virtual DbSet<LienKetHinhAnh> LienKetHinhAnhs { get; set; }

    public virtual DbSet<LoSanXuatBanh> LoSanXuatBanhs { get; set; }

    public virtual DbSet<MaKhuyenMai> MaKhuyenMais { get; set; }

    public virtual DbSet<MauVoHop> MauVoHops { get; set; }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    public virtual DbSet<PhienKhachVangLai> PhienKhachVangLais { get; set; }

    public virtual DbSet<SanPhamBanh> SanPhamBanhs { get; set; }

    public virtual DbSet<SoDiaChi> SoDiaChis { get; set; }

    public virtual DbSet<ThongSoDinhDuong> ThongSoDinhDuongs { get; set; }

    public virtual DbSet<VaiTro> VaiTros { get; set; }

    public virtual DbSet<PhieuThuChi> PhieuThuChis { get; set; }

    public virtual DbSet<ThiepChucMung3d> ThiepChucMung3ds { get; set; }

    public virtual DbSet<CauHinhHeThong> CauHinhHeThongs { get; set; }

    public virtual DbSet<PhieuNhapKho> PhieuNhapKhos { get; set; }

    public virtual DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }

    public virtual DbSet<PhieuXuatKho> PhieuXuatKhos { get; set; }

    public virtual DbSet<ChiTietPhieuXuat> ChiTietPhieuXuats { get; set; }

    public virtual DbSet<PhieuKiemKho> PhieuKiemKhos { get; set; }

    public virtual DbSet<ChiTietKiemKho> ChiTietKiemKhos { get; set; }

    public virtual DbSet<NhaCungCap> NhaCungCaps { get; set; }

    public virtual DbSet<HoSoNhanVien> HoSoNhanViens { get; set; }

    public virtual DbSet<ThuongHieu> ThuongHieus { get; set; }

    public virtual DbSet<NhatKyTruKhoDonHang> NhatKyTruKhoDonHangs { get; set; }

    public virtual DbSet<PhieuKhoVoHop> PhieuKhoVoHops { get; set; }

    public virtual DbSet<CaLamViec> CaLamViecs { get; set; }

    public virtual DbSet<LichLamViec> LichLamViecs { get; set; }

    public virtual DbSet<ThietLapLuongNv> ThietLapLuongNvs { get; set; }

    public virtual DbSet<BangLuong> BangLuongs { get; set; }

    public virtual DbSet<ChiTietBangLuong> ChiTietBangLuongs { get; set; }

//    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//        => optionsBuilder.UseSqlServer("Server=DESKTOP-R0BDS56;Database=CSDL_BanhTrungThu;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BangChietKhauSiB2b>(entity =>
        {
            entity.HasKey(e => e.MaMocCk).HasName("PK__BangChie__B3E85F61AEDBAA52");

            entity.Property(e => e.PhiKhuonInLogo).HasDefaultValue(500000m);
            entity.Property(e => e.SoNgaySanXuatCongThem).HasDefaultValue(2);
        });

        modelBuilder.Entity<CauHinhLandingPage>(entity =>
        {
            entity.HasKey(e => e.MaPhanKhu).HasName("PK__CauHinhL__341EAF030C07BD65");

            entity.Property(e => e.DangKichHoat).HasDefaultValue(true);
            entity.Property(e => e.ThuTuHienThi).HasDefaultValue(1);

            entity.HasOne(d => d.MaAnhNenNavigation).WithMany(p => p.CauHinhLandingPages).HasConstraintName("FK_Landing_AnhNen");

            entity.HasOne(d => d.MaAnhPhuParallaxNavigation)
                .WithMany(p => p.CauHinhLandingPageAnhPhus)
                .HasForeignKey(d => d.MaAnhPhuParallax)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Landing_AnhPhu");
        });

        modelBuilder.Entity<ChiTietComboMau>(entity =>
        {
            entity.HasKey(e => e.MaCtcb).HasName("PK__ChiTietC__1E4E48EB1758B041");

            entity.Property(e => e.SoLuong).HasDefaultValue(1);

            entity.HasOne(d => d.MaBanhNavigation).WithMany(p => p.ChiTietComboMaus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTCB_Banh");

            entity.HasOne(d => d.MaCbNavigation).WithMany(p => p.ChiTietComboMaus).HasConstraintName("FK_CTCB_Combo");
        });

        modelBuilder.Entity<ChiTietDonHang>(entity =>
        {
            entity.HasKey(e => e.MaCtdh).HasName("PK__ChiTietD__1E4E40F0EC76C2CB");

            entity.HasOne(d => d.MaDhNavigation).WithMany(p => p.ChiTietDonHangs).HasConstraintName("FK_CTDH_DonHang");

            entity.HasOne(d => d.MaDotGhNavigation).WithMany(p => p.ChiTietDonHangs).HasConstraintName("FK_CTDH_DotGH");

            entity.HasOne(d => d.MaBanhNavigation)
                .WithMany(p => p.ChiTietDonHangs)
                .HasForeignKey(d => d.MaBanh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTDH_SanPhamBanh");

            entity.HasOne(d => d.MaCbNavigation)
                .WithMany(p => p.ChiTietDonHangs)
                .HasForeignKey(d => d.MaCb)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTDH_ComboMau");

            entity.HasOne(d => d.MaHopTcNavigation)
                .WithMany(p => p.ChiTietDonHangs)
                .HasForeignKey(d => d.MaHopTc)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTDH_HopTuChon");
        });

        modelBuilder.Entity<ChiTietGioHang>(entity =>
        {
            entity.HasKey(e => e.MaCtgh).HasName("PK__ChiTietG__1E4FAF548F8D42A7");

            entity.Property(e => e.NgayThem).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.SoLuong).HasDefaultValue(1);

            entity.HasOne(d => d.MaBanhNavigation).WithMany(p => p.ChiTietGioHangs).HasConstraintName("FK_CTGH_Banh");

            entity.HasOne(d => d.MaCbNavigation).WithMany(p => p.ChiTietGioHangs).HasConstraintName("FK_CTGH_Combo");

            entity.HasOne(d => d.MaGhNavigation).WithMany(p => p.ChiTietGioHangs).HasConstraintName("FK_CTGH_GioHang");

            entity.HasOne(d => d.MaHopTcNavigation).WithMany(p => p.ChiTietGioHangs).HasConstraintName("FK_CTGH_HopTC");
        });

        modelBuilder.Entity<ChiTietHopTuChon>(entity =>
        {
            entity.HasKey(e => e.MaCthopTc).HasName("PK__ChiTietH__B016CA599DBD38F7");

            entity.HasOne(d => d.MaBanhNavigation).WithMany(p => p.ChiTietHopTuChons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTHopTC_Banh");

            entity.HasOne(d => d.MaHopTcNavigation).WithMany(p => p.ChiTietHopTuChons).HasConstraintName("FK_CTHopTC_HopTC");
        });

        modelBuilder.Entity<ComboMauCoSan>(entity =>
        {
            entity.HasKey(e => e.MaCb).HasName("PK__ComboMau__27258E1ACF216E7D");

            entity.Property(e => e.TrangThai).HasDefaultValue(true);
            entity.Property(e => e.ViTriKho).HasDefaultValue("Kệ B1");
            entity.Property(e => e.DonViTinh).HasDefaultValue("Hộp");
            entity.Property(e => e.BanTrucTiep).HasDefaultValue(true);
            entity.Property(e => e.TongTonKho).HasDefaultValue(40);
            entity.Property(e => e.TrongLuongGram).HasDefaultValue(600);

            entity.HasOne(d => d.MaVhNavigation).WithMany(p => p.ComboMauCoSans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Combo_MauVoHop");

            entity.HasOne(d => d.MaThuongHieuNavigation).WithMany(p => p.ComboMauCoSans)
                .HasForeignKey(d => d.MaThuongHieu)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Combo_ThuongHieu");

            entity.HasOne(d => d.MaDmNavigation).WithMany(p => p.ComboMauCoSans)
                .HasForeignKey(d => d.MaDm)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Combo_DanhMuc");

            entity.HasOne(d => d.MaAnhChinhNavigation)
                .WithMany(p => p.ComboMauCoSans)
                .HasForeignKey(d => d.MaAnhChinh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Combo_AnhChinh");
        });

        modelBuilder.Entity<DanhMucBanh>(entity =>
        {
            entity.HasKey(e => e.MaDm).HasName("PK__DanhMucB__2725866E6306940B");

            entity.Property(e => e.ThuTuSx).HasDefaultValue(1);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.MaDmchaNavigation).WithMany(p => p.InverseMaDmchaNavigation).HasConstraintName("FK_DMBanh_Cha");
        });

        modelBuilder.Entity<DonHang>(entity =>
        {
            entity.HasKey(e => e.MaDh).HasName("PK__DonHang__272586613CF2AF77");

            entity.Property(e => e.NgayDat).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.PhuongThucTt).HasDefaultValue("COD");
            entity.Property(e => e.TrangThaiDh).HasDefaultValue("CHO_XAC_NHAN");
            entity.Property(e => e.TrangThaiTt).HasDefaultValue("CHUA_TT");
            entity.Property(e => e.TienGiamHangVip).HasColumnType("decimal(18, 0)").HasDefaultValue(0m);
            entity.Property(e => e.PhanTramGiamVip).HasDefaultValue(0);
            entity.Property(e => e.SoDiemDaDung).HasDefaultValue(0);
            entity.Property(e => e.TienGiamDiemVip).HasColumnType("decimal(18, 0)").HasDefaultValue(0m);
            entity.Property(e => e.HanThanhToanQr).HasColumnType("datetime");
            entity.Property(e => e.DaCongDiemThuong).HasDefaultValue(false);
            entity.Property(e => e.DaHoanDiemKhiHuy).HasDefaultValue(false);
            entity.Property(e => e.LyDoHuy).HasMaxLength(500);
            entity.Property(e => e.KenhBan).HasDefaultValue("WEB_ONLINE");
            entity.Property(e => e.SoTienKhachDaTra).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.MaNganHangHoan).HasMaxLength(50);
            entity.Property(e => e.SoTaiKhoanHoan).HasMaxLength(50);
            entity.Property(e => e.TenChuTkHoan).HasMaxLength(150);
            entity.Property(e => e.GhiChuDieuChinhAdmin).HasMaxLength(500);
            entity.Property(e => e.ThoiGianCapNhatCuoi).HasColumnType("datetime");
            entity.Property(e => e.NguoiCapNhatCuoi).HasMaxLength(150);
            entity.Property(e => e.DaRollbackKho).HasDefaultValue(false);

            entity.HasOne(d => d.MaNdNavigation).WithMany(p => p.DonHangs).HasConstraintName("FK_DH_NguoiDung");

            entity.HasOne(d => d.MaNdLapNavigation)
                .WithMany(p => p.DonHangsDaLap)
                .HasForeignKey(d => d.MaNdLap)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DonHang_NguoiLap");

            entity.HasOne(d => d.MaPhienKvlNavigation).WithMany(p => p.DonHangs).HasConstraintName("FK_DH_PhienKVL");

            entity.HasOne(d => d.MaAnhLogoCongTyNavigation)
                .WithMany(p => p.DonHangs)
                .HasForeignKey(d => d.MaAnhLogoCongTy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DonHang_AnhLogoCongTy");

            entity.HasOne(d => d.MaKmNavigation)
                .WithMany(p => p.DonHangs)
                .HasForeignKey(d => d.MaKm)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DonHang_MaKhuyenMai");

            entity.HasOne(d => d.MaMocCkNavigation)
                .WithMany(p => p.DonHangs)
                .HasForeignKey(d => d.MaMocCk)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DonHang_BangChietKhau");
        });

        modelBuilder.Entity<DotGiaoHangDaDiem>(entity =>
        {
            entity.HasKey(e => e.MaDotGh).HasName("PK__DotGiaoH__C316CD4F412BA7F5");

            entity.Property(e => e.CoKemThiepQr).HasDefaultValue(true);
            entity.Property(e => e.KhungGioGiao).HasDefaultValue("Sáng (08:00 - 11:30)");
            entity.Property(e => e.MauGiaoDienThiep).HasDefaultValue("CO_PHONG_HOANG_GIA");
            entity.Property(e => e.PhiShipDotNay).HasDefaultValue(30000m);
            entity.Property(e => e.TrangThaiGiao).HasDefaultValue("CHO_DONG_GOI");

            entity.HasOne(d => d.MaDhNavigation).WithMany(p => p.DotGiaoHangDaDiems).HasConstraintName("FK_DotGH_DonHang");
        });

        modelBuilder.Entity<GioHang>(entity =>
        {
            entity.HasKey(e => e.MaGh).HasName("PK__GioHang__2725AE85EFC554A5");

            entity.Property(e => e.NgayCapNhat).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNdNavigation).WithMany(p => p.GioHangs).HasConstraintName("FK_GH_NguoiDung");

            entity.HasOne(d => d.MaPhienKvlNavigation).WithMany(p => p.GioHangs).HasConstraintName("FK_GH_PhienKVL");

            entity.HasOne(d => d.CodeKmdangApDungNavigation)
                .WithMany(p => p.GioHangs)
                .HasPrincipalKey(p => p.CodeKm)
                .HasForeignKey(d => d.CodeKmdangApDung)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_GioHang_MaKhuyenMai");
        });

        modelBuilder.Entity<HopQuaTuChon>(entity =>
        {
            entity.HasKey(e => e.MaHopTc).HasName("PK__HopQuaTu__08E887DFB0B42856");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TenHopKhachDat).HasDefaultValue("Hộp Quà Tự Chọn");

            entity.HasOne(d => d.MaNdNavigation).WithMany(p => p.HopQuaTuChons).HasConstraintName("FK_HopTC_NguoiDung");

            entity.HasOne(d => d.MaPhienKvlNavigation).WithMany(p => p.HopQuaTuChons).HasConstraintName("FK_HopTC_PhienKVL");

            entity.HasOne(d => d.MaVhNavigation).WithMany(p => p.HopQuaTuChons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HopTC_MauVoHop");
        });

        modelBuilder.Entity<KhoHinhAnh>(entity =>
        {
            entity.HasKey(e => e.MaHa).HasName("PK__KhoHinhA__2725A6FD30981DD1");

            entity.Property(e => e.LoaiLuuTru).HasDefaultValue(1);
            entity.Property(e => e.NgayTaiLen).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<LienKetHinhAnh>(entity =>
        {
            entity.HasKey(e => e.MaLk).HasName("PK__LienKetH__2725C77A9A0C6269");

            entity.Property(e => e.ThuTuHienThi).HasDefaultValue(1);

            entity.HasOne(d => d.MaHaNavigation).WithMany(p => p.LienKetHinhAnhs).HasConstraintName("FK_LKHA_KhoHA");
        });

        modelBuilder.Entity<LoSanXuatBanh>(entity =>
        {
            entity.HasKey(e => e.MaLo).HasName("PK__LoSanXua__2725C7564B925741");

            entity.Property(e => e.TrangThaiLo).HasDefaultValue("DANG_BAN");

            entity.HasOne(d => d.MaBanhNavigation).WithMany(p => p.LoSanXuatBanhs).HasConstraintName("FK_LoSX_Banh");
        });

        modelBuilder.Entity<MaKhuyenMai>(entity =>
        {
            entity.HasKey(e => e.MaKm).HasName("PK__MaKhuyen__2725CF15D90098C0");

            entity.Property(e => e.ChoPhepKhachVangLai).HasDefaultValue(true);
            entity.Property(e => e.LoaiGiam).HasDefaultValue("PHAN_TRAM");
            entity.Property(e => e.SltoiDa).HasDefaultValue(100);
            entity.Property(e => e.TrangThaiKichHoat).HasDefaultValue(true);
        });

        modelBuilder.Entity<MauVoHop>(entity =>
        {
            entity.HasKey(e => e.MaVh).HasName("PK__MauVoHop__272510328E056350");

            entity.Property(e => e.KieuBoCucLuoi).HasDefaultValue("grid-2x2");
            entity.Property(e => e.SltonKhoVo).HasDefaultValue(50).ValueGeneratedNever();
            entity.Property(e => e.TrangThai).HasDefaultValue(true).ValueGeneratedNever();

            entity.HasOne(d => d.MaAnhChinhNavigation)
                .WithMany(p => p.MauVoHops)
                .HasForeignKey(d => d.MaAnhChinh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MauVoHop_AnhChinh");
        });

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.HasKey(e => e.MaNd).HasName("PK__NguoiDun__2725D7241D49192A");

            entity.Property(e => e.HangTv).HasDefaultValue("Đồng");
            entity.Property(e => e.MaVt).HasDefaultValue("KHACH_TV");
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.MaVtNavigation).WithMany(p => p.NguoiDungs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ND_VaiTro");
        });

        modelBuilder.Entity<PhienKhachVangLai>(entity =>
        {
            entity.HasKey(e => e.MaPhienKvl).HasName("PK__PhienKha__D3B00463407751DA");

            entity.Property(e => e.NgayHetHan).HasDefaultValueSql("(dateadd(day,(14),getdate()))");
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNdDaGopNavigation).WithMany(p => p.PhienKhachVangLais).HasConstraintName("FK_PhienKVL_NguoiDung");
        });

        modelBuilder.Entity<SanPhamBanh>(entity =>
        {
            entity.HasKey(e => e.MaBanh).HasName("PK__SanPhamB__8DF1BC0FEE7828E0");

            entity.Property(e => e.MucDoNgot).HasDefaultValue("BINH_THUONG");
            entity.Property(e => e.NhomHuongVi).HasDefaultValue("MAN_TRUYENTHONG");
            entity.Property(e => e.SoTrungMuoi).HasDefaultValue(1);
            entity.Property(e => e.TrangThaiBan).HasDefaultValue(true);
            entity.Property(e => e.TrongLuongGram).HasDefaultValue(150);
            entity.Property(e => e.ViTriKho).HasDefaultValue("Kệ A1");
            entity.Property(e => e.DonViTinh).HasDefaultValue("Cái");
            entity.Property(e => e.BanTrucTiep).HasDefaultValue(true);

            entity.HasOne(d => d.MaDmNavigation).WithMany(p => p.SanPhamBanhs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SPBanh_DanhMuc");

            entity.HasOne(d => d.MaThuongHieuNavigation).WithMany(p => p.SanPhamBanhs)
                .HasForeignKey(d => d.MaThuongHieu)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_SPBanh_ThuongHieu");

            entity.HasOne(d => d.MaNccMacDinhNavigation).WithMany(p => p.SanPhamBanhs)
                .HasForeignKey(d => d.MaNccMacDinh)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_SPBanh_NhaCungCap");

            entity.HasOne(d => d.MaAnhChinhNavigation)
                .WithMany(p => p.SanPhamBanhs)
                .HasForeignKey(d => d.MaAnhChinh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_SPBanh_AnhChinh");
        });

        modelBuilder.Entity<SoDiaChi>(entity =>
        {
            entity.HasKey(e => e.MaDc).HasName("PK__SoDiaChi__27258664D28A7BA7");

            entity.HasOne(d => d.MaNdNavigation).WithMany(p => p.SoDiaChis).HasConstraintName("FK_SoDC_NguoiDung");
        });

        modelBuilder.Entity<ThongSoDinhDuong>(entity =>
        {
            entity.HasKey(e => e.MaDd).HasName("PK__ThongSoD__272586652191881B");

            entity.Property(e => e.ChiSoDuongHuyetGi).HasDefaultValue(55);

            entity.HasOne(d => d.MaBanhNavigation).WithOne(p => p.ThongSoDinhDuong).HasConstraintName("FK_TSDD_SPBanh");
        });

        modelBuilder.Entity<VaiTro>(entity =>
        {
            entity.HasKey(e => e.MaVt).HasName("PK__VaiTro__2725103ECB282279");
        });

        modelBuilder.Entity<PhieuThuChi>(entity =>
        {
            entity.ToTable("PhieuThuChi");
            entity.HasKey(e => e.MaPhieu);
            entity.Property(e => e.NgayLap).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.MaDonHangLienKetNavigation)
                .WithMany(p => p.PhieuThuChis)
                .HasForeignKey(d => d.MaDonHangLienKet)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuThuChi_DonHang");
            entity.HasOne(d => d.MaPhieuNhapLienKetNavigation)
                .WithMany(p => p.PhieuThuChis)
                .HasForeignKey(d => d.MaPhieuNhapLienKet)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuThuChi_PhieuNhapKho");
        });

        modelBuilder.Entity<NhaCungCap>(entity =>
        {
            entity.ToTable("NhaCungCap");
            entity.HasKey(e => e.MaNcc);
            entity.HasIndex(e => e.MaCodeNcc, "UQ_NhaCungCap_MaCodeNcc").IsUnique();
            entity.Property(e => e.LoaiNcc).HasDefaultValue("HANG_CHINH_HANG");
            entity.Property(e => e.ThuongHieuCungCap).HasDefaultValue("Đa thương hiệu");
            entity.Property(e => e.PhanTramChietKhauMacDinh).HasColumnType("decimal(5, 2)").HasDefaultValue(0m);
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<PhieuNhapKho>(entity =>
        {
            entity.ToTable("PhieuNhapKho");
            entity.HasKey(e => e.MaPn);
            entity.HasIndex(e => e.SoPhieuNhap, "UQ_PhieuNhapKho_SoPhieuNhap").IsUnique();
            entity.Property(e => e.NgayNhap).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue("PHIEU_TAM");
            entity.Property(e => e.TrangThaiThanhToan).HasDefaultValue("CHUA_THANH_TOAN");
            entity.HasOne(d => d.MaNccNavigation)
                .WithMany(p => p.PhieuNhapKhos)
                .HasForeignKey(d => d.MaNcc)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuNhapKho_NhaCungCap");
            entity.HasOne(d => d.MaNdLapNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaNdLap)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuNhapKho_NguoiDung");
        });

        modelBuilder.Entity<ChiTietPhieuNhap>(entity =>
        {
            entity.ToTable("ChiTietPhieuNhap");
            entity.HasKey(e => e.MaCtpn);
            entity.Property(e => e.PhanTramChietKhau).HasColumnType("decimal(5, 2)").HasDefaultValue(0m);
            entity.Property(e => e.GiaNiemYet).HasColumnType("decimal(18, 0)").HasDefaultValue(0m);
            entity.HasOne(d => d.MaPnNavigation)
                .WithMany(p => p.ChiTietPhieuNhaps)
                .HasForeignKey(d => d.MaPn)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CTPN_PhieuNhap");
            entity.HasOne(d => d.MaSpNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaSp)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTPN_SanPham");
            entity.HasOne(d => d.MaLoNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaLo)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTPN_LoSanXuat");
        });

        modelBuilder.Entity<PhieuXuatKho>(entity =>
        {
            entity.ToTable("PhieuXuatKho");
            entity.HasKey(e => e.MaPx);
            entity.HasIndex(e => e.SoPhieuXuat, "UQ_PhieuXuatKho_SoPhieuXuat").IsUnique();
            entity.Property(e => e.NgayXuat).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue("HOAN_THANH");
            entity.HasOne(d => d.MaNdLapNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaNdLap)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuXuatKho_NguoiDung");
        });

        modelBuilder.Entity<ChiTietPhieuXuat>(entity =>
        {
            entity.ToTable("ChiTietPhieuXuat");
            entity.HasKey(e => e.MaCtpx);
            entity.HasOne(d => d.MaPxNavigation)
                .WithMany(p => p.ChiTietPhieuXuats)
                .HasForeignKey(d => d.MaPx)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CTPX_PhieuXuat");
            entity.HasOne(d => d.MaSpNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaSp)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTPX_SanPham");
            entity.HasOne(d => d.MaLoNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaLo)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTPX_LoSanXuat");
        });

        modelBuilder.Entity<PhieuKiemKho>(entity =>
        {
            entity.ToTable("PhieuKiemKho");
            entity.HasKey(e => e.MaPkk);
            entity.HasIndex(e => e.SoPhieuKiem, "UQ_PhieuKiemKho_SoPhieuKiem").IsUnique();
            entity.Property(e => e.NgayKiem).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue("PHIEU_TAM");
            entity.HasOne(d => d.MaPxLienKetNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaPxLienKet)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuKiemKho_PhieuXuat");
            entity.HasOne(d => d.MaNdKiemNavigation)
                .WithMany(p => p.PhieuKiemKhos)
                .HasForeignKey(d => d.MaNdKiem)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PhieuKiemKho_NguoiDung");
        });

        modelBuilder.Entity<ChiTietKiemKho>(entity =>
        {
            entity.ToTable("ChiTietKiemKho");
            entity.HasKey(e => e.MaCtkk);
            entity.HasOne(d => d.MaPkkNavigation)
                .WithMany(p => p.ChiTietKiemKhos)
                .HasForeignKey(d => d.MaPkk)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CTKK_PhieuKiemKho");
            entity.HasOne(d => d.MaSpNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaSp)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTKK_SanPham");
        });

        modelBuilder.Entity<ThiepChucMung3d>(entity =>
        {
            entity.ToTable("ThiepChucMung3D");
            entity.HasKey(e => e.MaThiep);
            entity.HasIndex(e => e.MaTokenQr, "UQ_ThiepChucMung3D_MaTokenQr").IsUnique();
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.MaDonHangNavigation)
                .WithMany(p => p.ThiepChucMung3ds)
                .HasForeignKey(d => d.MaDonHang)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Thiep3D_DonHang");
            entity.HasOne(d => d.MaDotGiaoNavigation)
                .WithMany(p => p.ThiepChucMung3ds)
                .HasForeignKey(d => d.MaDotGiao)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Thiep3D_DotGiaoHang");
        });

        modelBuilder.Entity<CauHinhHeThong>(entity =>
        {
            entity.ToTable("CauHinhHeThong");
            entity.HasKey(e => e.KhoaCauHinh);
            entity.Property(e => e.NgayCapNhat).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.MaNdCapNhatNavigation)
                .WithMany(p => p.CauHinhHeThongs)
                .HasForeignKey(d => d.MaNdCapNhat)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CauHinhHeThong_NguoiDung");
        });

        modelBuilder.Entity<PhieuKhoVoHop>(entity =>
        {
            entity.ToTable("PhieuKhoVoHop");
            entity.HasKey(e => e.MaPvh);
            entity.HasIndex(e => e.SoPhieu, "UQ_PhieuKhoVoHop_SoPhieu").IsUnique();
            entity.Property(e => e.NgayGiaoDich).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.MaVhNavigation)
                .WithMany(p => p.PhieuKhoVoHops)
                .HasForeignKey(d => d.MaVh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PKVH_MauVoHop");
            entity.HasOne(d => d.MaNccNavigation)
                .WithMany(p => p.PhieuKhoVoHops)
                .HasForeignKey(d => d.MaNcc)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PKVH_NhaCungCap");
            entity.HasOne(d => d.MaPhieuChiNavigation)
                .WithMany(p => p.PhieuKhoVoHops)
                .HasForeignKey(d => d.MaPhieuChi)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PKVH_PhieuThuChi");
            entity.HasOne(d => d.MaNdLapNavigation)
                .WithMany(p => p.PhieuKhoVoHops)
                .HasForeignKey(d => d.MaNdLap)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PKVH_NguoiDung");
        });

        modelBuilder.Entity<HoSoNhanVien>(entity =>
        {
            entity.ToTable("HoSoNhanVien");
            entity.HasKey(e => e.MaNv);
            entity.HasIndex(e => e.MaNd, "UQ_HoSoNhanVien_MaNd").IsUnique();
            entity.HasIndex(e => e.MaCodeNv, "UQ_HoSoNhanVien_MaCodeNv").IsUnique();
            entity.Property(e => e.ChiNhanh).HasDefaultValue("TP. Long Xuyên");
            entity.Property(e => e.CaLamViec).HasDefaultValue("Toàn thời gian");
            entity.Property(e => e.NgayVaoLam).HasDefaultValueSql("(CAST(GETDATE() AS DATE))");
            entity.Property(e => e.TrangThaiLamViec).HasDefaultValue("DANG_LAM_VIEC");

            entity.HasOne(d => d.MaNdNavigation)
                .WithOne(p => p.HoSoNhanVien)
                .HasForeignKey<HoSoNhanVien>(d => d.MaNd)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_HoSoNhanVien_NguoiDung");
        });

        modelBuilder.Entity<ThuongHieu>(entity =>
        {
            entity.ToTable("ThuongHieu");
            entity.HasKey(e => e.MaThuongHieu);
            entity.HasIndex(e => e.MaCodeThuongHieu, "UQ_ThuongHieu_MaCodeThuongHieu").IsUnique();
            entity.HasIndex(e => e.TenThuongHieu, "UQ_ThuongHieu_TenThuongHieu").IsUnique();
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<NhatKyTruKhoDonHang>(entity =>
        {
            entity.ToTable("NhatKyTruKhoDonHang");
            entity.HasKey(e => e.MaNk);
            entity.Property(e => e.DaHoanKho).HasDefaultValue(false);
            entity.Property(e => e.NgayGhi).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaDhNavigation)
                .WithMany(p => p.NhatKyTruKhoDonHangs)
                .HasForeignKey(d => d.MaDh)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_NKTK_DonHang");

            entity.HasOne(d => d.MaLoNavigation)
                .WithMany(p => p.NhatKyTruKhoDonHangs)
                .HasForeignKey(d => d.MaLo)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_NKTK_LoSanXuat");

            entity.HasOne(d => d.MaBanhNavigation)
                .WithMany(p => p.NhatKyTruKhoDonHangs)
                .HasForeignKey(d => d.MaBanh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_NKTK_SanPhamBanh");

            entity.HasOne(d => d.MaVhNavigation)
                .WithMany(p => p.NhatKyTruKhoDonHangs)
                .HasForeignKey(d => d.MaVh)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_NKTK_MauVoHop");
        });

        modelBuilder.Entity<CaLamViec>(entity =>
        {
            entity.ToTable("CaLamViec");
            entity.HasKey(e => e.MaCa);
            entity.Property(e => e.SoGioCong).HasDefaultValue(4.00m);
            entity.Property(e => e.MauHienThi).HasDefaultValue("blue");
            entity.Property(e => e.HeSoLuong).HasDefaultValue(1.00m);
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<LichLamViec>(entity =>
        {
            entity.ToTable("LichLamViec");
            entity.HasKey(e => e.MaLich);
            entity.HasIndex(e => new { e.MaNv, e.MaCa, e.NgayLam }, "UQ_LichLamViec_Nv_Ca_Ngay").IsUnique();
            entity.Property(e => e.LapLaiHangTuan).HasDefaultValue(false);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNvNavigation)
                .WithMany(p => p.LichLamViecs)
                .HasForeignKey(d => d.MaNv)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_LichLamViec_HoSoNhanVien");

            entity.HasOne(d => d.MaCaNavigation)
                .WithMany(p => p.LichLamViecs)
                .HasForeignKey(d => d.MaCa)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_LichLamViec_CaLamViec");

            entity.HasOne(d => d.MaNdLapNavigation)
                .WithMany(p => p.LichLamViecsDaLap)
                .HasForeignKey(d => d.MaNdLap)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_LichLamViec_NguoiDung");
        });

        modelBuilder.Entity<ThietLapLuongNv>(entity =>
        {
            entity.ToTable("ThietLapLuongNv");
            entity.HasKey(e => e.MaTll);
            entity.HasIndex(e => e.MaNv, "UQ_ThietLapLuongNv_MaNv").IsUnique();
            entity.Property(e => e.LoaiLuong).HasDefaultValue("THEO_CA");
            entity.Property(e => e.MucLuong).HasDefaultValue(0m);
            entity.Property(e => e.PhanTramHoaHongPos).HasDefaultValue(0m);
            entity.Property(e => e.PhuCap).HasDefaultValue(0m);
            entity.Property(e => e.NgayCapNhat).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNvNavigation)
                .WithOne(p => p.ThietLapLuongNv)
                .HasForeignKey<ThietLapLuongNv>(d => d.MaNv)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_ThietLapLuongNv_HoSoNhanVien");
        });

        modelBuilder.Entity<BangLuong>(entity =>
        {
            entity.ToTable("BangLuong");
            entity.HasKey(e => e.MaBl);
            entity.HasIndex(e => e.MaCodeBl, "UQ_BangLuong_MaCodeBl").IsUnique();
            entity.Property(e => e.TongQuyLuong).HasDefaultValue(0m);
            entity.Property(e => e.TrangThai).HasDefaultValue("TAM_TINH");
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaPhieuChiNavigation)
                .WithMany(p => p.BangLuongs)
                .HasForeignKey(d => d.MaPhieuChi)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_BangLuong_PhieuThuChi");

            entity.HasOne(d => d.MaNdLapNavigation)
                .WithMany(p => p.BangLuongsDaLap)
                .HasForeignKey(d => d.MaNdLap)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_BangLuong_NguoiDung");
        });

        modelBuilder.Entity<ChiTietBangLuong>(entity =>
        {
            entity.ToTable("ChiTietBangLuong");
            entity.HasKey(e => e.MaCtbl);
            entity.Property(e => e.SoCaLam).HasDefaultValue(0);
            entity.Property(e => e.TongGioCong).HasDefaultValue(0m);
            entity.Property(e => e.LuongCoBan).HasDefaultValue(0m);
            entity.Property(e => e.DoanhSoPos).HasDefaultValue(0m);
            entity.Property(e => e.TienHoaHong).HasDefaultValue(0m);
            entity.Property(e => e.ThuongPhuCap).HasDefaultValue(0m);
            entity.Property(e => e.KhauTru).HasDefaultValue(0m);
            entity.Property(e => e.ThucLinh).HasDefaultValue(0m);

            entity.HasOne(d => d.MaBlNavigation)
                .WithMany(p => p.ChiTietBangLuongs)
                .HasForeignKey(d => d.MaBl)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CTBL_BangLuong");

            entity.HasOne(d => d.MaNvNavigation)
                .WithMany(p => p.ChiTietBangLuongs)
                .HasForeignKey(d => d.MaNv)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CTBL_HoSoNhanVien");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
