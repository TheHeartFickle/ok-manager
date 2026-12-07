using System.Drawing;
using System.Drawing.Imaging;

namespace ScriptManager.Win32;

/// <summary>Saves a program's own icon as a PNG, for the card of a custom script.</summary>
public static class ExecutableIconExtractor
{
    /// <summary>
    /// Writes the icon of <paramref name="exePath"/> to <paramref name="pngPath"/>. Only .exe files are read:
    /// a batch, PowerShell or Python script would only give the generic icon of its file type.
    /// Returns false when there is no icon to save.
    /// </summary>
    public static bool TrySave(string exePath, string pngPath)
    {
        if (!string.Equals(Path.GetExtension(exePath), ".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(exePath))
            return false;

        try
        {
            using var icon = Icon.ExtractAssociatedIcon(exePath);
            if (icon is null)
                return false;

            // Ask for the largest size the icon has rather than the 32 px default.
            using var large = new Icon(icon, 256, 256);
            using var bitmap = large.ToBitmap();
            Directory.CreateDirectory(Path.GetDirectoryName(pngPath)!);
            bitmap.Save(pngPath, ImageFormat.Png);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
