using System.Text;

namespace Tessera.Demo.Desktui;

internal static class TextFileEncoding
{
    public static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private static readonly Encoding[] Encodings =
    [
        new UTF32Encoding(false, true, true), new UTF32Encoding(true, true, true),
        new UnicodeEncoding(false, true, true), new UnicodeEncoding(true, true, true), new UTF8Encoding(true, true)
    ];

    internal static (Encoding Encoding, string Text) Decode(byte[] bytes, int count, bool complete)
    {
        var encoding = Encodings.FirstOrDefault(e => bytes.AsSpan(0, count).StartsWith(e.Preamble)) ?? Utf8;
        var content = bytes.AsSpan(encoding.Preamble.Length, count - encoding.Preamble.Length);
        if (encoding.CodePage == Utf8.CodePage && content.Contains((byte)0))
            throw new InvalidDataException("This is a binary file.");
        string text;
        try
        {
            if (complete) text = encoding.GetString(content);
            else
            {
                // A preview may end inside a multibyte character. Leave the incomplete suffix in the decoder.
                var chars = new char[encoding.GetMaxCharCount(content.Length)];
                int used = encoding.GetDecoder().GetChars(content, chars, flush: false);
                text = new string(chars, 0, used);
            }
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("Unsupported text encoding. Use UTF-8 or a Unicode file with a byte-order mark.", ex);
        }
        if (text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
            throw new InvalidDataException("This is a binary file.");
        return (encoding, text);
    }
}
