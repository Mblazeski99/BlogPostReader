using BlogReader.Commands;
using BlogReader.Commands.Settings;
using BlogReader.DataModels;
using BlogReader.Stores;
using System.Collections.ObjectModel;
using System.Linq;

namespace BlogReader.ViewModels
{
    public class SettingsViewModel : BaseViewModel
    {
        private readonly BlogPostItemsStore _blogPostItemsStore;
        private readonly ObservableCollection<HiddenAuthor> _hiddenAuthors = new ObservableCollection<HiddenAuthor>();
        private readonly ObservableCollection<FavoriteAuthor> _favoriteAuthors = new ObservableCollection<FavoriteAuthor>();

        public ObservableCollection<HiddenAuthor> HiddenAuthors => _hiddenAuthors;
        public ObservableCollection<FavoriteAuthor> FavoriteAuthors => _favoriteAuthors;
        public bool HasHiddenAuthors => _hiddenAuthors.Any();
        public bool HasFavoriteAuthors => _favoriteAuthors.Any();
        public BaseCommand UnhideAuthorCommand { get; }
        public BaseCommand UnfavoriteAuthorCommand { get; }

        public SettingsViewModel(BlogPostItemsStore blogPostItemsStore, NotificationsStore notificationsStore)
        {
            _blogPostItemsStore = blogPostItemsStore;
            UnhideAuthorCommand = new UnhideAuthorCommand(this, blogPostItemsStore, notificationsStore);
            UnfavoriteAuthorCommand = new UnfavoriteAuthorCommand(this, blogPostItemsStore, notificationsStore);
            LoadHiddenAuthors();
            LoadFavoriteAuthors();
        }

        public void LoadHiddenAuthors()
        {
            _hiddenAuthors.Clear();
            foreach (HiddenAuthor hiddenAuthor in _blogPostItemsStore.GetAllHiddenAuthors())
            {
                _hiddenAuthors.Add(hiddenAuthor);
            }

            OnPropertyChanged(nameof(HasHiddenAuthors));
        }

        public void LoadFavoriteAuthors()
        {
            _favoriteAuthors.Clear();
            foreach (FavoriteAuthor favoriteAuthor in _blogPostItemsStore.GetAllFavoriteAuthors())
            {
                _favoriteAuthors.Add(favoriteAuthor);
            }

            OnPropertyChanged(nameof(HasFavoriteAuthors));
        }
    }
}
