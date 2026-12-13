using BlogReader.DataModels;
using BlogReader.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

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

        private void BlogPostItemsList_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.Key != Key.Enter && e.Key != Key.Return)
                    return;

                if (sender is not ListView list || list.DataContext is not HomeViewModel viewModel)
                    return;

                var focusedItem = FindAncestor<ListViewItem>(Keyboard.FocusedElement as DependencyObject);
                var blogPostItem = focusedItem?.DataContext as BlogPostItem ?? list.SelectedItem as BlogPostItem;
                if (blogPostItem == null)
                    return;

                if (focusedItem != null)
                    focusedItem.IsSelected = true;

                viewModel.SelectBlogPostItemCommand.Execute(blogPostItem);
                e.Handled = true;
            }
            catch (Exception ex) { }
        }

        private void BlogPostItemsList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                e.Handled = true;

                var listItem = FindAncestor<ListViewItem>(e.OriginalSource as DependencyObject);
                if (listItem != null)
                    listItem.IsSelected = false;

                var card = FindAncestor<Border>(e.OriginalSource as DependencyObject);
                while (card != null && card.ContextMenu == null)
                    card = FindAncestor<Border>(VisualTreeHelper.GetParent(card));

                if (card?.ContextMenu == null)
                    return;

                card.ContextMenu.PlacementTarget = card;
                card.ContextMenu.IsOpen = true;
            }
            catch (Exception ex) { }
        }

        private static T FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null && current is not T)
                current = VisualTreeHelper.GetParent(current);

            return current as T;
        }
    }
}
