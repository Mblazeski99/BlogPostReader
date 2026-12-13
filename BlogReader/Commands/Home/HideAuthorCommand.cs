using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using BlogReader.Stores;
using Serilog;
using System;

namespace BlogReader.Commands.Home
{
    public class HideAuthorCommand : BaseCommand
    {
        private readonly BlogPostItemsStore _blogPostItemsStore;
        private readonly NotificationsStore _notificationsStore;

        public HideAuthorCommand(BlogPostItemsStore blogPostItemsStore, NotificationsStore notificationsStore)
        {
            _blogPostItemsStore = blogPostItemsStore;
            _notificationsStore = notificationsStore;
        }

        public override bool CanExecute(object parameter)
        {
            return parameter is BlogPostItem item
                && string.IsNullOrWhiteSpace(item.Author) == false
                && string.IsNullOrWhiteSpace(item.SourceId) == false;
        }

        public override void Execute(object parameter)
        {
            try
            {
                if (parameter is not BlogPostItem item
                    || string.IsNullOrWhiteSpace(item.Author)
                    || string.IsNullOrWhiteSpace(item.SourceId))
                {
                    return;
                }

                _blogPostItemsStore.HideAuthor(item.SourceId, item.Author);

                string sourceName = string.IsNullOrWhiteSpace(item.SourceName) ? "this source" : item.SourceName.Trim();

                var notification = new Notification(
                    MessageType.Success,
                    $"Posts by {item.Author.Trim()} on {sourceName} are hidden");

                _notificationsStore.AddNotification(notification);

                base.Execute(parameter);
            }
            catch (Exception ex)
            {
                var error = new Notification(MessageType.Error, "Failed to hide author", ex.ToString());
                _notificationsStore.AddNotification(error);
                Log.Error(ex, "Failed to hide author");
            }
        }
    }
}
