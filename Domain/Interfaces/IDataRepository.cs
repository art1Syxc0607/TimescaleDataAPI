using TimescaleDataAPI.Domain.Entities;

namespace TimescaleDataAPI.Domain.Interfaces;

public interface IDataRepository
{
    // Values
    Task AddValuesAsync(IEnumerable<ValueEntity> values);
    Task<List<ValueEntity>> GetValuesByFileNameAsync(string fileName);
    Task DeleteValuesByFileNameAsync(string fileName);
    Task<List<ValueEntity>> GetLastValuesAsync(string fileName, int count);

    // Results
    Task AddResultAsync(ResultEntity result);
    Task<ResultEntity?> GetResultByFileNameAsync(string fileName);
    Task DeleteResultByFileNameAsync(string fileName);
    Task<List<ResultEntity>> GetResultsFilteredAsync(
        string? fileName = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        double? avgValueFrom = null,
        double? avgValueTo = null,
        double? avgExecTimeFrom = null,
        double? avgExecTimeTo = null);

    // Transaction
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
    Task SaveChangesAsync();
}