namespace Censio.Server.Tests;

/// <summary>
/// Reads the documents of the repository for the tests.
/// </summary>
internal static class RepositoryDocument
{
    #region Constants

    /// <summary>
    /// The file that marks the root of the repository.
    /// </summary>
    private const string RootMarker = "Censio.slnx";

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Replaces the line ends CRLF, which a checkout may give a document, with LF.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The text with LF line ends</returns>
    public static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    /// <summary>
    /// Reads a document of the repository with LF line ends.
    /// </summary>
    /// <param name="relativePath">The path below the root of the repository</param>
    /// <returns>The text of the document</returns>
    public static string Read(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && File.Exists(Path.Combine(directory.FullName, RootMarker)) == false)
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException($"No directory above {AppContext.BaseDirectory} holds {RootMarker}");
        }

        return Normalize(File.ReadAllText(Path.Combine(directory.FullName, relativePath)));
    }

    #endregion // Methods
}