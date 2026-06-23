using System.ComponentModel.DataAnnotations;

namespace CBT.Web.Data.Entities;

public sealed class TblConfig
{
    public int Slno { get; set; }

    [MaxLength(200)]
    public string? Compname { get; set; }

    [MaxLength(500)]
    public string? Tagline { get; set; }

    [MaxLength(500)]
    public string? ImagePath { get; set; }

    [MaxLength(500)]
    public string? TitleImagePath { get; set; }
}

