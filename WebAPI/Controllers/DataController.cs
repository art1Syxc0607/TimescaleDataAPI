using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using TimescaleDataAPI.Application.DTOs;
using TimescaleDataAPI.Application.Validators;
using TimescaleDataAPI.Domain.Services;

namespace TimescaleDataAPI.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DataController : ControllerBase
{
    private readonly IDataService _dataService;
    private readonly IMapper _mapper;
    private readonly ILogger<DataController> _logger;

    public DataController(
        IDataService dataService,
        IMapper mapper,
        ILogger<DataController> logger)
    {
        _dataService = dataService;
        _mapper = mapper;
        _logger = logger;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(104857600)] // 100 MB
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UploadCsv([FromForm] UploadFileRequestDto request)
    {
        try
        {
            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded" });
            }

            if (request.File.Length > 104857600) // 100 MB
            {
                return BadRequest(new { error = "File size exceeds 100 MB limit" });
            }

            // Проверка расширения файла
            var extension = Path.GetExtension(request.File.FileName);
            if (!string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { error = "Only CSV files are allowed" });
            }

            var fileName = Path.GetFileNameWithoutExtension(request.File.FileName);

            if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || fileName.Contains("/") || fileName.Contains("\\"))
            {
                return BadRequest(new { error = "Invalid file name" });
            }

            using var fileStream = request.File.OpenReadStream();

            // Быстрая валидация с остановкой при первой ошибке
            var (success, message, recordsCount) = await _dataService.UploadCsvAsync(fileName, fileStream);

            if (!success)
            {
                return BadRequest(new
                {
                    error = message,
                    fileName = fileName
                });
            }

            return Ok(new
            {
                message = message,
                fileName = fileName,
                recordsCount = recordsCount,
                fileSize = request.File.Length
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("File upload was cancelled");
            return StatusCode(499, new { error = "Request cancelled" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing file upload");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    [HttpPost("upload-with-validation")]
    [RequestSizeLimit(104857600)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadCsvWithDetailedValidation([FromForm] UploadFileRequestDto request)
    {
        try
        {
            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded" });
            }

            var fileName = Path.GetFileNameWithoutExtension(request.File.FileName);

            // Валидация с сбором всех ошибок
            using var fileStream = request.File.OpenReadStream();
            var (isValid, validRecords, errors) = await CsvValidator.ValidateWithErrorCollectionAsync(fileStream);

            if (!isValid)
            {
                return BadRequest(new
                {
                    error = "CSV validation failed",
                    errors = errors,
                    fileName = fileName,
                    totalErrors = errors.Count
                });
            }

            // Сохранение валидных записей
            var (success, message, count) = await _dataService.UploadCsvAsync(fileName, validRecords);

            return Ok(new
            {
                message = message,
                fileName = fileName,
                recordsCount = count,
                validationSummary = new
                {
                    totalValidRows = validRecords.Count,
                    totalErrors = errors.Count
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing file upload with validation");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    [HttpGet("results")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetResults([FromQuery] FilterRequestDto filter)
    {
        try
        {
            var filterRequest = _mapper.Map<FilterRequest>(filter);
            var results = await _dataService.GetResultsAsync(filterRequest);
            var resultDtos = _mapper.Map<List<ResultDto>>(results);

            return Ok(new
            {
                count = resultDtos.Count,
                results = resultDtos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting results");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    [HttpGet("last-values")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetLastValues(
        [FromQuery] string fileName,
        [FromQuery] int count = 10)
    {
        try
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return BadRequest(new { error = "FileName is required" });
            }

            if (count < 1 || count > 100)
            {
                return BadRequest(new { error = "Count must be between 1 and 100" });
            }

            var values = await _dataService.GetLastValuesAsync(fileName, count);
            var valueDtos = _mapper.Map<List<CsvRecordDto>>(values);

            return Ok(new
            {
                fileName = fileName,
                count = valueDtos.Count,
                values = valueDtos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting last values for file {FileName}", fileName);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}