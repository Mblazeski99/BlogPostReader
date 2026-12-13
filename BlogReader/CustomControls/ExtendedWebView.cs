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
        private bool _isDisposed;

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
                if (webView == null || webView._isDisposed)
                {
                    return;
                }

                string htmlContent = e.NewValue?.ToString() != null ? e.NewValue?.ToString() : "";

                await webView.EnsureCoreWebView2Async(webView._environment);
                if (webView._isDisposed)
                {
                    return;
                }

                webView.NavigateToString(htmlContent);
            }
            catch (Exception ex) 
            {
                Log.Error(ex, "Failed OnHTMLContentPropertyChanged!");
            }
        }

        public ExtendedWebView() : base()
        {
            Unloaded += OnUnloaded;
            EnsureCreated();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Unloaded -= OnUnloaded;
            Dispatcher.BeginInvoke(new Action(DisposeWebView));
        }

        private void DisposeWebView()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            try
            {
                Dispose();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to dispose ExtendedWebView");
            }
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
                if (_isDisposed)
                {
                    return;
                }

                await EnsureCoreWebView2Async(this._environment);
                if (_isDisposed)
                {
                    return;
                }

                NavigateToString(HTMLContent);
            }
            catch (Exception ex) 
            {
                Log.Error(ex, "Failed WebView creation!");
            }
        }
    }
}
