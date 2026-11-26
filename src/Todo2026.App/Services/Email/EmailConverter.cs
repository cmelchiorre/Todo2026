namespace Todo2026.App.Services.Email;

public enum EmailFormat
{
    Msg,
    Eml,
}

public sealed class EmailNotConvertibleException(string cause) : Exception(cause);

public interface IEmailConverter
{
    string ReadSubject(byte[] message, EmailFormat format);

    byte[] ToEml(byte[] message, EmailFormat format);
}

public sealed class MsgEmailConverter : IEmailConverter
{
    public const long MaxEmailBytes = 100L * 1024 * 1024;

    public string ReadSubject(byte[] message, EmailFormat format) => throw new NotImplementedException();

    public byte[] ToEml(byte[] message, EmailFormat format) => throw new NotImplementedException();
}
