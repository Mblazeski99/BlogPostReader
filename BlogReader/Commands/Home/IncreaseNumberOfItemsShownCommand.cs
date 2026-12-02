using BlogReader.ViewModels;

namespace BlogReader.Commands.Home
{
    public class IncreaseNumberOfItemsShownCommand : BaseCommand
    {
        private readonly HomeViewModel _viewModel;

        public IncreaseNumberOfItemsShownCommand(HomeViewModel viewModel)
        {
            _viewModel = viewModel;
        }

        public override void Execute(object parameter)
        {
            if (_viewModel.ShownBlogPostItems.Count >= _viewModel.AllBlogPostItems.Count)
                return;

            _viewModel.NumberOfItemsShown += 20;
        }
    }
}
