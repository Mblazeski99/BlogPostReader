using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BlogReader.Views
{
    public partial class HomeView : UserControl
    {
        public HomeView()
        {
            InitializeComponent();
        }

        private void BlogPostItemsList_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled || sender is not Control list)
                return;

            e.Handled = true;

            var redirected = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent,
                Source = sender
            };

            if (list.Parent is UIElement parent)
                parent.RaiseEvent(redirected);
        }
    }
}
