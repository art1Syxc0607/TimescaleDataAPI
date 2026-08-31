namespace TimescaleDataAPI.Application.DTOs;

public class FilterRequestDto
{
    public string? FileName { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public double? AverageValueFrom { get; set; }
    public double? AverageValueTo { get; set; }
    public double? AverageExecutionTimeFrom { get; set; }
    public double? AverageExecutionTimeTo { get; set; }
}