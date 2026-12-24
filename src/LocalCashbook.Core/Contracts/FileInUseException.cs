namespace LocalCashbook.Core.Contracts;

/// <summary>Thrown when a file cannot be replaced because another program, such as Excel, has it open.</summary>
public sealed class FileInUseException : IOException
{
    public FileInUseException()
        : base("Another program is using the file.")
    {
    }

    public FileInUseException(string message)
        : base(message)
    {
    }

    public FileInUseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
