using Xunit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Controllers;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;
using Project_Display_MVC.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;

public class HomeControllerTests
{
    // Methode om een in-memory database te maken (zodat er niet met de echte database gewerkt hoeft te worden)
    private DbContextOptions<DBContextDisplay> GetInMemoryDbOptions()
    {
        return new DbContextOptionsBuilder<DBContextDisplay>()
            .UseInMemoryDatabase(databaseName: System.Guid.NewGuid().ToString())
            .Options;
    }

    // Mock voor IWebHostEnvironment om bestandsopslag te simuleren. Er wordt hier gegeven: een pad op (standaard "valid/path") om te doen alsof t een echte serveromgeving is
    private Mock<IWebHostEnvironment> GetMockEnvironment(string webRootPath = "valid/path")
    {
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.WebRootPath).Returns(webRootPath);
        return mockEnv;
    }

    // Mock voor de logger van VideoService
    private Mock<ILogger<VideoService>> GetMockVideoServiceLogger()
    {
        return new Mock<ILogger<VideoService>>();
    }

    // Zelfde als hierbovenmaar dan voor de controller
    private Mock<ILogger<HomeController>> GetMockControllerLogger()
    {
        return new Mock<ILogger<HomeController>>();
    }

    // Mock voor de MagicLinkService
    private Mock<IMagicLinkService> GetMockMagicLinkService()
    {
        return new Mock<IMagicLinkService>();
    }

    // Hulpmethode om een mock van IFormFile te maken. Hiermee doet het alsof het een bestand upload zonder echt een bestand te maken
    private Mock<IFormFile> GetMockFile(string fileName, string contentType, long length)
    {
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.ContentType).Returns(contentType);
        fileMock.Setup(f => f.Length).Returns(length);
        return fileMock;
    }

    #region Upload Method Tests - HomeController


    [Fact]
    public async Task Upload_ValidVideo_SavesAndShowsSuccess() // Test of een video succesvol geüpload kan worden
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        await context.SaveChangesAsync();

        //Nodige mocks maken
        var mockEnv = GetMockEnvironment();
        var mockLogger = GetMockVideoServiceLogger();
        var mockControllerLogger = GetMockControllerLogger();
        var mockMagicLinkService = GetMockMagicLinkService();

        var videoService = new VideoService(context, mockEnv.Object, mockLogger.Object);
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, videoService);
        controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>()) { ["SuccessMessage"] = null };

        var fileMock = GetMockFile("test.mp4", "video/mp4", 1024);

        // ACT
        var result = await controller.Upload(fileMock.Object, "Test Video", "Test Desc", 1);

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("Je video is succesvol geüpload en wacht op goedkeuring.", controller.TempData["SuccessMessage"]);
        var savedVideo = await context.Videos.FirstOrDefaultAsync();
        Assert.NotNull(savedVideo);
        Assert.Equal("Test Video", savedVideo.Title);
        Assert.Equal("Test Desc", savedVideo.Beschrijving);
        Assert.False(savedVideo.Goedgekeurd);
        Assert.Equal(1, savedVideo.StudentId);
    }

    [Fact]
    public async Task Upload_InvalidStudentId_ShowsError() // Test wat er gebeurt als ik een ongeldige studentId geef. Verwachting is dan ook een foutmelding en geen video in database
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);

        //Nodige mocks maken
        var mockEnv = GetMockEnvironment();
        var mockLogger = GetMockVideoServiceLogger();
        var mockControllerLogger = GetMockControllerLogger();
        var mockMagicLinkService = GetMockMagicLinkService();

        var videoService = new VideoService(context, mockEnv.Object, mockLogger.Object);
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, videoService);
        controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>()) { ["ErrorMessage"] = null };

        var fileMock = GetMockFile("test.mp4", "video/mp4", 1024);

        // ACT
        var result = await controller.Upload(fileMock.Object, "Test Video", "Test Desc", 999);

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("Ongeldige student. Neem contact op met de beheerder.", controller.TempData["ErrorMessage"]);
        Assert.Empty(context.Videos);
    }

    [Fact]
    public async Task Upload_FileTooLarge_ShowsError() // Test of ik een foutmelding krijg als het bestand te groot is
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        await context.SaveChangesAsync();

        //Nodige mocks maken (dit spreekt voor zich bij de andere tests dus laatste comment) 
        var mockEnv = GetMockEnvironment();
        var mockLogger = GetMockVideoServiceLogger();
        var mockControllerLogger = GetMockControllerLogger();
        var mockMagicLinkService = GetMockMagicLinkService();

        var videoService = new VideoService(context, mockEnv.Object, mockLogger.Object);
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, videoService);
        controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>()) { ["ErrorMessage"] = null };

        var fileMock = GetMockFile("test.mp4", "video/mp4", 101 * 1024 * 1024); // > 100 MB

        // ACT
        var result = await controller.Upload(fileMock.Object, "Test Video", "Test Desc", 1);

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("Bestand is te groot (max 100 MB).", controller.TempData["ErrorMessage"]);
        Assert.Empty(context.Videos);
    }

    #endregion

    #region VideoService Upload Tests

    [Fact]
    public async Task VideoService_UploadVideo_ValidInput_SavesVideo() // Test of de VideoService een video goed kan opslaan
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockLogger = GetMockVideoServiceLogger();
        var videoService = new VideoService(context, mockEnv.Object, mockLogger.Object);

        var fileMock = GetMockFile("test.mp4", "video/mp4", 1024);

        // ACT
        var (success, errorMessage, video) = await videoService.UploadVideoAsync(fileMock.Object, "Test Video", "Test Desc", 1);

        // ASSERT
        Assert.True(success);
        Assert.Null(errorMessage);
        Assert.NotNull(video);
        Assert.Equal("Test Video", video.Title);
        Assert.Equal("Test Desc", video.Beschrijving);
        Assert.False(video.Goedgekeurd);
        Assert.Equal(1, video.StudentId);
        Assert.StartsWith("/videos/", video.VideoPad);
        var savedVideo = await context.Videos.FirstOrDefaultAsync();
        Assert.NotNull(savedVideo);
    }
    #endregion

    #region Index Method Tests

    [Fact]
    public async Task Index_NoApprovedVideos_ReturnsEmptyList() // test of de index methodeeen lege lijst geeft als er geen goedgekeurde video's zijn
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.Add(new Video { Id = 1, Title = "Video", Beschrijving = "Desc", VideoPad = "/videos/v1.mp4", Goedgekeurd = false, StudentId = 1 });
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.Index();

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Empty(model);
    }

    [Fact]
    public async Task Index_WithApprovedVideos_ReturnsThreeVideos() // Test of de index methode alleen de eerste drie goedgekeurde videos geef
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.AddRange(
            new Video { Id = 1, Title = "V1", Beschrijving = "Desc1", VideoPad = "/videos/v1.mp4", Goedgekeurd = true, StudentId = 1 },
            new Video { Id = 2, Title = "V2", Beschrijving = "Desc2", VideoPad = "/videos/v2.mp4", Goedgekeurd = true, StudentId = 1 },
            new Video { Id = 3, Title = "V3", Beschrijving = "Desc3", VideoPad = "/videos/v3.mp4", Goedgekeurd = true, StudentId = 1 },
            new Video { Id = 4, Title = "V4", Beschrijving = "Desc4", VideoPad = "/videos/v4.mp4", Goedgekeurd = true, StudentId = 1 }
        );
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.Index();

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Equal(3, model.Count);
    }

    #endregion

    #region VideosOverzicht Method Tests

    [Fact]
    public async Task VideosOverzicht_EmptyDatabase_ReturnsEmptyList() // Test of VideosOverzicht een lege lijst geeft als de database leeg is
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.VideosOverzicht();

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Empty(model);
    }

    [Fact]
    public async Task VideosOverzicht_WithVideos_ReturnsAllVideos() // test of VideosOverzicht alle video's teruggeeft goedgekeurd of niet
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.AddRange(
            new Video { Id = 1, Title = "V1", Beschrijving = "Desc1", VideoPad = "/videos/v1.mp4", Goedgekeurd = true, StudentId = 1 },
            new Video { Id = 2, Title = "V2", Beschrijving = "Desc2", VideoPad = "/videos/v2.mp4", Goedgekeurd = false, StudentId = 1 }
        );
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.VideosOverzicht();

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Equal(2, model.Count);
    }

    #endregion

    #region BekijkenVideo Method Tests

    [Fact]
    public async Task BekijkenVideo_ValidId_ReturnsVideo() // Test of BekijkenVideo een video teruggeeft als het ID geldig is
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.Add(new Video { Id = 1, Title = "Test Video", Beschrijving = "Test Desc", VideoPad = "/videos/test.mp4", Goedgekeurd = true, StudentId = 1 });
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.BekijkenVideo(1);

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Video>(viewResult.Model);
        Assert.Equal("Test Video", model.Title);
    }

    [Fact]
    public async Task BekijkenVideo_InvalidId_ReturnsNotFound() // Test of BekijkenVideo een NotFound geeft als het ID niet geldi is
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.BekijkenVideo(999);

        // ASSERT
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task BekijkenVideo_NonApprovedVideo_ReturnsVideo() // Test of BekijkenVideo een niet goedgekeurde video toch teruggeeft
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.Add(new Video { Id = 1, Title = "Test Video", Beschrijving = "Desc", VideoPad = "/videos/v1.mp4", Goedgekeurd = false, StudentId = 1 });
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.BekijkenVideo(1);

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Video>(viewResult.Model);
        Assert.Equal("Test Video", model.Title);
    }

    #endregion

    #region SearchVideos Method Tests

    [Fact]
    public async Task SearchVideos_MatchingTitle_ReturnsFilteredList() // Test of SearchVideos videos vindt die matchen met de zoekterm
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.AddRange(
            new Video { Id = 1, Title = "Test Video", Beschrijving = "Desc1", VideoPad = "/videos/v1.mp4", Goedgekeurd = true, StudentId = 1 },
            new Video { Id = 2, Title = "Other", Beschrijving = "Desc2", VideoPad = "/videos/v2.mp4", Goedgekeurd = true, StudentId = 1 }
        );
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.SearchVideos("Test");

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Single(model);
        Assert.Equal("Test Video", model[0].Title);
    }

    [Fact]
    public async Task SearchVideos_NoMatches_ReturnsEmptyList() // Test of SearchVideos een lege lijst geeft als er geen matches zijn
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.Add(new Video { Id = 1, Title = "Test Video", Beschrijving = "Desc", VideoPad = "/videos/v1.mp4", Goedgekeurd = true, StudentId = 1 });
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.SearchVideos("None");

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Empty(model);
    }

    [Fact]
    public async Task SearchVideos_EmptySearchTerm_ReturnsAllVideos() // Test of SearchVideos alle videos geeft als de zoekterm leeg is
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);
        context.Studenten.Add(new Student { Id = 1, Email = "test@student.windesheim.nl" });
        context.Videos.AddRange(
            new Video { Id = 1, Title = "V1", Beschrijving = "Desc1", VideoPad = "/videos/v1.mp4", Goedgekeurd = true, StudentId = 1 },
            new Video { Id = 2, Title = "V2", Beschrijving = "Desc2", VideoPad = "/videos/v2.mp4", Goedgekeurd = true, StudentId = 1 }
        );
        await context.SaveChangesAsync();

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.SearchVideos("");

        // ASSERT
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Equal(2, model.Count);
    }

    #endregion

    #region BekijkenVideoAfspelen Method Tests

    [Fact]
    public async Task BekijkenVideoAfspelen_FileExists_ReturnsFile() // Test of BekijkenVideoAfspelen een bestand teruggeeft als het bestaat
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);

        var fakePath = Path.GetTempFileName();
        File.Create(fakePath).Close();
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.WebRootPath).Returns(Path.GetDirectoryName(fakePath));
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.BekijkenVideoAfspelen(Path.GetFileName(fakePath));

        // ASSERT
        var fileResult = Assert.IsType<PhysicalFileResult>(result);
        Assert.Equal("video/mp4", fileResult.ContentType);
        File.Delete(fakePath);
    }

    [Fact]
    public async Task BekijkenVideoAfspelen_FileNotExists_ReturnsNotFound()  // test of BekijkenVideoAfspelen een NotFound geeft als het bestand niet bestat
    {
        // ARRANGE
        var options = GetInMemoryDbOptions();
        using var context = new DBContextDisplay(options);

        var mockEnv = GetMockEnvironment();
        var mockMagicLinkService = GetMockMagicLinkService();
        var mockControllerLogger = GetMockControllerLogger();
        var controller = new HomeController(mockControllerLogger.Object, mockMagicLinkService.Object, mockEnv.Object, context, null);

        // ACT
        var result = await controller.BekijkenVideoAfspelen("nonexistent.mp4");

        // ASSERT
        Assert.IsType<NotFoundResult>(result);
    }

    #endregion
}