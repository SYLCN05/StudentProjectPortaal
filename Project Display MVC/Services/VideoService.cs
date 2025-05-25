using Microsoft.AspNetCore.Http;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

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
            // Validatie studentId
            if (!await _context.Studenten.AnyAsync(s => s.Id == studentId))
            {
                _logger.LogWarning("Ongeldige studentId: {StudentId}", studentId);
                return (false, "Ongeldige student. Neem contact op met de beheerder.", null);
            }

            // Validatie titel
            if (string.IsNullOrWhiteSpace(title))
            {
                _logger.LogWarning("Titel is leeg");
                return (false, "Vul de projectnaam in.", null);
            }

            // Validatie beschrijving
            if (string.IsNullOrWhiteSpace(beschrijving))
            {
                _logger.LogWarning("Beschrijving is leeg");
                return (false, "Vul de beschrijving in.", null);
            }

            // Validatie videobestand
            if (videoFile == null || videoFile.Length == 0)
            {
                _logger.LogWarning("Geen videobestand geselecteerd");
                return (false, "Selecteer een videobestand.", null);
            }

            // Validatie bestandstype (alleen MP4)
            if (videoFile.ContentType != "video/mp4")
            {
                _logger.LogWarning("Verkeerd bestandstype: {ContentType}", videoFile.ContentType);
                return (false, "Alleen MP4-bestanden zijn toegestaan.", null);
            }

            // Validatie bestandsgrootte (max 100 MB)
            if (videoFile.Length > 100 * 1024 * 1024)
            {
                _logger.LogWarning("Bestand te groot: {FileSize} bytes", videoFile.Length);
                return (false, "Bestand is te groot (max 100 MB).", null);
            }

            try
            {
                // Video opslaan
                var videoPath = await SaveVideoFileAsync(videoFile);
                if (string.IsNullOrEmpty(videoPath))
                {
                    _logger.LogError("Video opslaan mislukt");
                    return (false, "Kon het videobestand niet opslaan.", null);
                }

                // Video object aanmaken
                var video = new Video
                {
                    Title = title,
                    Beschrijving = beschrijving,
                    Goedgekeurd = false,
                    UploadDatum = DateTime.UtcNow,
                    StudentId = studentId,
                    VideoPad = videoPath
                };

                // Opslaan in database
                _context.Videos.Add(video);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Video opgeslagen: Id={VideoId}, Titel={Title}", video.Id, video.Title);

                return (true, null, video);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout bij video-upload");
                return (false, "Fout bij het uploaden van de video.", null);
            }
        }

        private async Task<string> SaveVideoFileAsync(IFormFile videoFile)
        {
            try
            {
                var videosFolder = Path.Combine(_environment.WebRootPath, "videos");
                if (!Directory.Exists(videosFolder))
                {
                    Directory.CreateDirectory(videosFolder);
                    _logger.LogInformation("Videos map aangemaakt: {VideosFolder}", videosFolder);
                }

                var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(videoFile.FileName)}";
                var filePath = Path.Combine(videosFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await videoFile.CopyToAsync(stream);
                }

                _logger.LogInformation("Video opgeslagen: {FilePath}", filePath);
                return $"/videos/{uniqueFileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout bij opslaan videobestand");
                return null;
            }
        }
    }
}