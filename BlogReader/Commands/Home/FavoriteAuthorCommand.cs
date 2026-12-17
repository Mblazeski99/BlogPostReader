using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using BlogReader.Stores;
using Serilog;
using System;

namespace BlogReader.Commands.Home
{
    public class FavoriteAuthorCommand : BaseCommand
    {
        private readonly BlogPostItemsStore _blogPostItemsStore;
        private readonly NotificationsStore _notificationsStore;

        public FavoriteAuthorCommand(BlogPostItemsStore blogPostItemsStore, NotificationsStore notificationsStore)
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

                bool wasFavorite = _blogPostItemsStore.IsAuthorFavorite(item.SourceId, item.Author);
                _blogPostItemsStore.ToggleFavoriteAuthor(item.SourceId, item.Author);

                string sourceName = string.IsNullOrWhiteSpace(item.SourceName) ? "this source" : item.SourceName.Trim();
                string message = wasFavorite
                    ? $"Removed favorite for {item.Author.Trim()} on {sourceName}"
                    : $"Posts by {item.Author.Trim()} on {sourceName} are favorited";

                _notificationsStore.AddNotification(new Notification(MessageType.Success, message));
                base.Execute(parameter);
            }
            catch (Exception ex)
            {
                var error = new Notification(MessageType.Error, "Failed to update favorite author", ex.ToString());
                _notificationsStore.AddNotification(error);
                Log.Error(ex, "Failed to update favorite author");
            }
        }
    }
}
