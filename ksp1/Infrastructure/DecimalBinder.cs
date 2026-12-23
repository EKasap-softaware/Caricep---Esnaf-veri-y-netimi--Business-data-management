using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ksp1.Infrastructure
{
    /// <summary>
    /// Tutarları sunucunun dilinden bağımsız okur. Tarayıcı 12,50 TL'yi "12.50" gönderir; Türkçe
    /// Windows'ta varsayılan okuyucu bunu 1250 sanabilir. Virgül varsa Türkçe, yoksa nokta ondalıktır.
    /// </summary>
    public sealed class DecimalBinder : IModelBinder
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public Task BindModelAsync(ModelBindingContext context)
        {
            var result = context.ValueProvider.GetValue(context.ModelName);
            if (result == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            context.ModelState.SetModelValue(context.ModelName, result);
            var text = result.FirstValue?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                if (context.ModelMetadata.IsReferenceOrNullableType)
                {
                    context.Result = ModelBindingResult.Success(null);
                }

                return Task.CompletedTask;
            }

            if (TryRead(text, out var value))
            {
                context.Result = ModelBindingResult.Success(value);
            }
            else
            {
                context.ModelState.TryAddModelError(context.ModelName, "Geçerli bir sayı girin.");
            }

            return Task.CompletedTask;
        }

        public static bool TryRead(string text, out decimal value) =>
            decimal.TryParse(text, NumberStyles.Number, text.Contains(',') ? Turkish : CultureInfo.InvariantCulture, out value);
    }

    public sealed class DecimalBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
            context.Metadata.UnderlyingOrModelType == typeof(decimal) ? new DecimalBinder() : null;
    }
}
