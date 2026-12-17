using System;
using System.Globalization;
using System.Windows.Data;

namespace BlogReader.ValueConverters
{
    public class FavoriteAuthorMenuHeaderConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                string author = values != null && values.Length > 0 ? values[0] as string : null;
                string source = values != null && values.Length > 1 ? values[1] as string : null;
                bool isFavorite = values != null && values.Length > 2 && values[2] is bool favorite && favorite;

                if (string.IsNullOrWhiteSpace(author))
                {
                    return isFavorite ? "Remove favorite" : "Favorite author";
                }

                author = author.Trim();
                string sourceName = string.IsNullOrWhiteSpace(source) ? null : source.Trim();
                if (isFavorite)
                {
                    return sourceName == null
                        ? $"Remove favorite for {author}"
                        : $"Remove favorite for {author} on {sourceName}";
                }

                return sourceName == null
                    ? $"Favorite posts by {author}"
                    : $"Favorite posts by {author} on {sourceName}";
            }
            catch (Exception ex) { }

            return "Remove favorite!!!";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
