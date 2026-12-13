using BlogReader.Commands;
using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using BlogReader.Stores;
using BlogReader.ViewModels;
using Serilog;
using System;

namespace BlogReader.Commands.Settings
{
    public class UnhideAuthorCommand : BaseCommand
    {
        private readonly SettingsViewModel _viewModel;
        private readonly BlogPostItemsStore _blogPostItemsStore;
        private readonly NotificationsStore _notificationsStore;

        public UnhideAuthorCommand(SettingsViewModel viewModel,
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

                _blogPostItemsStore.UnhideAuthor(id);
                _viewModel.LoadHiddenAuthors();

                var notification = new Notification(MessageType.Success, "Author unhidden");
                _notificationsStore.AddNotification(notification);
                base.Execute(parameter);
            }
            catch (Exception ex)
            {
                var error = new Notification(MessageType.Error, "Failed to unhide author", ex.ToString());
                _notificationsStore.AddNotification(error);
                Log.Error(ex, "Failed to unhide author");
            }
        }
    }
}
