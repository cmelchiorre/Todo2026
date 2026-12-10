using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Todo2026.Core.Links;

namespace Todo2026.App.Services;

// The coloured icons of the ITEM PAGE Links rows: the Windows shell icon of the file's extension (the one Explorer shows for the
// associated application), the yellow shell folder icon, and a coloured globe for a web address. The shell is asked by extension
// only (SHGFI_USEFILEATTRIBUTES), so the disk is never touched and a dead share cannot stall the layout (T-5-41). Any other kind
// (mail, email, note, unknown) returns null and keeps its outline icon. Icons are cached by extension; null when the shell fails.
public static class LinkIcons
{
    private const uint ShgfiIcon = 0x100;
    private const uint ShgfiSmallIcon = 0x1;
    private const uint ShgfiUseFileAttributes = 0x10;
    private const uint FileAttributeDirectory = 0x10;
    private const uint FileAttributeNormal = 0x80;

    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static ImageSource? globe;

    public static ImageSource? Of(string target)
    {
        try
        {
            switch (LinkKinds.Of(target))
            {
                case LinkKind.WebPage:
                    return globe ??= BuildGlobe();
                case LinkKind.Folder:
                    return Shell("folder", FileAttributeDirectory);
                case LinkKind.File:
                    var extension = System.IO.Path.GetExtension(TargetClassifier.Classify(target).Path);
                    return string.IsNullOrEmpty(extension) ? null : Shell(extension, FileAttributeNormal);
                default:
                    return null;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or InvalidOperationException)
        {
            return null;
        }
    }

    private static ImageSource? Shell(string name, uint attributes)
    {
        lock (Cache)
        {
            var key = attributes + name;
            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var info = new ShFileInfo();
            var result = SHGetFileInfo(name, attributes, ref info, (uint)Marshal.SizeOf<ShFileInfo>(),
                ShgfiIcon | ShgfiSmallIcon | ShgfiUseFileAttributes);
            ImageSource? image = null;
            if (result != IntPtr.Zero && info.hIcon != IntPtr.Zero)
            {
                try
                {
                    var source = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    source.Freeze();
                    image = source;
                }
                finally
                {
                    DestroyIcon(info.hIcon);
                }
            }

            Cache[key] = image;
            return image;
        }
    }

    // A blue globe with green land masses and lighter meridians, drawn in a 16 x 16 box.
    private static DrawingImage BuildGlobe()
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brush("#1E88E5"), new Pen(Brush("#0D47A1"), 0.8),
            new EllipseGeometry(new Point(8, 8), 7, 7)));
        group.Children.Add(new GeometryDrawing(Brush("#43A047"), null,
            Geometry.Parse("M4.2 4.6 C5.6 3.4 7.2 3.6 7.6 4.8 C7.9 5.9 6.6 6.4 6.8 7.6 C6.9 8.6 5.4 9 4.6 8.2 C3.6 7.2 3.4 5.6 4.2 4.6 Z")));
        group.Children.Add(new GeometryDrawing(Brush("#43A047"), null,
            Geometry.Parse("M9.4 8.6 C10.8 8.2 12.6 8.8 12.2 10.4 C11.8 11.8 10.4 12.8 9.6 12.2 C8.6 11.4 8.6 9.0 9.4 8.6 Z")));
        group.Children.Add(new GeometryDrawing(Brush("#80FFFFFF"), null,
            Geometry.Parse("M10.4 3.4 C11.4 3.6 12.4 4.4 12.8 5.4 C12.2 5.4 11.4 5.0 10.9 4.4 Z")));
        group.Children.Add(new GeometryDrawing(null, new Pen(Brush("#0D47A1"), 0.8),
            new EllipseGeometry(new Point(8, 8), 7, 7)));
        group.Freeze();
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static SolidColorBrush Brush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromInvariantString(color)!;
        brush.Freeze();
        return brush;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileInfo
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = false)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr SHGetFileInfo(string path, uint fileAttributes, ref ShFileInfo info, uint size, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}
