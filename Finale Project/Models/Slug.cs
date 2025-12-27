using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;

namespace Finale_Project.Models
{
    public static class SlugHelper
    {
        public static string ToSlug(this string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return string.Empty;

            title = title.ToLowerInvariant();
            title = title.Replace("đ", "d");

            // Replace Vietnamese accented characters
            title = Regex.Replace(title, @"[ôốồổỗộơớởờỡợ]", "o");

            // Remove diacritics
            title = title.Normalize(NormalizationForm.FormD)
                         .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                         .Aggregate(string.Empty, (current, c) => current + c);

            // Remove non-alphanumeric characters and replace spaces with hyphens
            title = Regex.Replace(title, @"[^a-z0-9\s-]", "")
                         .Trim()
                         .Replace(' ', '-');

            // Remove duplicate hyphens
            title = Regex.Replace(title, @"-+", "-");

            return title;
        }
    }
}
