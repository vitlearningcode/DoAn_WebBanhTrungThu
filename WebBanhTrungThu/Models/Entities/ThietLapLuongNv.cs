using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebBanhTrungThu.Models.Entities;

[Table("ThietLapLuongNv")]
[Index("MaNv", Name = "UQ_ThietLapLuongNv_MaNv", IsUnique = true)]
public partial class ThietLapLuongNv
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int MaTll { get; set; }

    public int MaNv { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string LoaiLuong { get; set; } = "THEO_CA";

    [Column(TypeName = "decimal(18, 2)")]
    public decimal MucLuong { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal PhanTramHoaHongPos { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal PhuCap { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayCapNhat { get; set; } = DateTime.Now;

    [ForeignKey("MaNv")]
    [InverseProperty("ThietLapLuongNv")]
    public virtual HoSoNhanVien MaNvNavigation { get; set; } = null!;
}
