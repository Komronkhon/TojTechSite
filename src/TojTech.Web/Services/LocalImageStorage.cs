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

    private readonly IWebHostEnvironment _environment;

    public LocalImageStorage(IWebHostEnvironment environment) => _environment = environment;

    private string UploadsFolder => Path.Combine(_environment.WebRootPath, "uploads");

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
            return ServiceResult<string>.Failure(Tr("Файл пустой."));
        if (file.Length > MaxBytes)
            return ServiceResult<string>.Failure(Tr("Размер изображения не должен превышать 2 МБ."));

        // Расширение определяем по содержимому: имя файла легко подделать
        var extension = await DetectExtensionAsync(file);
        if (extension is null)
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

    /// <summary>Узнаёт формат по первым байтам файла; null — это не JPG, PNG или WEBP.</summary>
    private static async Task<string?> DetectExtensionAsync(IFormFile file)
    {
        var head = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);
        if (read < head.Length) return null;

        if (head.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ".jpg";
        if (head.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
        if (head.AsSpan(0, 4).SequenceEqual("RIFF"u8) && head.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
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
