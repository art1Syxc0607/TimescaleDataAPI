using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TimescaleDataAPI.Domain.Entities;
using TimescaleDataAPI.Domain.Interfaces;

namespace TimescaleDataAPI.Infrastructure.Data.Repositories;

public class DataRepository : IDataRepository
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _currentTransaction;

    public DataRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddValuesAsync(IEnumerable<ValueEntity> values)
    {
        await _context.Values.AddRangeAsync(values);
    }

    public async Task<List<ValueEntity>> GetValuesByFileNameAsync(string fileName)
    {
        return await _context.Values
            .Where(v => v.FileName == fileName)
            .ToListAsync();
    }

    public async Task DeleteValuesByFileNameAsync(string fileName)
    {
        var values = await _context.Values
            .Where(v => v.FileName == fileName)
            .ToListAsync();

        if (values.Any())
        {
            _context.Values.RemoveRange(values);
        }
    }

    public async Task<List<ValueEntity>> GetLastValuesAsync(string fileName, int count)
    {
        return await _context.Values
            .Where(v => v.FileName == fileName)
            .OrderByDescending(v => v.Date)
            .Take(count)
            .ToListAsync();
    }

    public async Task AddResultAsync(ResultEntity result)
    {
        await _context.Results.AddAsync(result);
    }

    public async Task<ResultEntity?> GetResultByFileNameAsync(string fileName)
    {
        return await _context.Results
            .FirstOrDefaultAsync(r => r.FileName == fileName);
    }

    public async Task DeleteResultByFileNameAsync(string fileName)
    {
        var result = await _context.Results
            .FirstOrDefaultAsync(r => r.FileName == fileName);

        if (result != null)
        {
            _context.Results.Remove(result);
        }
    }

    public async Task<List<ResultEntity>> GetResultsFilteredAsync(
        string? fileName = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        double? avgValueFrom = null,
        double? avgValueTo = null,
        double? avgExecTimeFrom = null,
        double? avgExecTimeTo = null)
    {
        var query = _context.Results.AsQueryable();

        if (!string.IsNullOrEmpty(fileName))
        {
            query = query.Where(r => r.FileName.Contains(fileName));
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(r => r.MinDate >= dateFrom.Value);
        }

        if (dateTo.HasValue)
        {
            query = query.Where(r => r.MinDate <= dateTo.Value);
        }

        if (avgValueFrom.HasValue)
        {
            query = query.Where(r => r.AverageValue >= avgValueFrom.Value);
        }

        if (avgValueTo.HasValue)
        {
            query = query.Where(r => r.AverageValue <= avgValueTo.Value);
        }

        if (avgExecTimeFrom.HasValue)
        {
            query = query.Where(r => r.AverageExecutionTime >= avgExecTimeFrom.Value);
        }

        if (avgExecTimeTo.HasValue)
        {
            query = query.Where(r => r.AverageExecutionTime <= avgExecTimeTo.Value);
        }

        return await query.ToListAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _currentTransaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_currentTransaction != null)
        {
            await _currentTransaction.CommitAsync();
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_currentTransaction != null)
        {
            await _currentTransaction.RollbackAsync();
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}