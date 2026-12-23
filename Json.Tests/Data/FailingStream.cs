using System.IO;
using System.Text;

namespace Json.Tests.Data;

/// <summary>
/// readable stream which delivers its content and then fails instead of ending
/// </summary>
public class FailingStream : MemoryStream {

    /// <summary>
    /// creates a new <see cref="FailingStream"/>
    /// </summary>
    /// <param name="content">content delivered before the failure</param>
    public FailingStream(string content)
    : base(Encoding.UTF8.GetBytes(content)) {
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count) {
        if (Position >= Length)
            throw new IOException("source failed");
        return base.Read(buffer, offset, count);
    }
}
