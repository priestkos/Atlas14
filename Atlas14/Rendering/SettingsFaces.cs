using System.IO;

namespace Atlas14.Rendering;

internal static class SettingsFaces {
    public const string FileName = "Libron-Regular.ttf";

    public static Stream Open() => typeof(SettingsFaces).Assembly.GetManifestResourceStream("KosLib.Fonts." + FileName)
        ?? throw new FileNotFoundException(FileName);
}
