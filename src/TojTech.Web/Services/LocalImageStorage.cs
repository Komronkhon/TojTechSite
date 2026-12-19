using TojTech.Web.Common;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services;

/// <summary>
/// Хранит изображения в папке wwwroot/uploads. Имя файла генерируется заново (GUID),
/// чтобы пользователь не мог перезаписать чужой файл или подсунуть путь вида "../".
/// </summary>
public class LocalImageStorage : IImageStorage
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly IWebHostEnvironment _environment;

    public LocalImageStorage(IWebHostEnvironment environment) => _environment = environment;

    private string UploadsFolder => Path.Combine(_environment.WebRootPath, "uploads");

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
            return ServiceResult<string>.Failure(Tr("Файл пустой."));
        if (file.Length > MaxBytes)
            return ServiceResult<string>.Failure(Tr("Размер изображения не должен превышать 2 МБ."));

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return ServiceResult<string>.Failure(Tr("Допустимы только файлы JPG, PNG и WEBP."));

        Directory.CreateDirectory(UploadsFolder);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(UploadsFolder, fileName);

        await using (var stream = File.Create(fullPath))
        {
            await file.CopyToAsync(stream);
        }

        return ServiceResult<string>.Success($"/uploads/{fileName}");
    }

    public void Delete(string? url)
    {
        // Удаляем только то, что сами загрузили (папка uploads), но не стандартные картинки
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/", StringComparison.Ordinal))
            return;

        var fileName = Path.GetFileName(url);
        var fullPath = Path.Combine(UploadsFolder, fileName);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }
}
