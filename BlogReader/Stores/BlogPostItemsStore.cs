using BlogReader.Data;
using BlogReader.DataModels;
using BlogReader.Helpers;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Windows.Media.Imaging;
using System.Xml;

namespace BlogReader.Stores
{
    public class BlogPostItemsStore : BaseStore
    {
        private readonly BlogReaderDb _database;
        private readonly string _blogPostItemSourceUploadsFolderPath;

        private readonly ObservableCollection<BlogPostItemSource> _blogPostItemSources = new ObservableCollection<BlogPostItemSource>();
        private readonly ObservableCollection<BlogPostItem> _blogPostItems = new ObservableCollection<BlogPostItem>();
        private readonly ObservableCollection<RssContentModel> _rssContentModels = new ObservableCollection<RssContentModel>();
        private readonly ObservableCollection<HiddenAuthor> _hiddenAuthors = new ObservableCollection<HiddenAuthor>();
        private readonly ObservableCollection<FavoriteAuthor> _favoriteAuthors = new ObservableCollection<FavoriteAuthor>();

        public event EventHandler BlogPostItemSourcesChanged;
        public event EventHandler BlogPostItemsChanged;
        public event EventHandler RssContentModelsChanged;
        public event EventHandler HiddenAuthorsChanged;
        public event EventHandler FavoriteAuthorsChanged;
        public event EventHandler OnException;

        public BlogPostItemsStore(BlogReaderDb database) : base()
        {
            _database = database;
            _blogPostItemSourceUploadsFolderPath = database.SourceUploadsFolderPath;

            try
            {
                foreach (var blogPostItem in _database.GetAllBlogPostItems())
                {
                    _blogPostItems.Add(blogPostItem);
                }

                foreach (var source in _database.GetAllBlogPostItemSources())
                {
                    _blogPostItemSources.Add(source);
                }

                foreach (var model in _database.GetAllRssContentModels())
                {
                    _rssContentModels.Add(model);
                }

                foreach (var hiddenAuthor in _database.GetAllHiddenAuthors())
                {
                    hiddenAuthor.SourceName = GetSourceName(hiddenAuthor.SourceId);
                    _hiddenAuthors.Add(hiddenAuthor);
                }

                foreach (var favoriteAuthor in _database.GetAllFavoriteAuthors())
                {
                    favoriteAuthor.SourceName = GetSourceName(favoriteAuthor.SourceId);
                    _favoriteAuthors.Add(favoriteAuthor);
                }

                FetchAllBlogPostSourceData();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "BlogPostItemsStore constructor failed!");
            }
        }

        #region Blog Post Items
        public ObservableCollection<BlogPostItem> GetAllBlogPostItems()
        {
            foreach (var blogPostItem in _blogPostItems)
            {
                var blogPostItemSource = _blogPostItemSources.SingleOrDefault(s => s.Id == blogPostItem.SourceId);
                blogPostItem.SourceName = blogPostItemSource?.SourceName;
            }

            return _blogPostItems.ToObservableCollection();
        }

        public BlogPostItem GetBlogPostItemById(string blogPostItemId)
        {
            return _blogPostItems.SingleOrDefault(b => b.Id == blogPostItemId);
        }

        public void AddOrUpdateBlogPostItem(BlogPostItem blogPostItem)
        {
            var persisted = UpsertBlogPostItemInMemory(blogPostItem);
            _database.UpsertBlogPostItem(persisted);
            BlogPostItemsChanged?.Invoke(_blogPostItems, EventArgs.Empty);
        }

        public void RemoveBlogPostItem(string blogPostItemId)
        {
            var itemToRemove = _blogPostItems.SingleOrDefault(bpi => bpi.Id == blogPostItemId);
            var modified = DateTime.Now;
            itemToRemove.IsDeleted = true;
            itemToRemove.DateModified = modified;
            _database.MarkBlogPostItemDeleted(blogPostItemId, modified);
            BlogPostItemsChanged?.Invoke(_blogPostItems, EventArgs.Empty);
        }

        public void ClearBlogPostItems()
        {
            var modified = DateTime.Now;
            foreach (var blogPostItem in _blogPostItems)
            {
                blogPostItem.IsDeleted = true;
                blogPostItem.DateModified = modified;
            }

            _database.MarkAllBlogPostItemsDeleted(modified);
            BlogPostItemsChanged?.Invoke(_blogPostItems, EventArgs.Empty);
        }
        #endregion

        #region Blog Post Sources
        public BlogPostItemSource GetBlogItemSourceById(string id)
        {
            var selectedSource = _blogPostItemSources.SingleOrDefault(s => s.Id == id);
            LoadSourceImage(selectedSource);
            return selectedSource;
        }

        public ObservableCollection<BlogPostItemSource> GetAllBlogPostItemSources()
        {
            foreach (var sourceItem in _blogPostItemSources)
            {
                LoadSourceImage(sourceItem);
            }

            return _blogPostItemSources.ToObservableCollection();
        }

        public void AddOrUpdateBlogItemSource(BlogPostItemSource itemSource)
        {
            try
            {
                string sourceImagePath = new Uri($@"{_blogPostItemSourceUploadsFolderPath}\{itemSource.ImageName}_{DateTime.Now.Ticks}.png")
                    .ToString()
                    .Replace("file:///", String.Empty)
                    .Replace(@"//", @"/");

                var existingItemSource = _blogPostItemSources.SingleOrDefault(bs => bs.Id == itemSource.Id);
                if (existingItemSource == null)
                {
                    itemSource.DateCreated = DateTime.Now;
                    itemSource.ImagePath = sourceImagePath;

                    _blogPostItemSources.Add(itemSource);
                }
                else
                {
                    File.Delete(existingItemSource.ImagePath);

                    BlogPostItemSource.Copy(itemSource, existingItemSource);
                    existingItemSource.ImagePath = sourceImagePath;
                    existingItemSource.DateModified = DateTime.Now;
                }

                Directory.CreateDirectory(_blogPostItemSourceUploadsFolderPath);

                BitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(itemSource.ImageSource));

                using (var fileStream = new FileStream(sourceImagePath, FileMode.Create, FileAccess.Write))
                {
                    encoder.Save(fileStream);
                    fileStream.Close();
                }

                var persisted = existingItemSource ?? itemSource;
                _database.UpsertBlogPostItemSource(persisted);
                BlogPostItemSourcesChanged?.Invoke(itemSource, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                OnException?.Invoke("Failed to update blog item source!", new ErrorEventArgs(ex));
                Log.Error(ex, "Failed to update blog item source: {sourceId}", itemSource?.Id);
            }
        }

        public void RemoveBlogItemSource(string sourceId)
        {
            var itemSourceToRemove = _blogPostItemSources.SingleOrDefault(bs => bs.Id == sourceId);

            _blogPostItemSources.Remove(itemSourceToRemove);
            BlogPostItemSourcesChanged?.Invoke(itemSourceToRemove, EventArgs.Empty);

            _database.DeleteBlogPostItemSource(sourceId);
            RemoveHiddenAuthorsForSource(sourceId);
            RemoveFavoriteAuthorsForSource(sourceId);
            File.Delete(itemSourceToRemove.ImagePath);
        }
        #endregion

        #region RSS Content Models
        public ObservableCollection<RssContentModel> GetAllRssContentModels()
        {
            return _rssContentModels.ToObservableCollection();
        }

        public void AddOrUpdateRssContentModel(RssContentModel model)
        {
            var existingModel = _rssContentModels.SingleOrDefault(m => m.Id == model.Id);
            if (existingModel == null)
            {
                model.DateCreated = DateTime.Now;
                _rssContentModels.Add(model);
            }
            else
            {
                RssContentModel.Copy(model, existingModel);
                existingModel.DateModified = DateTime.Now;
            }

            var persisted = existingModel ?? model;
            _database.UpsertRssContentModel(persisted);

            RssContentModelsChanged?.Invoke(_rssContentModels, EventArgs.Empty);
            BlogPostItemSourcesChanged?.Invoke(_blogPostItemSources, EventArgs.Empty);
        }

        public void RemoveRssContentModel(string modelId)
        {
            try
            {
                var modelToRemove = _rssContentModels.SingleOrDefault(m => m.Id == modelId);
                var modified = DateTime.Now;

                _rssContentModels.Remove(modelToRemove);

                // Remove the deleted models from sources that used it
                foreach (var source in _blogPostItemSources)
                {
                    if (string.IsNullOrEmpty(source.ContentModelId) == false && source.ContentModelId == modelToRemove.Id)
                    {
                        source.ContentModelId = null;
                        source.DateModified = modified;
                    }
                }

                _database.DeleteRssContentModelAndClearSources(modelId, modified);

                RssContentModelsChanged?.Invoke(modelToRemove, EventArgs.Empty);
                BlogPostItemSourcesChanged?.Invoke(_blogPostItemSources, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                OnException?.Invoke("Failed to remove rss content model!", new ErrorEventArgs(ex));
                Log.Error(ex, "Failed to remove rss content model: {modelId}", modelId);
            }
        }

        public RssContentModel GetRssContentModelById(string id)
        {
            return _rssContentModels.SingleOrDefault(cm => cm.Id == id);
        }
        #endregion

        #region Hidden Authors
        public bool IsAuthorHidden(string sourceId, string author)
        {
            string normalizedName = AuthorName.Normalize(author);
            if (string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(normalizedName))
            {
                return false;
            }

            return _hiddenAuthors.Any(hiddenAuthor =>
                hiddenAuthor.SourceId == sourceId
                && hiddenAuthor.NormalizedName == normalizedName);
        }

        public ObservableCollection<HiddenAuthor> GetAllHiddenAuthors()
        {
            foreach (var hiddenAuthor in _hiddenAuthors)
            {
                hiddenAuthor.SourceName = GetSourceName(hiddenAuthor.SourceId);
            }

            return _hiddenAuthors
                .OrderBy(hiddenAuthor => hiddenAuthor.Name)
                .ThenBy(hiddenAuthor => hiddenAuthor.SourceName)
                .ToObservableCollection();
        }

        public void HideAuthor(string sourceId, string author)
        {
            string name = AuthorName.Collapse(author);
            string normalizedName = AuthorName.Normalize(author);
            if (string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(normalizedName))
            {
                return;
            }

            if (IsAuthorHidden(sourceId, author))
            {
                return;
            }

            var hiddenAuthor = new HiddenAuthor
            {
                SourceId = sourceId,
                Name = name,
                NormalizedName = normalizedName,
                SourceName = GetSourceName(sourceId),
                DateCreated = DateTime.Now
            };

            RemoveFavoriteAuthor(sourceId, author, raiseEvent: false);

            _database.InsertHiddenAuthor(hiddenAuthor);
            _hiddenAuthors.Add(hiddenAuthor);
            HiddenAuthorsChanged?.Invoke(_hiddenAuthors, EventArgs.Empty);
        }

        public void UnhideAuthor(string id)
        {
            var hiddenAuthor = _hiddenAuthors.SingleOrDefault(item => item.Id == id);
            if (hiddenAuthor == null)
            {
                return;
            }

            _database.DeleteHiddenAuthor(id);
            _hiddenAuthors.Remove(hiddenAuthor);
            HiddenAuthorsChanged?.Invoke(hiddenAuthor, EventArgs.Empty);
        }
        #endregion

        #region Favorite Authors
        public bool IsAuthorFavorite(string sourceId, string author)
        {
            string normalizedName = AuthorName.Normalize(author);
            if (string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(normalizedName))
            {
                return false;
            }

            return _favoriteAuthors.Any(favoriteAuthor =>
                favoriteAuthor.SourceId == sourceId
                && favoriteAuthor.NormalizedName == normalizedName);
        }

        public ObservableCollection<FavoriteAuthor> GetAllFavoriteAuthors()
        {
            foreach (var favoriteAuthor in _favoriteAuthors)
            {
                favoriteAuthor.SourceName = GetSourceName(favoriteAuthor.SourceId);
            }

            return _favoriteAuthors
                .OrderBy(favoriteAuthor => favoriteAuthor.Name)
                .ThenBy(favoriteAuthor => favoriteAuthor.SourceName)
                .ToObservableCollection();
        }

        public void ToggleFavoriteAuthor(string sourceId, string author)
        {
            if (IsAuthorFavorite(sourceId, author))
            {
                RemoveFavoriteAuthor(sourceId, author, raiseEvent: true);
                return;
            }

            string name = AuthorName.Collapse(author);
            string normalizedName = AuthorName.Normalize(author);
            if (string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(normalizedName))
            {
                return;
            }

            var favoriteAuthor = new FavoriteAuthor
            {
                SourceId = sourceId,
                Name = name,
                NormalizedName = normalizedName,
                SourceName = GetSourceName(sourceId),
                DateCreated = DateTime.Now
            };

            _database.InsertFavoriteAuthor(favoriteAuthor);
            _favoriteAuthors.Add(favoriteAuthor);
            FavoriteAuthorsChanged?.Invoke(favoriteAuthor, EventArgs.Empty);
        }

        public void UnfavoriteAuthor(string id)
        {
            var favoriteAuthor = _favoriteAuthors.SingleOrDefault(item => item.Id == id);
            if (favoriteAuthor == null)
            {
                return;
            }

            _database.DeleteFavoriteAuthor(id);
            _favoriteAuthors.Remove(favoriteAuthor);
            FavoriteAuthorsChanged?.Invoke(favoriteAuthor, EventArgs.Empty);
        }
        #endregion

        private string GetSourceName(string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId))
            {
                return "Unknown source";
            }

            return _blogPostItemSources.SingleOrDefault(source => source.Id == sourceId)?.SourceName
                ?? "Unknown source";
        }

        private void RemoveHiddenAuthorsForSource(string sourceId)
        {
            var hiddenAuthors = _hiddenAuthors.Where(hiddenAuthor => hiddenAuthor.SourceId == sourceId).ToList();
            if (hiddenAuthors.Count == 0)
            {
                return;
            }

            foreach (var hiddenAuthor in hiddenAuthors)
            {
                _hiddenAuthors.Remove(hiddenAuthor);
            }

            HiddenAuthorsChanged?.Invoke(sourceId, EventArgs.Empty);
        }

        private void RemoveFavoriteAuthor(string sourceId, string author, bool raiseEvent)
        {
            string normalizedName = AuthorName.Normalize(author);
            var favoriteAuthor = _favoriteAuthors.SingleOrDefault(item =>
                item.SourceId == sourceId
                && item.NormalizedName == normalizedName);

            if (favoriteAuthor == null)
            {
                return;
            }

            _database.DeleteFavoriteAuthor(favoriteAuthor.Id);
            _favoriteAuthors.Remove(favoriteAuthor);

            if (raiseEvent)
            {
                FavoriteAuthorsChanged?.Invoke(favoriteAuthor, EventArgs.Empty);
            }
        }

        private void RemoveFavoriteAuthorsForSource(string sourceId)
        {
            var favoriteAuthors = _favoriteAuthors.Where(favoriteAuthor => favoriteAuthor.SourceId == sourceId).ToList();
            if (favoriteAuthors.Count == 0)
            {
                return;
            }

            foreach (var favoriteAuthor in favoriteAuthors)
            {
                _favoriteAuthors.Remove(favoriteAuthor);
            }

            FavoriteAuthorsChanged?.Invoke(sourceId, EventArgs.Empty);
        }

        private void LoadSourceImage(BlogPostItemSource sourceItem)
        {
            try
            {
                if (File.Exists(sourceItem?.ImagePath) == false)
                {
                    return;
                }

                var sourceImage = new BitmapImage();
                sourceImage.BeginInit();
                sourceImage.CacheOption = BitmapCacheOption.OnLoad;
                sourceImage.UriSource = new Uri(sourceItem.ImagePath);
                sourceImage.EndInit();

                sourceItem.ImageSource = sourceImage;
            }
            catch (Exception ex) 
            {
                string msg = $"Failed to load source image for: '{sourceItem.SourceName}'";
                OnException?.Invoke(msg, new ErrorEventArgs(ex));
                Log.Error(ex, msg);
            }
        }

        private BlogPostItem UpsertBlogPostItemInMemory(BlogPostItem blogPostItem)
        {
            var existingBlogPostItem = _blogPostItems.SingleOrDefault(b => b.Id == blogPostItem.Id);
            if (existingBlogPostItem == null)
            {
                blogPostItem.DateCreated = DateTime.Now;
                _blogPostItems.Add(blogPostItem);
                return blogPostItem;
            }

            BlogPostItem.Copy(blogPostItem, existingBlogPostItem);
            existingBlogPostItem.DateModified = DateTime.Now;
            return existingBlogPostItem;
        }

        private void FetchAllBlogPostSourceData()
        {
            foreach (BlogPostItemSource source in _blogPostItemSources.Where(s => s.Active))
            {
                FetchBlogPostSourceData(source);
            }
        }

        private async void FetchBlogPostSourceData(BlogPostItemSource source)
        {
            try
            {
                var client = new HttpClient();

                var response = await client.GetAsync(source.SourceUrl);
                var strResponse = await response.Content.ReadAsStringAsync();

                RssContentModel contentModel = GetRssContentModelById(source.ContentModelId);

                XmlDocument doc = new XmlDocument();
                doc.LoadXml(strResponse);

                var changedItems = new List<BlogPostItem>();
                var blogItems = doc.GetElementsByTagName(contentModel.ItemContainerTag);
                foreach (XmlNode blogItem in blogItems)
                {
                    string title = string.Empty;
                    string summary = string.Empty;
                    string content = string.Empty;
                    DateTime? date = null;
                    string author = string.Empty;
                    string link = string.Empty;
                    string imageLink = string.Empty;

                    foreach (XmlNode childNode in blogItem.ChildNodes)
                    {
                        if (childNode.Name == contentModel.TitleTag)
                        {
                            title = childNode.InnerText;
                        }

                        if (childNode.Name == contentModel.SummaryTag)
                        {
                            summary = childNode.InnerText;
                        }

                        if (childNode.Name == contentModel.ContentTag)
                        {
                            content = childNode.InnerText;
                        }

                        if (childNode.Name == contentModel.DateTag)
                        {
                            bool success = DateTime.TryParse(childNode.InnerText, out var blogPostDate);
                            date = success ? blogPostDate : null;
                        }

                        if (childNode.Name == contentModel.AuthorTag)
                        {
                            author = childNode.InnerText;
                        }

                        if (childNode.Name == contentModel.ItemLinkTag)
                        {
                            if (string.IsNullOrEmpty(childNode.InnerText))
                            {
                                foreach (XmlAttribute attribute in childNode.Attributes)
                                {
                                    if (attribute.Name == "href")
                                    {
                                        link = attribute.InnerText;
                                    }
                                }
                            }
                            else
                            {
                                link = childNode.InnerText;
                            }
                        }

                        if (childNode.Name == contentModel.ItemImageTag)
                        {
                            imageLink = childNode.InnerText;
                        }
                    }

                    var blogPostItem = _blogPostItems.SingleOrDefault(bpi =>
                        bpi.SourceId == source.Id
                        && bpi.Title == title);

                    if (blogPostItem == null) blogPostItem = new BlogPostItem();

                    blogPostItem.Author = author;
                    blogPostItem.Content = content;
                    blogPostItem.Date = date;
                    blogPostItem.ImageLink = imageLink;
                    blogPostItem.Link = link;
                    blogPostItem.Summary = summary;
                    blogPostItem.Title = title;
                    blogPostItem.SourceId = source.Id;

                    var persisted = UpsertBlogPostItemInMemory(blogPostItem);
                    changedItems.Add(persisted);
                    BlogPostItemsChanged?.Invoke(_blogPostItems, EventArgs.Empty);
                }

                _database.UpsertBlogPostItems(changedItems);
            }
            catch (Exception ex)
            {
                string msg = $"Failed to get blogs for: '{source.SourceName}'";
                OnException?.Invoke(msg, new ErrorEventArgs(ex));
                Log.Error(ex, msg);
            }
        }
    }
}
