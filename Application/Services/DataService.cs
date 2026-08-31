using AutoMapper;
using Microsoft.Extensions.Logging;
using TimescaleDataAPI.Application.Validators;
using TimescaleDataAPI.Domain.Entities;
using TimescaleDataAPI.Domain.Interfaces;
using TimescaleDataAPI.Domain.Services;

namespace TimescaleDataAPI.Application.Services;

public class DataService : IDataService
{
    private readonly IDataRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<DataService> _logger;

    public DataService(
        IDataRepository repository,
        IMapper mapper,
        ILogger<DataService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<(bool success, string message, int recordsCount)>
        UploadCsvAsync(string fileName, Stream fileStream)
    {
        try
        {
            // Построчная валидация
            var validationResult = await CsvValidator.ValidateAsync(fileStream);

            if (!validationResult.IsValid)
            {
                return (false, validationResult.ErrorMessage ?? "Validation failed", 0);
            }

            await _repository.BeginTransactionAsync();


            await _repository.DeleteValuesByFileNameAsync(fileName);
            await _repository.DeleteResultByFileNameAsync(fileName);


            var values = validationResult.Records.Select(r => new ValueEntity
            {
                FileName = fileName,
                Date = r.Date,
                ExecutionTime = r.ExecutionTime,
                ValueMetric = r.Value
            });

            await _repository.AddValuesAsync(values);


            var result = CalculateResult(fileName, validationResult.Records);
            await _repository.AddResultAsync(result);

            await _repository.SaveChangesAsync();
            await _repository.CommitTransactionAsync();

            _logger.LogInformation(
                "Successfully uploaded {Count} records from file {FileName} (total rows: {TotalRows})",
                validationResult.ValidRows, fileName, validationResult.TotalRows);

            return (true, $"Successfully uploaded {validationResult.ValidRows} records", validationResult.ValidRows);
        }
        catch (Exception ex)
        {
            await _repository.RollbackTransactionAsync();
            _logger.LogError(ex, "Error uploading file {FileName}", fileName);
            return (false, $"Error uploading file: {ex.Message}", 0);
        }
    }


    //Загрузка уже валидированных записей(без повторной валидации)
    public async Task<(bool success, string message, int recordsCount)>
    UploadCsvAsync(string fileName, List<CsvRecord> records)
    {
        try
        {
            await _repository.BeginTransactionAsync();

            await _repository.DeleteValuesByFileNameAsync(fileName);
            await _repository.DeleteResultByFileNameAsync(fileName);

            var values = records.Select(r => new ValueEntity
            {
                FileName = fileName,
                Date = r.Date,
                ExecutionTime = r.ExecutionTime,
                ValueMetric = r.Value
            });

            await _repository.AddValuesAsync(values);

            var result = CalculateResult(fileName, records);
            await _repository.AddResultAsync(result);

            await _repository.SaveChangesAsync();
            await _repository.CommitTransactionAsync();

            return (true, $"Successfully uploaded {records.Count} records", records.Count);
        }
        catch (Exception ex)
        {
            await _repository.RollbackTransactionAsync();
            _logger.LogError(ex, "Error uploading file {FileName}", fileName);
            return (false, $"Error uploading file: {ex.Message}", 0);
        }
    }

    private ResultEntity CalculateResult(string fileName, List<CsvRecord> records)
    {
        var sortedRecords = records.OrderBy(r => r.Date).ToList();
        var minDate = sortedRecords.First().Date;
        var maxDate = sortedRecords.Last().Date;
        var timeDelta = (maxDate - minDate).TotalSeconds;

        var avgExecutionTime = records.Average(r => r.ExecutionTime);
        var avgValue = records.Average(r => r.Value);

        var sortedValues = records.Select(r => r.Value).OrderBy(v => v).ToList();
        var median = CalculateMedian(sortedValues);

        return new ResultEntity
        {
            FileName = fileName,
            TimeDeltaSeconds = timeDelta,
            MinDate = minDate,
            AverageExecutionTime = avgExecutionTime,
            AverageValue = avgValue,
            MedianValue = median,
            MaxValue = sortedValues.Last(),
            MinValue = sortedValues.First(),
            CreatedAt = DateTime.UtcNow
        };
    }

    private double CalculateMedian(List<double> sortedValues)
    {
        int n = sortedValues.Count;
        if (n % 2 == 0)
        {
            return (sortedValues[n / 2 - 1] + sortedValues[n / 2]) / 2.0;
        }
        return sortedValues[n / 2];
    }

    public async Task<List<ResultEntity>> GetResultsAsync(FilterRequest filter)
    {
        return await _repository.GetResultsFilteredAsync(
            filter.FileName,
            filter.DateFrom,
            filter.DateTo,
            filter.AverageValueFrom,
            filter.AverageValueTo,
            filter.AverageExecutionTimeFrom,
            filter.AverageExecutionTimeTo);
    }

    public async Task<List<ValueEntity>> GetLastValuesAsync(string fileName, int count = 10)
    {
        return await _repository.GetLastValuesAsync(fileName, count);
    }
}