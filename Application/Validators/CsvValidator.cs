using System.Globalization;
using TimescaleDataAPI.Domain.Services;

namespace TimescaleDataAPI.Application.Validators
{
    public class CsvValidationResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public int ErrorLine { get; set; }
        public List<CsvRecord> Records { get; set; } = new();
        public int TotalRows { get; set; }
        public int ValidRows { get; set; }
        public int InvalidRows { get; set; }
    }

    public static class CsvValidator
    {
        private static readonly DateTime MinDate = new(2000, 1, 1);
        private static readonly DateTime MaxDate = DateTime.UtcNow;

        private static bool IsCommentLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var trimmed = line.TrimStart();

            return trimmed.StartsWith("#") ||     
                   trimmed.StartsWith("//") ||     
                   trimmed.StartsWith("--") ||     
                   trimmed.StartsWith("/*") ||     
                   trimmed.StartsWith("*") ||      
                   trimmed.StartsWith("REM") ||    
                   trimmed.StartsWith("'");        
        }

        public static async Task<CsvValidationResult> ValidateAsync(Stream stream)
        {
            var result = new CsvValidationResult();
            var records = new List<CsvRecord>();
            int lineNumber = 0;

            using var reader = new StreamReader(stream);
            string? line;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                lineNumber++;

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (IsCommentLine(line))
                    continue;


                if (line.StartsWith("Date;ExecutionTime;Value"))
                    continue;

                if (lineNumber > 10000)
                {
                    result.ErrorMessage = "CSV file cannot contain more than 10,000 data rows";
                    result.ErrorLine = lineNumber;
                    return result;
                }

                var parts = line.Split(';');

                if (parts.Length != 3)
                {
                    result.ErrorMessage = $"Invalid CSV format at line {lineNumber}: expected 3 columns, got {parts.Length}";
                    result.ErrorLine = lineNumber;
                    return result;
                }

                var validationError = ValidateLine(parts, lineNumber, out var record);
                if (validationError != null)
                {
                    result.ErrorMessage = validationError;
                    result.ErrorLine = lineNumber;
                    return result;
                }

                if (record != null && record.Date.Kind != DateTimeKind.Utc)
                {
                    record.Date = DateTime.SpecifyKind(record.Date, DateTimeKind.Utc);
                }

                records.Add(record!);
            }

            if (records.Count < 1)
            {
                result.ErrorMessage = "CSV file must contain at least 1 valid data row";
                return result;
            }

            result.IsValid = true;
            result.Records = records;
            result.TotalRows = lineNumber;
            result.ValidRows = records.Count;
            return result;
        }

        private static string? ValidateLine(string[] parts, int lineNumber, out CsvRecord? record)
        {
            record = null;

            // Парсинг Date с указанием UTC
            if (!DateTime.TryParseExact(parts[0], "yyyy-MM-ddTHH-mm-ss.ffffZ",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
            {
                return $"Invalid date format at line {lineNumber}: {parts[0]}. Expected format: yyyy-MM-ddTHH-mm-ss.ffffZ";
            }

            if (date.Kind != DateTimeKind.Utc)
            {
                date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
            }

            if (date < MinDate || date > MaxDate)
            {
                return $"Date at line {lineNumber} must be between 01.01.2000 and current time";
            }

            // Парсинг ExecutionTime
            if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var executionTime))
            {
                return $"Invalid ExecutionTime format at line {lineNumber}: {parts[1]}";
            }

            if (executionTime < 0)
            {
                return $"ExecutionTime cannot be negative at line {lineNumber}";
            }

            // Парсинг Value
            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                return $"Invalid Value format at line {lineNumber}: {parts[2]}";
            }

            if (value < 0)
            {
                return $"Value cannot be negative at line {lineNumber}";
            }

            record = new CsvRecord
            {
                Date = date, 
                ExecutionTime = executionTime,
                Value = value
            };

            return null;
        }

        /// Валидация с возможностью продолжения при ошибках (сбор всех ошибок)
        public static async Task<(bool isValid, List<CsvRecord> validRecords, List<string> errors)>
            ValidateWithErrorCollectionAsync(Stream stream, CancellationToken cancellationToken = default)
        {
            var validRecords = new List<CsvRecord>();
            var errors = new List<string>();
            int lineNumber = 0;

            using var reader = new StreamReader(stream);
            string? line;

            while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
            {
                lineNumber++;

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (lineNumber > 10000)
                {
                    errors.Add($"File exceeds maximum limit of 10,000 rows (found at line {lineNumber})");
                    break;
                }

                var parts = line.Split(';');
                if (parts.Length != 3)
                {
                    errors.Add($"Line {lineNumber}: expected 3 columns, got {parts.Length}");
                    continue;
                }

                var validationError = ValidateLine(parts, lineNumber, out var record);
                if (validationError != null)
                {
                    errors.Add($"Line {lineNumber}: {validationError}");
                    continue;
                }

                validRecords.Add(record!);
            }

            if (validRecords.Count < 1 && errors.Count == 0)
            {
                errors.Add("File must contain at least 1 valid data row");
            }

            return (errors.Count == 0 && validRecords.Count >= 1, validRecords, errors);
        }
    }
}