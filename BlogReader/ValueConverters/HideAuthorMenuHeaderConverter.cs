using System;
using System.Globalization;
using System.Windows.Data;

namespace BlogReader.ValueConverters
{
    public class HideAuthorMenuHeaderConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                string author = values != null && values.Length > 0 ? values[0] as string : null;
                string source = values != null && values.Length > 1 ? values[1] as string : null;

                if (string.IsNullOrWhiteSpace(author))
                {
                    return "Hide author";
                }

                author = author.Trim();
                if (string.IsNullOrWhiteSpace(source))
                {
                    return $"Hide posts by {author}";
                }

                return $"Hide posts by {author} on {source.Trim()}";
            }
            catch (Exception ex) { }

            return "Hide author";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
