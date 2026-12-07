using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SampleApp.Validation
{
    /// <summary>
    /// Limits the number of words in a string.
    /// In the browser it is checked by the <c>maxWords</c> rule of jQuery Validation's
    /// additional-methods.js (connected in wwwroot/js/max-words.js, loaded by Pages/Contact/Index.cshtml); words are counted the same way on both sides.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed partial class MaxWordsAttribute(int maxWords)
        : ValidationAttribute("The {0} field must have {1} words or fewer."), IClientModelValidator
    {
        public int MaxWords { get; } = maxWords;

        // Same pattern as additional-methods.js: /\b\w+\b/g (ASCII word characters, like JavaScript)
        // Built at compile time by the regex source generator (SYSLIB1045).
        [GeneratedRegex(@"\b\w+\b", RegexOptions.ECMAScript)]
        private static partial Regex WordRegex();

        public static int CountWords(string? value)
        {
            return string.IsNullOrEmpty(value) ? 0 : WordRegex().Count(value);
        }

        public override bool IsValid(object? value)
        {
            return CountWords(value as string) <= MaxWords;
        }

        public override string FormatErrorMessage(string name)
        {
            return string.Format(System.Globalization.CultureInfo.CurrentCulture,
                ErrorMessageString, name, MaxWords);
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            // Emits data-val-maxwords / data-val-maxwords-max for jquery.validate.unobtrusive.
            context.Attributes.TryAdd("data-val", "true");
            context.Attributes.TryAdd("data-val-maxwords", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
            context.Attributes.TryAdd("data-val-maxwords-max", MaxWords.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
