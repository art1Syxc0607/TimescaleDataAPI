using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TimescaleDataAPI.Domain.Entities;

[Table("Results")]
public class ResultEntity
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public double TimeDeltaSeconds { get; set; }

    [Required]
    public DateTime MinDate { get; set; }

    [Required]
    public double AverageExecutionTime { get; set; }

    [Required]
    public double AverageValue { get; set; }

    [Required]
    public double MedianValue { get; set; }

    [Required]
    public double MaxValue { get; set; }

    [Required]
    public double MinValue { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }
}