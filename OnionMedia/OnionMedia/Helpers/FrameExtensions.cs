using Microsoft.UI.Xaml.Controls;

namespace OnionMedia.Helpers
{
    public interface IPageWithViewModel
    {
        object ViewModel { get; }
    }

    public static class FrameExtensions
    {
        public static object GetPageViewModel(this Frame frame)
            => frame?.Content is IPageWithViewModel page ? page.ViewModel : null;
    }
}
