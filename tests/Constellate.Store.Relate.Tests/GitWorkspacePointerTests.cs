using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class GitWorkspacePointerTests
{
    [Fact]
    public async Task PointerBudgetCountsAllBytesBeforeTrimmingEvenWhenLengthIsUnderreported()
    {
        const string pointer = "gitdir: /owned/repository/.git/worktrees/linked";
        var bytes = Encoding.UTF8.GetBytes(pointer + new string('\n', 8193 - Encoding.UTF8.GetByteCount(pointer)));
        using var stream = new StaleLengthStream(bytes);
        var error = await Assert.ThrowsAsync<MindStoreException>(() =>
            GitWorkspaceDiscovery.ReadPointerAsync(stream, "gitdir: ", CancellationToken.None));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        Assert.True(stream.BytesRead <= 8192 + 4096);
        Assert.True(stream.CanRead); // The caller owns the opened stream, including failure cleanup.
    }

    [Fact]
    public async Task ExactByteBoundaryPreservesUnicodePathAndTrimsOnlyTrailingLineEndings()
    {
        const string value = "/owned/café/.git/worktrees/linked";
        var prefix = Encoding.UTF8.GetBytes("gitdir: " + value);
        var bytes = new byte[8192];
        prefix.CopyTo(bytes, 0);
        Array.Fill(bytes, (byte)'\n', prefix.Length, bytes.Length - prefix.Length);
        using var stream = new StaleLengthStream(bytes);
        Assert.Equal(value, await GitWorkspaceDiscovery.ReadPointerAsync(stream, "gitdir: ", CancellationToken.None));
        Assert.Equal(8192, stream.BytesRead);
    }

    [Fact]
    public async Task CanceledPointerReadUsesTheCallerTokenWithoutConsumingBytes()
    {
        using var stream = new StaleLengthStream(Encoding.UTF8.GetBytes("gitdir: /owned/path\n"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GitWorkspaceDiscovery.ReadPointerAsync(stream, "gitdir: ", cancellation.Token));
        Assert.Equal(0, stream.BytesRead);
        Assert.True(stream.CanRead);
    }

    private sealed class StaleLengthStream(byte[] bytes) : MemoryStream(bytes)
    {
        public int BytesRead { get; private set; }
        public override long Length => 1; // Represents metadata observed before another writer extends the input.
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var count = await base.ReadAsync(buffer, cancellationToken);
            BytesRead += count;
            return count;
        }
    }
}
