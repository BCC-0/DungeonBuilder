using System;
using System.Runtime.InteropServices;

/// <summary>
/// Opens the file dialog of the computer, so the player can pick an image.
/// The editor and Windows builds are supported. Other platforms return false.
/// </summary>
public static class ImagePicker
{
    /// <summary>
    /// Asks the player for an image file.
    /// </summary>
    /// <param name="path">The chosen file, or null when nothing was chosen.</param>
    /// <returns>True when the player chose a file.</returns>
    public static bool TryPickImage(out string path)
    {
#if UNITY_EDITOR
        path = UnityEditor.EditorUtility.OpenFilePanelWithFilters(
            "Pick a map picture",
            string.Empty,
            new[] { "Images", "png,jpg,jpeg" });

        return !string.IsNullOrEmpty(path);
#elif UNITY_STANDALONE_WIN
        path = PickOnWindows();

        return !string.IsNullOrEmpty(path);
#else
        path = null;

        WarningManager.Warn("Picking an image is not supported on this platform.");

        return false;
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private const int PathLength = 1024;
    private const int FileTitleLength = 256;
    private const int OfnFileMustExist = 0x00001000;
    private const int OfnPathMustExist = 0x00000800;
    private const int OfnNoChangeDir = 0x00000008;
    private const int OfnExplorer = 0x00080000;

    /// <summary>
    /// Asks the Windows file dialog for an image file.
    /// </summary>
    /// <returns>The chosen file, or null when the player cancelled.</returns>
    private static string PickOnWindows()
    {
        OpenFileName dialog = new OpenFileName
        {
            StructSize = Marshal.SizeOf(typeof(OpenFileName)),
            File = new char[PathLength],
            MaxFile = PathLength,
            FileTitle = new char[FileTitleLength],
            MaxFileTitle = FileTitleLength,
            Filter = "Image files\0*.png;*.jpg;*.jpeg\0All files\0*.*\0\0",
            FilterIndex = 1,
            Flags = OfnFileMustExist | OfnPathMustExist | OfnNoChangeDir | OfnExplorer,
        };

        if (!GetOpenFileName(ref dialog))
        {
            return null;
        }

        string chosen = new string(dialog.File);
        int end = chosen.IndexOf('\0');

        return end >= 0 ? chosen.Substring(0, end) : chosen;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetOpenFileName(ref OpenFileName dialog);

    /// <summary>
    /// The Windows structure that describes an open file dialog.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OpenFileName
    {
        public int StructSize;
        public IntPtr Owner;
        public IntPtr Instance;
        public string Filter;
        public string CustomFilter;
        public int MaxCustomFilter;
        public int FilterIndex;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = PathLength)]
        public char[] File;
        public int MaxFile;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = FileTitleLength)]
        public char[] FileTitle;
        public int MaxFileTitle;
        public string InitialDirectory;
        public string Title;
        public int Flags;
        public short FileOffset;
        public short FileExtension;
        public string DefaultExtension;
        public IntPtr CustomData;
        public IntPtr Hook;
        public string TemplateName;
        public IntPtr Reserved;
        public int ReservedSize;
        public int FlagsEx;
    }
#endif
}
