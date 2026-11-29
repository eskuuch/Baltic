using System.IO;

namespace BalticShore.Mobile;

public partial class PhotoViewerPage : ContentPage
{
    public PhotoViewerPage(byte[] photoData, string fileName)
    {
        InitializeComponent();

        Title = fileName;

        PhotoImage.Source = ImageSource.FromStream(
            () => new MemoryStream(photoData));
    }
}