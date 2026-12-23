using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebBanhTrungThu.Models.Entities;

[Table("LichLamViec")]
[Index("MaNv", "MaCa", "NgayLam", Name = "UQ_LichLamViec_Nv_Ca_Ngay", IsUnique = true)]
public partial class LichLamViec
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int MaLich { get; set; }

    public int MaNv { get; set; }

    public int MaCa { get; set; }

    [Column(TypeName = "date")]
    public DateOnly NgayLam { get; set; }

    public bool LapLaiHangTuan { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    public int? MaNdLap { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey("MaNv")]
    [InverseProperty("LichLamViecs")]
    public virtual HoSoNhanVien MaNvNavigation { get; set; } = null!;

    [ForeignKey("MaCa")]
    [InverseProperty("LichLamViecs")]
    public virtual CaLamViec MaCaNavigation { get; set; } = null!;

    [ForeignKey("MaNdLap")]
    [InverseProperty("LichLamViecsDaLap")]
    public virtual NguoiDung? MaNdLapNavigation { get; set; }
}
