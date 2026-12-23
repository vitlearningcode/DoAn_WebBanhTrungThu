using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WebBanhTrungThu.Models.Entities;

[Table("CaLamViec")]
public partial class CaLamViec
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int MaCa { get; set; }

    [StringLength(100)]
    public string TenCa { get; set; } = string.Empty;

    [Column(TypeName = "time")]
    public TimeOnly GioBatDau { get; set; }

    [Column(TypeName = "time")]
    public TimeOnly GioKetThuc { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal SoGioCong { get; set; } = 4.00m;

    [StringLength(20)]
    [Unicode(false)]
    public string MauHienThi { get; set; } = "blue";

    [Column(TypeName = "decimal(4, 2)")]
    public decimal HeSoLuong { get; set; } = 1.00m;

    public bool DangHoatDong { get; set; } = true;

    [InverseProperty("MaCaNavigation")]
    public virtual ICollection<LichLamViec> LichLamViecs { get; set; } = new List<LichLamViec>();
}
