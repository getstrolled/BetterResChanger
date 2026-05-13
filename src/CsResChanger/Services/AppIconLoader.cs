using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BetterResChanger.Services;

/// <summary>Loads the largest frame from the multi-size embedded ICO (shell/taskbar friendly).</summary>
public static class AppIconLoader
{
    private static readonly Uri PngPack = new("pack://application:,,,/Assets/AppIcon.png", UriKind.Absolute);

    public static ImageSource LoadBestImage()
    {
        try
        {
            var info = Application.GetResourceStream(
                new Uri("pack://application:,,,/Assets/AppIcon.ico", UriKind.Absolute));
            using (info.Stream)
            {
                var decoder = BitmapDecoder.Create(
                    info.Stream,
                    BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                var best = decoder.Frames.OrderByDescending(f => f.PixelWidth * f.PixelHeight).First();
                best.Freeze();
                return best;
            }
        }
        catch
        {
            // fall through
        }

        try
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.UriSource = PngPack;
            img.DecodePixelWidth = 256;
            img.DecodePixelHeight = 256;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch
        {
            var dg = new DrawingGroup();
            dg.Children.Add(
                new GeometryDrawing(
                    new SolidColorBrush(Color.FromRgb(0x74, 0x9F, 0xCF)),
                    null,
                    Geometry.Parse("M2,3 h12 v10 h-12 z M4,5 h8 v6 h-8 z")));
            return new DrawingImage(dg);
        }
    }
}
