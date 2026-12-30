// Atlas14 stores the order from KosLib 535825a src/KosFonts.cs, not the picker sort order.
#nullable enable
using System;
using System.IO;

namespace Atlas14.Rendering;

/// <summary>Import KosFonts.props to opt into the embedded collection. IDs are persisted; append only.</summary>
internal static class SettingsFaces
{
    private static readonly string[] Faces = [
        "Libron", "AtkinsonHyperlegible", "Georgia", "Cartisse",
        "NV_Alegreya", "NV_Alizar", "NV_Ancizar_Sans", "NV_Ancizar_Serif", "NV_Andada",
        "NV_Basker", "NV_Bitter", "NV_Cardo", "NV_Castoro", "NV_Charis",
        "NV_Charis_Literacy", "NV_Charis_Old_Style", "NV_Clara", "NV_Disleksio", "NV_Elstob",
        "NV_Erewhon", "NV_Garamond", "NV_Gentium", "NV_Georsio", "NV_Halcyon",
        "NV_Ibarra", "NV_Jost", "NV_Junius", "NV_Kierkegaard",
        "NV_Libertinus", "NV_Literata", "NV_Lodestar", "NV_Membo", "NV_Newsreader",
        "NV_NinePoint", "NV_Palatium", "NV_Publica", "NV_Publica_Wide", "NV_Sable",
        "NV_Scarlet", "NV_Tabula", "NV_Technical", "NV_Yrsa", "NV_Zilla_Slab",
        "Readerly", "Sourcerer",
    ];
    public static readonly string[] Labels = Array.ConvertAll(Faces, name =>
        name == "AtkinsonHyperlegible" ? "Atkinson Hyperlegible" : name.Replace('_', ' '));

    public static int Normalize(int choice) => (uint)choice < Faces.Length ? choice : 0;
    public static string FileName(int choice) => choice == 2 ? "georgia.ttf" : Faces[Normalize(choice)] + "-Regular.ttf";

    public static Stream Open(int choice)
    {
        var key = Faces[Normalize(choice)];
        try { if (KosLib.KosFonts.Find(key) is { } face) return face.Open(); }
        catch (IOException) when (key == "Georgia") { }
        catch (UnauthorizedAccessException) when (key == "Georgia") { }
        return KosLib.KosFonts.Find("Libron")?.Open() ?? throw new FileNotFoundException("Libron");
    }
}
