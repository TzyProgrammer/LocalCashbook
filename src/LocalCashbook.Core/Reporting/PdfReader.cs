using System.Globalization;

namespace LocalCashbook.Core.Reporting;

/// <summary>Reads the words of a PDF one by one: numbers, names, texts, and the signs that hold them together.</summary>
internal ref struct PdfReader(ReadOnlySpan<byte> pdf, int position)
{
    private readonly ReadOnlySpan<byte> _pdf = pdf;

    public int Position { get; private set; } = position;

    /// <summary>The spaces and line ends before the next word.</summary>
    public ReadOnlySpan<byte> ReadSpace()
    {
        var start = Position;
        while (IsSpace(_pdf[Position]))
        {
            Position++;
        }

        return _pdf[start..Position];
    }

    /// <returns>The next word, with the signs around it when it is a text or a name.</returns>
    public ReadOnlySpan<byte> ReadWord()
    {
        ReadSpace();
        var start = Position;
        switch ((char)_pdf[Position])
        {
            case '(':
                SkipText();
                break;
            case '<' or '>' when _pdf[Position + 1] == _pdf[Position]:
                Position += 2;
                break;
            case '<':
                Position += _pdf[Position..].IndexOf((byte)'>') + 1;
                break;
            case '[' or ']':
                Position++;
                break;
            default:
                Position++;
                while (!IsSpace(_pdf[Position]) && "()<>[]/"u8.IndexOf(_pdf[Position]) < 0)
                {
                    Position++;
                }

                break;
        }

        return _pdf[start..Position];
    }

    public int ReadNumber() => int.Parse(ReadWord(), NumberStyles.None, CultureInfo.InvariantCulture);

    /// <exception cref="InvalidDataException">There is something else.</exception>
    public void Expect(ReadOnlySpan<byte> word)
    {
        if (!ReadWord().SequenceEqual(word))
        {
            throw new InvalidDataException("This is not one of the PDF files that this application draws.");
        }
    }

    public ReadOnlySpan<byte> ReadBytes(int count)
    {
        Position += count;
        return _pdf.Slice(Position - count, count);
    }

    public void SkipLineEnd()
    {
        if (_pdf[Position] == '\r')
        {
            Position++;
        }

        if (_pdf[Position] == '\n')
        {
            Position++;
        }
    }

    /// <summary>What a text says, without the brackets around it and the backslashes in it.</summary>
    public static byte[] ReadText(ReadOnlySpan<byte> word)
    {
        var text = new List<byte>(word.Length);
        for (var i = 1; i < word.Length - 1; i++)
        {
            if (word[i] != '\\')
            {
                text.Add(word[i]);
                continue;
            }

            i++;
            if (word[i] is >= (byte)'0' and <= (byte)'7')
            {
                // Up to three digits are the number of a character.
                var (number, end) = (0, Math.Min(i + 3, word.Length - 1));
                for (; i < end && word[i] is >= (byte)'0' and <= (byte)'7'; i++)
                {
                    number = (8 * number) + word[i] - '0';
                }

                text.Add((byte)number);
                i--;
            }
            else
            {
                text.Add((char)word[i] switch
                {
                    'n' => (byte)'\n',
                    'r' => (byte)'\r',
                    't' => (byte)'\t',
                    'b' => (byte)'\b',
                    'f' => (byte)'\f',
                    _ => word[i],
                });
            }
        }

        return [.. text];
    }

    /// <summary>Goes past the bracket that closes a text. A text can have more brackets in it.</summary>
    private void SkipText()
    {
        for (var depth = 0; ; Position++)
        {
            switch ((char)_pdf[Position])
            {
                case '\\':
                    Position++;
                    break;
                case '(':
                    depth++;
                    break;
                case ')' when --depth == 0:
                    Position++;
                    return;
            }
        }
    }

    private static bool IsSpace(byte sign) => sign is 0 or 9 or 10 or 12 or 13 or 32;
}
