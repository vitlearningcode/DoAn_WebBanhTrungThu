using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebBanhTrungThu.Models.Entities;

[Table("ChiTietBangLuong")]
public partial class ChiTietBangLuong
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int MaCtbl { get; set; }

    public int MaBl { get; set; }

    public int MaNv { get; set; }

    public int SoCaLam { get; set; }

    [Column(TypeName = "decimal(8, 2)")]
    public decimal TongGioCong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal LuongCoBan { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DoanhSoPos { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TienHoaHong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ThuongPhuCap { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal KhauTru { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ThucLinh { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    [ForeignKey("MaBl")]
    [InverseProperty("ChiTietBangLuongs")]
    public virtual BangLuong MaBlNavigation { get; set; } = null!;

    [ForeignKey("MaNv")]
    [InverseProperty("ChiTietBangLuongs")]
    public virtual HoSoNhanVien MaNvNavigation { get; set; } = null!;
}
