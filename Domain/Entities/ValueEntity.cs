using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TimescaleDataAPI.Domain.Entities;

[Table("Values")]
public class ValueEntity
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public DateTime Date { get; set; }

    [Required]
    public double ExecutionTime { get; set; }

    [Required]
    public double ValueMetric { get; set; }
}