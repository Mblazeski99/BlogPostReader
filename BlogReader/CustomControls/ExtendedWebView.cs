using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Serilog;
using System;
using System.Drawing;
using System.Windows;

namespace BlogReader.CustomControls
{
    public class ExtendedWebView : WebView2
    {
        private CoreWebView2Environment _environment;
        private CoreWebView2EnvironmentOptions _environmentOptions;

        public string BackgroundColor
        {
            get { return (string)GetValue(BackgroundColorProperty); }
            set { SetValue(BackgroundColorProperty, value); }
        }

        public static readonly DependencyProperty BackgroundColorProperty =
            DependencyProperty.Register(nameof(BackgroundColor),
                typeof(string),
                typeof(ExtendedWebView),
                new PropertyMetadata(default(ExtendedWebView), OnBackgroundColorPropertyChanged));

        private async static void OnBackgroundColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var webView = d as ExtendedWebView;
            string color = e.NewValue?.ToString();

            webView.DefaultBackgroundColor = ColorTranslator.FromHtml(color);
        }

        public string HTMLContent
        {
            get 
            {
                string value = string.Empty;

                if (string.IsNullOrEmpty((string)GetValue(HTMLContentProperty)) == false)
                {
                    value = (string)GetValue(HTMLContentProperty);
                }

                return value;
            }
            set
            {
                SetValue(HTMLContentProperty, value);
            }
        }

        public static readonly DependencyProperty HTMLContentProperty =
            DependencyProperty.Register(nameof(HTMLContent), 
                typeof(string), 
                typeof(ExtendedWebView), 
                new PropertyMetadata(default(ExtendedWebView), OnHTMLContentPropertyChanged));

        private async static void OnHTMLContentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            try
            {
                var webView = d as ExtendedWebView;
                string htmlContent = e.NewValue?.ToString() != null ? e.NewValue?.ToString() : "";

                await webView.EnsureCoreWebView2Async(webView._environment);
                webView.NavigateToString(htmlContent);
            }
            catch (Exception ex) 
            {
                Log.Error(ex, "Failed OnHTMLContentPropertyChanged!");
            }
        }

        public ExtendedWebView() : base()
        {
            EnsureCreated();
        }

        private async void EnsureCreated()
        {
            try
            {
                this._environmentOptions = new CoreWebView2EnvironmentOptions()
                {
                    ScrollBarStyle = CoreWebView2ScrollbarStyle.FluentOverlay
                };

                this._environment = await CoreWebView2Environment.CreateAsync(options: _environmentOptions);

                await EnsureCoreWebView2Async(this._environment);
                NavigateToString(HTMLContent);
            }
            catch (Exception ex) 
            {
                Log.Error(ex, "Failed WebView creation!");
            }
        }
    }
}
