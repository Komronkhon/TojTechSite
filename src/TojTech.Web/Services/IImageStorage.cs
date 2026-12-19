using TojTech.Web.Common;

namespace TojTech.Web.Services;

/// <summary>Сохранение загруженных изображений товаров.</summary>
public interface IImageStorage
{
    Task<ServiceResult<string>> SaveAsync(IFormFile file);
    void Delete(string? url);
}
