using BlogReader.Commands;
using BlogReader.DataModels;
using System;
using System.Diagnostics;

namespace BlogReader.Commands.Home
{
    public class OpenBlogPostItemLinkCommand : BaseCommand
    {
        public override bool CanExecute(object parameter)
        {
            return parameter is BlogPostItem item && string.IsNullOrWhiteSpace(item.Link) == false;
        }

        public override void Execute(object parameter)
        {
            try
            {
                if (parameter is not BlogPostItem item || string.IsNullOrWhiteSpace(item.Link))
                    return;

                Process.Start(new ProcessStartInfo()
                {
                    FileName = item.Link,
                    UseShellExecute = true
                });

                base.Execute(parameter);
            }
            catch (Exception ex) { }
        }
    }
}
