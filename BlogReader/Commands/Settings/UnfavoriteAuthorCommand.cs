using BlogReader.Commands;
using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using BlogReader.Stores;
using BlogReader.ViewModels;
using Serilog;
using System;

namespace BlogReader.Commands.Settings
{
    public class UnfavoriteAuthorCommand : BaseCommand
    {
        private readonly SettingsViewModel _viewModel;
        private readonly BlogPostItemsStore _blogPostItemsStore;
        private readonly NotificationsStore _notificationsStore;

        public UnfavoriteAuthorCommand(SettingsViewModel viewModel,
            BlogPostItemsStore blogPostItemsStore,
            NotificationsStore notificationsStore)
        {
            _viewModel = viewModel;
            _blogPostItemsStore = blogPostItemsStore;
            _notificationsStore = notificationsStore;
        }

        public override bool CanExecute(object parameter)
        {
            return parameter is string id && string.IsNullOrWhiteSpace(id) == false;
        }

        public override void Execute(object parameter)
        {
            try
            {
                if (parameter is not string id || string.IsNullOrWhiteSpace(id))
                {
                    return;
                }

                _blogPostItemsStore.UnfavoriteAuthor(id);
                _viewModel.LoadFavoriteAuthors();

                _notificationsStore.AddNotification(new Notification(MessageType.Success, "Author unfavorited"));
                base.Execute(parameter);
            }
            catch (Exception ex)
            {
                var error = new Notification(MessageType.Error, "Failed to unfavorite author", ex.ToString());
                _notificationsStore.AddNotification(error);
                Log.Error(ex, "Failed to unfavorite author");
            }
        }
    }
}
