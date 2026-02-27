using System.Runtime.InteropServices;

namespace CascManager;

/// <summary>
/// P/Invoke wrappers for CascLib.dll (https://github.com/ladislav-zezula/CascLib).
/// Build the CascLib_dll project (Release x64) and place CascLib.dll in the application directory.
/// </summary>
internal static class CascLibNative
{
    private const string DllName = "CascLib.dll";

    public const uint CASC_LOCALE_ALL = 0xFFFFFFFF;
    public const uint CASC_OPEN_BY_NAME = 0;
    public const uint CASC_OPEN_BY_EKEY = 0x02;  // pvFileName = pointer to 16-byte encoded key
    public const uint CASC_OVERCOME_ENCRYPTED = 0x20; // missing key -> zeros, so read can succeed
    public const uint FILE_BEGIN = 0;
    public const int MAX_PATH = 260;

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascOpenStorage(
        [MarshalAs(UnmanagedType.LPTStr)] string szParams,
        uint dwLocaleMask,
        out IntPtr phStorage);

    /// <summary>ANSI version — use when Unicode open fails (e.g. if CascLib.dll was built without _UNICODE).</summary>
    [DllImport(DllName, EntryPoint = "CascOpenStorage", CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Ansi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascOpenStorageAnsi(
        [MarshalAs(UnmanagedType.LPStr)] string szParams,
        uint dwLocaleMask,
        out IntPtr phStorage);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascCloseStorage(IntPtr hStorage);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Ansi)]
    public static extern IntPtr CascFindFirstFile(
        IntPtr hStorage,
        [MarshalAs(UnmanagedType.LPStr)] string? szMask,
        out CASC_FIND_DATA pFindData,
        [MarshalAs(UnmanagedType.LPTStr)] string? szListFile);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascFindNextFile(IntPtr hFind, out CASC_FIND_DATA pFindData);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascFindClose(IntPtr hFind);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascOpenFile(
        IntPtr hStorage,
        IntPtr pvFileName,
        uint dwLocaleFlags,
        uint dwOpenFlags,
        out IntPtr phFile);

    /// <summary>Open file by path name (ANSI).</summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Ansi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascOpenFile(
        IntPtr hStorage,
        [MarshalAs(UnmanagedType.LPStr)] string pvFileName,
        uint dwLocaleFlags,
        uint dwOpenFlags,
        out IntPtr phFile);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascGetFileSize64(IntPtr hFile, out ulong PtrFileSize);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascSetFilePointer64(IntPtr hFile, long DistanceToMove, out ulong PtrNewPos, uint dwMoveMethod);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascReadFile(
        IntPtr hFile,
        IntPtr lpBuffer,
        uint dwToRead,
        out uint pdwRead);

    [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool CascCloseFile(IntPtr hFile);

    [DllImport("kernel32.dll")]
    public static extern uint GetLastError();

    public static IntPtr StringToUtf8Ptr(string? s)
    {
        if (string.IsNullOrEmpty(s)) return IntPtr.Zero;
        var bytes = System.Text.Encoding.UTF8.GetBytes(s + "\0");
        var ptr = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, ptr, bytes.Length);
        return ptr;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct CASC_FIND_DATA
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MAX_PATH)]
        public string szFileName;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] CKey;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] EKey;

        public ulong TagBitMask;
        public ulong FileSize;
        public IntPtr szPlainName;
        public uint dwFileDataId;
        public uint dwLocaleFlags;
        public uint dwContentFlags;
        public uint dwSpanCount;
        public uint bFileAvailable;
        public int NameType;
    }
}
