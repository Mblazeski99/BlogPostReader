using BlogReader.Data;
using BlogReader.DataModels;
using BlogReader.Helpers;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace BlogReader.Stores
{
    public class NotificationsStore : BaseStore
    {
        private readonly BlogReaderDb _database;
        private readonly ObservableCollection<Notification> _notifications;

        public event Action NotificationsChanged;
        public event EventHandler NotificationAdded;

        public NotificationsStore(BlogReaderDb database) : base()
        {
            _database = database;
            _notifications = new ObservableCollection<Notification>();

            try
            {
                foreach (var notification in _database.GetAllNotifications())
                {
                    _notifications.Add(notification);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "NotificationsStore constructor failed!");
            }
        }

        public ObservableCollection<Notification> GetAllNotifications()
        {
            return _notifications.OrderByDescending(n => n.DateCreated).ToObservableCollection();
        }

        public void AddNotification(Notification notification)
        {
            notification.DateCreated = DateTime.Now;

            try
            {
                _database.InsertNotification(notification);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to save notification");
            }

            _notifications.Add(notification);

            NotificationAdded?.Invoke(notification, new EventArgs());
            NotificationsChanged?.Invoke();
        }

        public void ClearNotifications()
        {
            _database.ClearNotifications();
            _notifications?.Clear();
            NotificationsChanged?.Invoke();
        }
    }
}
