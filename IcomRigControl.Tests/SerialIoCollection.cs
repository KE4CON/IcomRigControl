using Xunit;

namespace IcomRigControl.Tests;

// Flaky-test hardening (2026-12-05). These test classes exercise REAL network sockets
// (TCP/UDP loopback), background relay/reader tasks, or wall-clock timing — their
// assertions depend on work finishing within a time window. xUnit runs test collections
// in PARALLEL by default, so while one of these waits, the other ~900 tests hammer the
// same CPU; on a shared/slow CI runner the timing-sensitive work gets starved and the
// test "randomly" times out even though nothing is wrong (seen repeatedly on CI:
// TcpCivTransportTests.RadioDataReceived… and TransceiverMemoryTests.ReadMemoryChannel…).
//
// Putting every such class in ONE collection with DisableParallelization=true makes them
// run sequentially AND not concurrently with the parallel unit-test pool, so the timing
// work gets the machine to itself. Pure/deterministic DSP, parsing, and logic tests stay
// outside this collection and keep running in parallel. Same technique already used for
// "DxccGlobal". If you add a test that binds a real socket, runs a background reader loop,
// or asserts on something a timer/background task produces, tag it [Collection("SerialIo")].
[CollectionDefinition("SerialIo", DisableParallelization = true)]
public class SerialIoCollection { }
