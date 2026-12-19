using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace TojTech.Web.Localization;

/// <summary>
/// Числа и даты обязательны и без атрибута [Required], но сообщение у них стандартное, английское
/// («The Price field is required»). Здесь таким полям задаётся переводимое сообщение.
/// </summary>
public sealed class RequiredMessageProvider : IValidationMetadataProvider
{
    private const string Message = "Заполните это поле";

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        var type = context.Key.ModelType;
        var validators = context.ValidationMetadata.ValidatorMetadata;
        var required = validators.OfType<RequiredAttribute>().FirstOrDefault();

        if (required is null && type.IsValueType && Nullable.GetUnderlyingType(type) is null)
            validators.Add(new RequiredAttribute { ErrorMessage = Message });
        else if (required is { ErrorMessage: null, ErrorMessageResourceName: null })
            required.ErrorMessage = Message;
    }
}
