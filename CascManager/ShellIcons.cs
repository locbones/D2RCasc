using System.Runtime.InteropServices;

namespace CascManager;

/// <summary>
/// Gets system folder and file icons for use in TreeView ImageList.
/// </summary>
internal static class ShellIcons
{
    private const int SHGFI_ICON = 0x100;
    private const int SHGFI_SMALLICON = 0x1;
    private const int SHGFI_USEFILEATTRIBUTES = 0x10;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static ImageList CreateTreeImageList()
    {
        const int size = 16;
        var list = new ImageList
        {
            ImageSize = new Size(size, size),
            ColorDepth = ColorDepth.Depth32Bit
        };

        var info = new SHFILEINFO();
        string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + Path.DirectorySeparatorChar;
        SHGetFileInfo(folderPath, 0, ref info, (uint)Marshal.SizeOf(info), SHGFI_ICON | SHGFI_SMALLICON);
        if (info.hIcon != IntPtr.Zero)
        {
            try
            {
                using var icon = Icon.FromHandle(info.hIcon);
                list.Images.Add(icon.ToBitmap());
            }
            finally { DestroyIcon(info.hIcon); }
        }

        info = new SHFILEINFO();
        SHGetFileInfo("*.txt", 0, ref info, (uint)Marshal.SizeOf(info), SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES);
        if (info.hIcon != IntPtr.Zero)
        {
            try
            {
                using var icon = Icon.FromHandle(info.hIcon);
                list.Images.Add(icon.ToBitmap());
            }
            finally { DestroyIcon(info.hIcon); }
        }
        else
        {
            list.Images.Add(CreateDefaultFileBitmap(size));
        }

        return list;
    }

    private static Bitmap CreateDefaultFileBitmap(int size)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            using var pen = new Pen(Color.Gray, 1);
            g.DrawRectangle(pen, 2, 2, size - 5, size - 5);
        }
        return bmp;
    }
}
