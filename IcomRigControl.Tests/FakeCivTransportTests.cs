using Xunit;

namespace IcomRigControl.Tests;

/// The fake transport is written to from the transceiver's background loops while a test reads
/// WrittenFrames. Reading must never throw "Collection was modified" (regression 2026-12-24:
/// TransceiverScopeTests.StartScopeAsync_SendsHalfSpanForTheRequestedFullWidth failed now and then on a Mac).
[Collection("SerialIo")]
public class FakeCivTransportTests
{
    [Fact]
    public async Task WrittenFrames_CanBeReadWhileAnotherThreadWrites()
    {
        var transport = new FakeCivTransport();
        var frame = new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x15, 0xFD };
        using var stop = new CancellationTokenSource();
        var writer = Task.Run(async () =>
        {
            for (int i = 0; i < 200_000 && !stop.IsCancellationRequested; i++)
                await transport.WriteAsync(frame);
        });

        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (!writer.IsCompleted && DateTime.UtcNow < deadline)
            Assert.DoesNotContain(transport.WrittenFrames, f => f.Length == 0); // walks the whole list

        stop.Cancel();
        await writer;
        Assert.NotEmpty(transport.WrittenFrames);
    }
}
