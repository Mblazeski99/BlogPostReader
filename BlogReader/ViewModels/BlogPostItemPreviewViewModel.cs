using BlogReader.DataModels;
using BlogReader.DataModels.Enums;
using BlogReader.Stores;
using Serilog;
using System;
using System.IO;

namespace BlogReader.ViewModels
{
    public class BlogPostItemPreviewViewModel : BaseViewModel
    {
        private readonly NotificationsStore _notificationsStore;

        private BlogPostItem _blogPostItem;
        private string _htmlContent = string.Empty;

        public BlogPostItem BlogPostItem
        {
            get { return _blogPostItem; }
            set 
            { 
                _blogPostItem = value;
                OnPropertyChanged(nameof(BlogPostItem));
            }
        }

        public string HtmlContent
        {
            get { return _htmlContent; }
            set 
            {
                _htmlContent = value;
                OnPropertyChanged(nameof(HtmlContent));
            }
        }

        public BlogPostItemPreviewViewModel() { }

        public BlogPostItemPreviewViewModel(BlogPostItem blogPostItem,
            NotificationsStore notificationsStore)
        {
            _notificationsStore = notificationsStore;
            RenderBlogPostItem(blogPostItem);
        }

        public void RenderBlogPostItem(BlogPostItem blogPostItem) 
        {
            try
            {
                BlogPostItem = blogPostItem;

                string html = string.Empty;

                string DisableScriptError = @"<script> 
                                                function noError() { return true; }
                                                window.onerror = noError;
                                              </script>";

                string head = $@"<head>
                                     {DisableScriptError}
                                     <meta charset = ""UTF-8"">
                                 </head>";

                string backgroundColor = AppData.PrimaryBackgroundColorBrush.ToString().Replace("#FF", "#");
                string secondaryBackgroundColor = AppData.SecondaryBackgroundColorBrush.ToString().Replace("#FF", "#");
                string fontColor = AppData.PrimaryFontColorBrush.ToString().Replace("#FF", "#");
                string primaryBtnColor = AppData.PrimaryButtonColorBrush.ToString().Replace("#FF", "#");
                string infoColor = AppData.InformationColorBrush.ToString().Replace("#FF", "#");
                string accentColor = AppData.PrimaryAccentBtnColorBrush.ToString().Replace("#FF", "#");
                string backgroundHighlightColor = AppData.BackgroundHighlightColorBrush.ToString().Replace("#FF", "#");
                string codeBackgroundColor = AppData.CodeBackgroundColorBrush.ToString().Replace("#FF", "#");
                string textMutedColor = AppData.TextMutedBrush.ToString().Replace("#FF", "#");
                string accentSoftColor = AppData.AccentSoftBrush.ToString().Replace("#FF", "#");
                string secondaryDateFormatString = AppData.SecondaryDateFormatString;

                string codeStylesCssFilePath = AppDomain.CurrentDomain.BaseDirectory + @"Assets\Css\preview-blog.css";
                string codeStylesCss = File.Exists(codeStylesCssFilePath) ? File.ReadAllText(codeStylesCssFilePath) : string.Empty;

                codeStylesCss = codeStylesCss.Replace(nameof(backgroundHighlightColor), backgroundHighlightColor)
                                                .Replace(nameof(codeBackgroundColor), codeBackgroundColor)
                                                .Replace(nameof(secondaryBackgroundColor), secondaryBackgroundColor)
                                                .Replace(nameof(accentSoftColor), accentSoftColor)
                                                .Replace(nameof(textMutedColor), textMutedColor)
                                                .Replace(nameof(primaryBtnColor), primaryBtnColor)
                                                .Replace(nameof(accentColor), accentColor)
                                                .Replace(nameof(backgroundColor), backgroundColor)
                                                .Replace(nameof(fontColor), fontColor)
                                                .Replace(nameof(infoColor), infoColor);

                string css = @"<style>" + codeStylesCss + @"</style>";

                string titleHtml = $@"<h1 class=""blog-post-title"">{_blogPostItem.Title}</h1>";

                string postInfoHtml = string.IsNullOrEmpty(_blogPostItem.Author)
                    ? "<h4>"
                    : $@"<h4 class=""blog-post-info"">
                            by: <span class=""blog-post-author"">{_blogPostItem.Author} </span> 
                            <span class=""blog-post-info-separator"">|</span>";

                postInfoHtml += $"<span>{_blogPostItem.Date.Value.ToString(secondaryDateFormatString)}</span> </h4>";

                string mainContent = $@"<body>
                                            {titleHtml}
                                            {postInfoHtml}
                                            {_blogPostItem.Content}
                                        </body>";

                html = head + css + mainContent;
                HtmlContent = html;
            }
            catch (Exception ex)
            {
                var error = new Notification(MessageType.Error, "Failed to load blog post", ex.ToString());
                _notificationsStore.AddNotification(error);
                Log.Error(ex, "Failed to load blog post!");
            }
        }
    }
}