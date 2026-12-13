using System;

namespace BlogReader.Helpers
{
    public static class AuthorName
    {
        public static string Collapse(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            return string.Join(" ", name.Split(Array.Empty<char>(), StringSplitOptions.RemoveEmptyEntries));
        }

        public static string Normalize(string name)
        {
            return Collapse(name).ToLowerInvariant();
        }
    }
}
