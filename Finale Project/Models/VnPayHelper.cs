using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Finale_Project.Models
{
    public static class VnPayHelper
    {
        public static string HmacSHA512(string key, string inputData)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
            var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(inputData));
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
        }

        public static string BuildRawData(SortedList<string, string> values)
        {
            var sb = new StringBuilder();
            foreach (var item in values)
            {
                // skip empty keys/values
                if (string.IsNullOrEmpty(item.Key) || item.Value == null)
                    continue;

                sb.Append(UrlEncode(item.Key));
                sb.Append('=');
                sb.Append(UrlEncode(item.Value));
                sb.Append('&');
            }

            if (sb.Length > 0)
                sb.Length--; // remove trailing '&'

            return sb.ToString();
        }

        // New helper: build raw data WITHOUT URL-encoding (some VNPay docs/examples use raw values for signature)
        public static string BuildRawDataWithoutEncoding(SortedList<string, string> values)
        {
            var sb = new StringBuilder();
            foreach (var item in values)
            {
                if (string.IsNullOrEmpty(item.Key) || item.Value == null)
                    continue;

                sb.Append(item.Key);
                sb.Append('=');
                sb.Append(item.Value);
                sb.Append('&');
            }

            if (sb.Length > 0)
                sb.Length--;

            return sb.ToString();
        }

        public static string BuildQueryString(SortedList<string, string> values)
        {
            var sb = new StringBuilder();
            foreach (var item in values)
            {
                sb.Append(UrlEncode(item.Key));
                sb.Append('=');
                sb.Append(UrlEncode(item.Value)); 
                sb.Append('&');
            }
            if (sb.Length > 0)
                sb.Length--;
            return sb.ToString();
        }

        private static string UrlEncode(string value)
        {
            return WebUtility.UrlEncode(value).Replace("+", "%20");
        }
    }
}
