using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace BlogReader.ValueConverters
{
    public class BlogPostImageConverter : IMultiValueConverter
    {
        private const int PlaceholderCount = 5;
        private static readonly BitmapImage[] Placeholders = CreatePlaceholders();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            string imageLink = values != null && values.Length > 0 ? values[0] as string : null;
            if (string.IsNullOrWhiteSpace(imageLink) == false && Uri.TryCreate(imageLink, UriKind.Absolute, out Uri imageUri))
            {
                try
                {
                    return new BitmapImage(imageUri);
                }
                catch (Exception)
                {
                }
            }

            string id = values != null && values.Length > 1 ? values[1]?.ToString() : null;
            int index = string.IsNullOrEmpty(id)
                ? Random.Shared.Next(PlaceholderCount)
                : (int)((uint)id.GetHashCode() % PlaceholderCount);

            return Placeholders[index];
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        private static BitmapImage[] CreatePlaceholders()
        {
            var images = new BitmapImage[PlaceholderCount];
            
            try
            {
                for (int i = 0; i < PlaceholderCount; i++)
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri($"pack://application:,,,/Assets/DefaultBlogImage{i + 1}.jpg", UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();
                    images[i] = image;
                }
            }
            catch (Exception ex) {}

            return images;
        }
    }
}
