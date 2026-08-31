using Microsoft.AspNetCore.Http;

namespace TimescaleDataAPI.Application.DTOs
{
    public class UploadFileRequestDto
    {
        public IFormFile File { get; set; } = null!;
    }
}