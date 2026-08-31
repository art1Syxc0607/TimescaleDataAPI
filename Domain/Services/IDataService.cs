using TimescaleDataAPI.Domain.Entities;

namespace TimescaleDataAPI.Domain.Services;

public interface IDataService
{
    // Метод с потоковой обработкой
    Task<(bool success, string message, int recordsCount)>
        UploadCsvAsync(string fileName, Stream fileStream);

    // Метод для загрузки уже валидированных записей
    Task<(bool success, string message, int recordsCount)>
        UploadCsvAsync(string fileName, List<CsvRecord> records);

    Task<List<ResultEntity>> GetResultsAsync(FilterRequest filter);
    Task<List<ValueEntity>> GetLastValuesAsync(string fileName, int count = 10);
}

public class CsvRecord
{
    public DateTime Date { get; set; }
    public double ExecutionTime { get; set; }
    public double Value { get; set; }
}

public class FilterRequest
{
    public string? FileName { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public double? AverageValueFrom { get; set; }
    public double? AverageValueTo { get; set; }
    public double? AverageExecutionTimeFrom { get; set; }
    public double? AverageExecutionTimeTo { get; set; }
}