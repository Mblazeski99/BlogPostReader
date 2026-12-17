using BlogReader.Commands;
using BlogReader.Commands.Home;
using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using BlogReader.Helpers;
using BlogReader.Stores;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace BlogReader.ViewModels
{
    public class HomeViewModel : BaseViewModel
    {
        private readonly BlogPostItemsStore _blogPostItemsStore;
        private readonly NotificationsStore _notificationsStore;
        private readonly ObservableCollection<BlogPostItem> _allBlogPostItems = new ObservableCollection<BlogPostItem>();
        private readonly ObservableCollection<BlogPostItem> _shownBlogPostItems = new ObservableCollection<BlogPostItem>();

        private BlogPostItemPreviewViewModel _selectedBlogPostItemDataContext;
        private bool _isLoading;
        private bool _isExpanded;
        private const int PageSize = 20;
        private int _numberOfItemsShown = PageSize;
        private Visibility _showMoreItemsButtonVisibility = Visibility.Collapsed;

        public bool IsLoading
        {
            get { return _isLoading; }
            set
            {
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
                OnPropertyChanged(nameof(EnableInput));
            }
        }

        public bool IsExpanded
        {
            get { return _isExpanded; }
            set
            {
                _isExpanded = value;
                OnPropertyChanged(nameof(IsExpanded));
            }
        }

        public int NumberOfItemsShown
        {
            get { return _numberOfItemsShown; }
            set
            {
                int capped = value < 0 ? 0 : value;
                if (_allBlogPostItems.Count > 0 && capped > _allBlogPostItems.Count)
                    capped = _allBlogPostItems.Count;

                if (_numberOfItemsShown == capped)
                    return;

                _numberOfItemsShown = capped;
                SetItemsToShow();
                OnPropertyChanged(nameof(NumberOfItemsShown));
            }
        }

        public Visibility ShowMoreItemsButtonVisibility
        {
            get { return _showMoreItemsButtonVisibility; }
            set
            {
                _showMoreItemsButtonVisibility = value;
                OnPropertyChanged(nameof(ShowMoreItemsButtonVisibility));
            }
        }

        public BlogPostItemPreviewViewModel SelectedBlogPostItemDataContext
        {
            get { return _selectedBlogPostItemDataContext; }
            set
            {
                _selectedBlogPostItemDataContext = value;
                OnPropertyChanged(nameof(SelectedBlogPostItemDataContext));
            }
        }

        public bool EnableInput => !IsLoading;

        public ObservableCollection<BlogPostItem> ShownBlogPostItems => _shownBlogPostItems;
        public ObservableCollection<BlogPostItem> AllBlogPostItems => _allBlogPostItems;

        public BaseCommand SelectBlogPostItemCommand { get; }
        public BaseCommand DeSelectBlogPostItemCommand { get; }
        public BaseCommand ToggleIsExpandedCommand { get; }
        public BaseCommand IncreaseNumberOfItemsShownCommand { get; }
        public BaseCommand OpenBlogPostItemLinkCommand { get; }
        public BaseCommand HideAuthorCommand { get; }
        public BaseCommand FavoriteAuthorCommand { get; }

        public HomeViewModel(BlogPostItemsStore blogPostItemsStore, NotificationsStore notificationsStore)
        {
            _blogPostItemsStore = blogPostItemsStore;
            _notificationsStore = notificationsStore;

            SelectBlogPostItemCommand = new SelectBlogPostItemCommand(this);
            DeSelectBlogPostItemCommand = new DeSelectBlogPostItemCommand(this);
            ToggleIsExpandedCommand = new ToggleIsExpandedCommand(this);
            IncreaseNumberOfItemsShownCommand = new IncreaseNumberOfItemsShownCommand(this);
            OpenBlogPostItemLinkCommand = new OpenBlogPostItemLinkCommand();
            HideAuthorCommand = new HideAuthorCommand(_blogPostItemsStore, _notificationsStore);
            FavoriteAuthorCommand = new FavoriteAuthorCommand(_blogPostItemsStore, _notificationsStore);

            SelectedBlogPostItemDataContext = new BlogPostItemPreviewViewModel();

            LoadBlogPostItems();
            _blogPostItemsStore.BlogPostItemsChanged += OnBlogPostItemsChanged;
            _blogPostItemsStore.HiddenAuthorsChanged += OnHiddenAuthorsChanged;
            _blogPostItemsStore.FavoriteAuthorsChanged += OnFavoriteAuthorsChanged;
        }

        public override void Dispose()
        {
            _blogPostItemsStore.BlogPostItemsChanged -= OnBlogPostItemsChanged;
            _blogPostItemsStore.HiddenAuthorsChanged -= OnHiddenAuthorsChanged;
            _blogPostItemsStore.FavoriteAuthorsChanged -= OnFavoriteAuthorsChanged;
            AppData.App.MainWindow.Title = "Blog Reader";
            base.Dispose();
        }

        public void SetItemsToShow(bool rebuild = false)
        {
            int count = _numberOfItemsShown < 0 ? 0 : _numberOfItemsShown;
            if (count > _allBlogPostItems.Count)
                count = _allBlogPostItems.Count;

            bool canAppend = rebuild == false
                && _shownBlogPostItems.Count <= count
                && IsShownPrefix();

            if (canAppend == false)
                _shownBlogPostItems.Clear();

            _shownBlogPostItems.AddRange(
                _allBlogPostItems.Skip(_shownBlogPostItems.Count).Take(count - _shownBlogPostItems.Count));

            ShowMoreItemsButtonVisibility = _shownBlogPostItems.Count == _allBlogPostItems.Count
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private bool IsShownPrefix()
        {
            for (int i = 0; i < _shownBlogPostItems.Count; i++)
            {
                if (ReferenceEquals(_shownBlogPostItems[i], _allBlogPostItems[i]) == false)
                    return false;
            }

            return true;
        }

        private void LoadBlogPostItems()
        {
            IsLoading = true;

            try
            {
                _allBlogPostItems.Clear();
                foreach (BlogPostItem model in _blogPostItemsStore.GetAllBlogPostItems()
                    .Where(item => _blogPostItemsStore.IsAuthorHidden(item.SourceId, item.Author) == false)
                    .OrderByDescending(b => b.Date))
                {
                    var copy = BlogPostItem.CreateNewCopy(model);
                    copy.IsFavoriteAuthor = _blogPostItemsStore.IsAuthorFavorite(model.SourceId, model.Author);
                    _allBlogPostItems.Add(copy);
                }

                SetItemsToShow(rebuild: true);
            }
            catch (Exception ex)
            {
                var error = new Notification(MessageType.Error, "Failed to load blog posts!", ex.ToString());
                _notificationsStore.AddNotification(error);
                Log.Error(ex, "Failed to load blog posts!");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OnBlogPostItemsChanged(object sender, EventArgs args)
        {
            LoadBlogPostItems();
        }

        private void OnHiddenAuthorsChanged(object sender, EventArgs args)
        {
            var selected = SelectedBlogPostItemDataContext?.BlogPostItem;
            if (selected != null && _blogPostItemsStore.IsAuthorHidden(selected.SourceId, selected.Author))
            {
                SelectedBlogPostItemDataContext.BlogPostItem = null;
                AppData.App.MainWindow.Title = "Blog Reader";
            }

            LoadBlogPostItems();
        }

        private void OnFavoriteAuthorsChanged(object sender, EventArgs args)
        {
            LoadBlogPostItems();
        }
    }
}
