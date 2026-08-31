namespace TimescaleDataAPI.Application.DTOs;

public class ResultDto
{
    public string FileName { get; set; } = string.Empty;
    public double TimeDeltaSeconds { get; set; }
    public DateTime MinDate { get; set; }
    public double AverageExecutionTime { get; set; }
    public double AverageValue { get; set; }
    public double MedianValue { get; set; }
    public double MaxValue { get; set; }
    public double MinValue { get; set; }
    public DateTime CreatedAt { get; set; }
}