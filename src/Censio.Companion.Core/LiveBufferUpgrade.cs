using Censio.Contracts;

namespace Censio.Companion.Core;

/// <summary>
/// Reads a buffered live message and raises one of an earlier contract version to the current one.
/// </summary>
public static class LiveBufferUpgrade
{
    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
    /// <summary>
    /// Reads a buffered message.
    /// </summary>
    /// <param name="utf8Json">The UTF-8 JSON bytes of the buffered message</param>
    /// <returns>The message, or <c>null</c> when the entry cannot be sent, and the bytes to send</returns>
    public static (ContractMessage? Message, ReadOnlyMemory<byte> Utf8Json) Read(ReadOnlyMemory<byte> utf8Json)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}