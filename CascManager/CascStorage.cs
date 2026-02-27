using System.Runtime.InteropServices;
using System.Text;

namespace CascManager;

/// <summary>
/// Managed wrapper around an open CASC storage. Use <see cref="Open"/> to open a game folder (e.g. Diablo II Resurrected).
/// </summary>
public sealed class CascStorage : IDisposable
{
    private IntPtr _hStorage;
    private bool _disposed;

    private CascStorage(IntPtr hStorage)
    {
        _hStorage = hStorage;
    }

    public bool IsOpen => _hStorage != IntPtr.Zero && !_disposed;

    /// <summary>
    /// Opens a local CASC storage. For D2R, pass the game root folder or the Data folder (the one containing .build.info).
    /// Tries Unicode and ANSI path, with and without Data subfolder, and with current-directory set to the storage folder.
    /// </summary>
    public static CascStorage? Open(string storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
            return null;

        storagePath = Path.GetFullPath(storagePath);
        if (storagePath.Length > 3) // not "C:\"
            storagePath = storagePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!Directory.Exists(storagePath))
            return null;

        string dataPath = Path.Combine(storagePath, "Data");
        string[] pathsToTry = Directory.Exists(dataPath)
            ? [storagePath, dataPath]
            : [storagePath];

        string? savedCwd = null;
        try
        {
            foreach (string path in pathsToTry)
            {
                savedCwd = Directory.GetCurrentDirectory();
                try { Directory.SetCurrentDirectory(path); } catch { }

                if (TryOpen(path, out IntPtr hStorage))
                    return new CascStorage(hStorage);
                // Try opening "." so CascLib resolves relative to current directory
                if (TryOpen(".", out hStorage))
                    return new CascStorage(hStorage);
            }
        }
        finally
        {
            if (savedCwd != null)
            {
                try { Directory.SetCurrentDirectory(savedCwd); } catch { /* ignore */ }
            }
        }

        return null;
    }

    /// <summary>Opens storage and returns the last Win32 error if opening fails (for diagnostics).</summary>
    public static (CascStorage? storage, uint lastError) OpenWithDiagnostics(string storagePath)
    {
        uint lastError = 0;
        if (string.IsNullOrWhiteSpace(storagePath))
            return (null, 0);

        storagePath = Path.GetFullPath(storagePath);
        if (storagePath.Length > 3)
            storagePath = storagePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!Directory.Exists(storagePath))
            return (null, 0);

        string dataPath = Path.Combine(storagePath, "Data");
        string[] pathsToTry = Directory.Exists(dataPath) ? [storagePath, dataPath] : [storagePath];

        string? savedCwd = null;
        try
        {
            foreach (string path in pathsToTry)
            {
                savedCwd = Directory.GetCurrentDirectory();
                try { Directory.SetCurrentDirectory(path); } catch { }
                if (TryOpen(path, out IntPtr hStorage))
                    return (new CascStorage(hStorage), 0);
                lastError = CascLibNative.GetLastError();
            }
        }
        finally
        {
            if (savedCwd != null) try { Directory.SetCurrentDirectory(savedCwd); } catch { }
        }
        return (null, lastError);
    }

    private static bool TryOpen(string path, out IntPtr hStorage)
    {
        hStorage = IntPtr.Zero;
        if (CascLibNative.CascOpenStorage(path, CascLibNative.CASC_LOCALE_ALL, out hStorage))
            return true;
        try
        {
            if (CascLibNative.CascOpenStorageAnsi(path, CascLibNative.CASC_LOCALE_ALL, out hStorage))
                return true;
        }
        catch (EntryPointNotFoundException) { /* DLL has no ANSI export */ }

        // Some builds expect a trailing backslash
        string pathWithSlash = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (pathWithSlash != path && CascLibNative.CascOpenStorage(pathWithSlash, CascLibNative.CASC_LOCALE_ALL, out hStorage))
            return true;
        try
        {
            if (pathWithSlash != path && CascLibNative.CascOpenStorageAnsi(pathWithSlash, CascLibNative.CASC_LOCALE_ALL, out hStorage))
                return true;
        }
        catch (EntryPointNotFoundException) { }
        return false;
    }

    /// <summary>
    /// Enumerates all files in the storage, optionally filtered by mask (e.g. "*.dds" or "data\\*").
    /// </summary>
    public IEnumerable<CascFileEntry> EnumerateFiles(string? mask = null, string? listFile = null)
    {
        if (!IsOpen)
            yield break;

        var findData = new CascLibNative.CASC_FIND_DATA();
        IntPtr hFind = CascLibNative.CascFindFirstFile(_hStorage, mask, out findData, listFile);

        if (hFind == IntPtr.Zero || hFind == new IntPtr(-1))
            yield break;

        try
        {
            do
            {
                byte[]? eKey = null;
                if (findData.EKey != null && findData.EKey.Length >= 16)
                {
                    eKey = new byte[16];
                    Array.Copy(findData.EKey, 0, eKey, 0, 16);
                }
                yield return new CascFileEntry(
                    findData.szFileName ?? "",
                    findData.FileSize,
                    (findData.bFileAvailable & 1) != 0,
                    eKey);

                findData = new CascLibNative.CASC_FIND_DATA();
            }
            while (CascLibNative.CascFindNextFile(hFind, out findData));
        }
        finally
        {
            CascLibNative.CascFindClose(hFind);
        }
    }

    /// <summary>
    /// Reads the entire file content into a byte array. Returns null if the file cannot be opened or read.
    /// </summary>
    public byte[]? ReadFile(string fileName)
    {
        if (!IsOpen)
            return null;

        if (!CascLibNative.CascOpenFile(_hStorage, fileName, 0, CascLibNative.CASC_OPEN_BY_NAME, out IntPtr hFile))
            return null;

        try
        {
            if (!CascLibNative.CascGetFileSize64(hFile, out ulong size64))
                return null;

            if (size64 > int.MaxValue)
                return null;

            int size = (int)size64;
            var buffer = new byte[size];
            var ptr = Marshal.AllocHGlobal(size);
            try
            {
                uint totalRead = 0;
                while (totalRead < size)
                {
                    if (!CascLibNative.CascReadFile(hFile, ptr + (int)totalRead, (uint)(size - totalRead), out uint read))
                        break;
                    if (read == 0) break;
                    totalRead += read;
                }
                Marshal.Copy(ptr, buffer, 0, (int)totalRead);
                if (totalRead < size)
                    Array.Resize(ref buffer, (int)totalRead);
                return buffer;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
        finally
        {
            CascLibNative.CascCloseFile(hFile);
        }
    }

    /// <summary>
    /// Extracts a file from the storage to the given destination path.
    /// knownSizeFromEnumeration: when CascGetFileSize64 fails, use this size from CASC_FIND_DATA if provided.
    /// eKeyFromEnumeration: when open by name fails, try opening by encoded key (16 bytes) if provided.
    /// </summary>
    public (bool success, string? errorMessage) ExtractFile(string fileName, string destinationPath, ulong? knownSizeFromEnumeration = null, byte[]? eKeyFromEnumeration = null)
    {
        if (!IsOpen)
            return (false, "Storage not open.");

        destinationPath = SanitizeDestinationPath(destinationPath);

        var pathsToTry = new List<string> { fileName, fileName.Replace('\\', '/'), fileName.Replace('/', '\\') };
        if (!fileName.StartsWith("data/", StringComparison.OrdinalIgnoreCase) && !fileName.StartsWith("data\\", StringComparison.OrdinalIgnoreCase))
        {
            pathsToTry.Add("data/" + fileName.Replace('\\', '/'));
            pathsToTry.Add("data\\" + fileName.Replace('/', '\\'));
        }
        uint[] openFlagsToTry = [CascLibNative.CASC_OPEN_BY_NAME, CascLibNative.CASC_OPEN_BY_NAME | CascLibNative.CASC_OVERCOME_ENCRYPTED];

        string dir = Path.GetDirectoryName(destinationPath) ?? "";
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        const int bufSize = 0x10000;
        var buffer = Marshal.AllocHGlobal(bufSize);
        try
        {
            foreach (string path in pathsToTry)
            {
                foreach (uint openFlags in openFlagsToTry)
                {
                    if (!CascLibNative.CascOpenFile(_hStorage, path, 0, openFlags, out IntPtr hFile))
                        continue;
                    try
                    {
                        CascLibNative.CascSetFilePointer64(hFile, 0, out _, CascLibNative.FILE_BEGIN);

                        bool haveSize = CascLibNative.CascGetFileSize64(hFile, out ulong size64);
                        if (!haveSize && knownSizeFromEnumeration.HasValue && knownSizeFromEnumeration.Value > 0)
                            size64 = knownSizeFromEnumeration.Value;
                        else if (!haveSize)
                            size64 = 0;

                        using var fs = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
                        ulong totalWritten = 0;

                        if (size64 > 0)
                        {
                            ulong remaining = size64;
                            while (remaining > 0)
                            {
                                uint toRead = (uint)Math.Min(remaining, bufSize);
                                if (!CascLibNative.CascReadFile(hFile, buffer, toRead, out uint read) || read == 0)
                                    break;
                                var bytes = new byte[read];
                                Marshal.Copy(buffer, bytes, 0, (int)read);
                                fs.Write(bytes, 0, (int)read);
                                remaining -= read;
                                totalWritten += read;
                            }
                            if (totalWritten > 0)
                                return (totalWritten == size64, totalWritten == size64 ? null : $"Partial read: {totalWritten} of {size64} bytes (encrypted blocks may be zeros).");
                        }
                        else
                        {
                            while (true)
                            {
                                if (!CascLibNative.CascReadFile(hFile, buffer, bufSize, out uint read) || read == 0)
                                    break;
                                var bytes = new byte[read];
                                Marshal.Copy(buffer, bytes, 0, (int)read);
                                fs.Write(bytes, 0, (int)read);
                                totalWritten += read;
                            }
                            if (totalWritten > 0)
                                return (true, null);
                        }
                    }
                    finally
                    {
                        CascLibNative.CascCloseFile(hFile);
                    }
                }
            }

            // Last resort: open by EKey (encoded key) when name-based open fails (e.g. error 2 for some binaries)
            if (eKeyFromEnumeration != null && eKeyFromEnumeration.Length >= 16)
            {
                IntPtr ekeyPtr = Marshal.AllocHGlobal(16);
                try
                {
                    Marshal.Copy(eKeyFromEnumeration, 0, ekeyPtr, 16);
                    foreach (uint openFlags in new[] { CascLibNative.CASC_OPEN_BY_EKEY, CascLibNative.CASC_OPEN_BY_EKEY | CascLibNative.CASC_OVERCOME_ENCRYPTED })
                    {
                        if (!CascLibNative.CascOpenFile(_hStorage, ekeyPtr, 0, openFlags, out IntPtr hFile))
                            continue;
                        try
                        {
                            CascLibNative.CascSetFilePointer64(hFile, 0, out _, CascLibNative.FILE_BEGIN);
                            ulong size64 = knownSizeFromEnumeration ?? 0;
                            if (size64 == 0)
                                CascLibNative.CascGetFileSize64(hFile, out size64);

                            using var fs = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
                            ulong totalWritten = 0;
                            if (size64 > 0)
                            {
                                ulong remaining = size64;
                                while (remaining > 0)
                                {
                                    uint toRead = (uint)Math.Min(remaining, bufSize);
                                    if (!CascLibNative.CascReadFile(hFile, buffer, toRead, out uint read) || read == 0)
                                        break;
                                    var bytes = new byte[read];
                                    Marshal.Copy(buffer, bytes, 0, (int)read);
                                    fs.Write(bytes, 0, (int)read);
                                    remaining -= read;
                                    totalWritten += read;
                                }
                                if (totalWritten > 0)
                                    return (totalWritten == size64, totalWritten == size64 ? null : $"Partial read: {totalWritten} of {size64} bytes.");
                            }
                            else
                            {
                                while (true)
                                {
                                    if (!CascLibNative.CascReadFile(hFile, buffer, bufSize, out uint read) || read == 0)
                                        break;
                                    var bytes = new byte[read];
                                    Marshal.Copy(buffer, bytes, 0, (int)read);
                                    fs.Write(bytes, 0, (int)read);
                                    totalWritten += read;
                                }
                                if (totalWritten > 0)
                                    return (true, null);
                            }
                        }
                        finally
                        {
                            CascLibNative.CascCloseFile(hFile);
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(ekeyPtr);
                }
            }

            uint err = CascLibNative.GetLastError();
            return (false, $"Could not read file data (error {err}). Tried open by name, CASC_OVERCOME_ENCRYPTED, and by EKey.");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static readonly HashSet<string> WindowsReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    private static string SanitizeDestinationPath(string destinationPath)
    {
        string name = Path.GetFileName(destinationPath);
        if (string.IsNullOrEmpty(name)) return destinationPath;
        string nameNoExt = Path.GetFileNameWithoutExtension(name);
        if (string.IsNullOrEmpty(nameNoExt) || WindowsReservedNames.Contains(nameNoExt))
            return Path.Combine(Path.GetDirectoryName(destinationPath) ?? "", "_" + name);
        return destinationPath;
    }

    public void Dispose()
    {
        if (_disposed) return;
        if (_hStorage != IntPtr.Zero)
        {
            CascLibNative.CascCloseStorage(_hStorage);
            _hStorage = IntPtr.Zero;
        }
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

public readonly record struct CascFileEntry(string FileName, ulong FileSize, bool Available, byte[]? EKey);
