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

        public ObservableCollection<HiddenAuthor> HiddenAuthors => _hiddenAuthors;
        public bool HasHiddenAuthors => _hiddenAuthors.Any();
        public BaseCommand UnhideAuthorCommand { get; }

        public SettingsViewModel(BlogPostItemsStore blogPostItemsStore, NotificationsStore notificationsStore)
        {
            _blogPostItemsStore = blogPostItemsStore;
            UnhideAuthorCommand = new UnhideAuthorCommand(this, blogPostItemsStore, notificationsStore);
            LoadHiddenAuthors();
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
    }
}
