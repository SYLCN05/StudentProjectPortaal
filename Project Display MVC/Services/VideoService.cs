// Services/VideoService.cs
using Microsoft.AspNetCore.Http;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Project_Display_MVC.Services
{
    public class VideoService
    {
        private readonly DBContextDisplay _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<VideoService> _logger;

        public VideoService(DBContextDisplay context, IWebHostEnvironment environment, ILogger<VideoService> logger)
        {
            _context = context;
            _environment = environment;
            _logger = logger;
        }

        public async Task<(bool Success, string ErrorMessage, Video Video)> UploadVideoAsync(IFormFile videoFile, string title, string beschrijving, int studentId)
        {
            // Valideren van de inputs van de video
            if (videoFile == null || videoFile.Length == 0)
            {
                _logger.LogWarning("Geen video bestand");
                return (false, "Please select a video file to upload.", null);
            }

            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(beschrijving))
            {
                _logger.LogWarning("Titel of beschrijving leeg");
                return (false, "Title and description are required.", null);
            }

            // Valideren van de video type
            var allowedExtensions = new[] { ".mp4", ".avi", ".mov" };
            var fileExtension = Path.GetExtension(videoFile.FileName).ToLower();
            if (!allowedExtensions.Contains(fileExtension))
            {
                _logger.LogWarning("Verkeerd bestand: {FileExtension}. Toegestaan: {AllowedTypes}", fileExtension, string.Join(", ", allowedExtensions));
                return (false, "Only MP4, AVI, and MOV files are allowed.", null);
            }

            try
            {
                // Video file opslaan
                var videoPath = await SaveVideoFileAsync(videoFile);
                if (string.IsNullOrEmpty(videoPath))
                {
                    _logger.LogError("Video opslaan mislukt");
                    return (false, "Failed to save the video file.", null);
                }

                // Nieuwe video entry maken
                var video = new Video
                {
                    Title = title,
                    Beschrijving = beschrijving,
                    Goedgekeurd = false,
                    UploadDatum = DateTime.UtcNow,
                    StudentId = studentId,
                    VideoPad = videoPath
                };

                // Toevoegen aan de database
                _logger.LogInformation("Video toevoegen: Titel={Title}, StudentId={StudentId}", video.Title, video.StudentId);
                _context.Videos.Add(video);

                // Veranderingen opslaan naar de database
                _logger.LogInformation("Database opslaan");
                await _context.SaveChangesAsync();
                _logger.LogInformation("Video opgeslagen Id={VideoId}", video.Id);

                return (true, null, video);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout bij video upload database");
                return (false, $"An error occurred while uploading the video: {ex.Message}", null);
            }
        }

        private async Task<string> SaveVideoFileAsync(IFormFile videoFile)
        {
            try
            {
                var videosFolder = Path.Combine(_environment.WebRootPath, "videos");
                if (!Directory.Exists(videosFolder))
                {
                    _logger.LogInformation("Videos map maken: {VideosFolder}", videosFolder);
                    Directory.CreateDirectory(videosFolder);
                }

                var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(videoFile.FileName)}";
                var filePath = Path.Combine(videosFolder, uniqueFileName);

                _logger.LogInformation("Video opslaan: {FilePath}", filePath);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await videoFile.CopyToAsync(stream);
                }

                return $"/videos/{uniqueFileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout bij video opslaan");
                return null;
            }
        }
    }
}