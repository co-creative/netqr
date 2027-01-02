namespace Net.Code.EpcQr.Tests;

/// <summary>Where the repository is, seen from the test output folder.</summary>
internal static class Repository
{
    public static string Root { get; } = Find();

    public static string Docs { get; } = Path.Combine(Root, "docs");

    private static string Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Net.Code.EpcQr.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException("The repository root was not found above the test output folder.");
    }
}
