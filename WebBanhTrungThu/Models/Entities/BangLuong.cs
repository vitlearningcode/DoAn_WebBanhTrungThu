using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebBanhTrungThu.Models.Entities;

[Table("BangLuong")]
[Index("MaCodeBl", Name = "UQ_BangLuong_MaCodeBl", IsUnique = true)]
public partial class BangLuong
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int MaBl { get; set; }

    [StringLength(30)]
    public string MaCodeBl { get; set; } = string.Empty;

    [StringLength(200)]
    public string TenBangLuong { get; set; } = string.Empty;

    [Column(TypeName = "date")]
    public DateOnly TuNgay { get; set; }

    [Column(TypeName = "date")]
    public DateOnly DenNgay { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongQuyLuong { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string TrangThai { get; set; } = "TAM_TINH";

    public int? MaPhieuChi { get; set; }

    public int? MaNdLap { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [Column(TypeName = "datetime")]
    public DateTime? NgayChi { get; set; }

    [ForeignKey("MaPhieuChi")]
    [InverseProperty("BangLuongs")]
    public virtual PhieuThuChi? MaPhieuChiNavigation { get; set; }

    [ForeignKey("MaNdLap")]
    [InverseProperty("BangLuongsDaLap")]
    public virtual NguoiDung? MaNdLapNavigation { get; set; }

    [InverseProperty("MaBlNavigation")]
    public virtual ICollection<ChiTietBangLuong> ChiTietBangLuongs { get; set; } = new List<ChiTietBangLuong>();
}
