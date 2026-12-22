using System.Globalization;
using System.Text;
using System.Text.Json;

using Censio.Contracts;

namespace Censio.Companion.Core;

/// <summary>
/// Reads a buffered live message and raises one of an earlier contract version to the current one.
/// </summary>
public static class LiveBufferUpgrade
{
    #region Constants

    /// <summary>
    /// The earlier contract version whose ticks and session events differ from the current one in the number alone.
    /// </summary>
    private const int RaisedVersion = 3;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Reads a buffered message. A tick or session event of contract version 3 is raised to the current version; every
    /// other message of another version, and an entry the contract reader refuses, gives no message.
    /// </summary>
    /// <param name="utf8Json">The UTF-8 JSON bytes of the buffered message</param>
    /// <returns>The message, or <c>null</c> when the entry cannot be sent, and the bytes to send</returns>
    public static (ContractMessage? Message, ReadOnlyMemory<byte> Utf8Json) Read(ReadOnlyMemory<byte> utf8Json)
    {
        var result = ContractReader.Read(utf8Json.Span);

        if (result.Error is { Kind: ContractErrorKind.UnsupportedVersion, Version: RaisedVersion })
        {
            return Raise(utf8Json.Span);
        }

        return result.Message is { } message ? (message, utf8Json) : (null, default);
    }

    /// <summary>
    /// Writes the current version number in place of the earlier one into a copy and reads that.
    /// </summary>
    /// <param name="utf8Json">The message of the earlier version, which the syntax pass of the reader accepted</param>
    /// <returns>The tick or session event and the bytes of the copy, or no message</returns>
    private static (ContractMessage? Message, ReadOnlyMemory<byte> Utf8Json) Raise(ReadOnlySpan<byte> utf8Json)
    {
        var (start, length) = FindVersion(utf8Json);

        var version = Encoding.UTF8.GetBytes(ContractReader.CurrentVersion.ToString(CultureInfo.InvariantCulture));
        byte[] raised = [.. utf8Json[..start], .. version, .. utf8Json[(start + length)..]];
        var message = ContractReader.Read(raised).Message;

        return message is ContractTick or ContractSessionStart or ContractSessionEnd ? (message, raised) : (null, default);
    }

    /// <summary>
    /// Finds the value of the root property <c>contractVersion</c>.
    /// </summary>
    /// <param name="utf8Json">A message that holds the property once, with a number as its value</param>
    /// <returns>The position and the length of the number in bytes</returns>
    private static (int Start, int Length) FindVersion(ReadOnlySpan<byte> utf8Json)
    {
        var reader = new Utf8JsonReader(utf8Json);

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 1 && reader.ValueTextEquals("contractVersion"u8))
            {
                reader.Read();

                return ((int)reader.TokenStartIndex, reader.ValueSpan.Length);
            }
        }

        throw new InvalidOperationException("The message holds no contract version.");
    }

    #endregion // Methods
}