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

        public event EventHandler BlogPostItemSourcesChanged;
        public event EventHandler BlogPostItemsChanged;
        public event EventHandler RssContentModelsChanged;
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
