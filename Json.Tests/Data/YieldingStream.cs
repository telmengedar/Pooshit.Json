using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Json.Tests.Data;

public class YieldingStream : MemoryStream {
    public YieldingStream(string data)
        : base(Encoding.UTF8.GetBytes(data)) { }

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) {
        await Task.Yield();
        return Read(buffer, offset, Math.Min(count, 1));
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) {
        await Task.Yield();
        return Read(buffer.Span.Slice(0, Math.Min(buffer.Length, 1)));
    }
}
