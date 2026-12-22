using SpawnDev.SpawnJS.JSObjects;
using SpawnDev.SpawnJS.Toolbox;

namespace SpawnDev.SpawnJS.WebWorkers.Demo.Tests
{
    /// <summary>
    /// The synchronous <c>Read</c> / <c>Write(byte[], offset, count)</c> of an <see cref="OPFSStream"/> on a sync access handle. Until SpawnJS 3.0.17
    /// both ignored offset and count: a read filled the whole array from index 0, a write put the whole array into the file.
    /// Runs in a dedicated worker: the only scope with sync access handles.
    /// </summary>
    public class OPFSSyncStreamOffsetTests(WebWorkerService webWorkerService)
    {
        [WebWorkerTest(Timeout = 60000)]
        public async Task OPFSStream_SyncReadWrite_UseOffsetAndCount_InDedicatedWorker()
        {
            if (!webWorkerService.WebWorkerSupported) throw new SkipTestException("Web Workers not supported by this host.");
            using var worker = webWorkerService.GetWebWorkerSync() ?? throw new SkipTestException("GetWebWorkerSync returned null.");
            if (await Task.WhenAny(worker.WhenReady, Task.Delay(8000)) != worker.WhenReady) throw new SkipTestException("Worker never became ready.");
            var result = await worker.Run(() => OPFSSyncStreamOffsetChecks.RunAsync());
            if (result != "ok") throw new Exception(result);
        }
    }

    /// <summary>The part of <see cref="OPFSSyncStreamOffsetTests"/> that runs in the worker; returns "ok" or what went wrong.</summary>
    public static class OPFSSyncStreamOffsetChecks
    {
        public static async Task<string> RunAsync()
        {
            using var navigator = SpawnJSRuntime.Instance!.Get<Navigator>("navigator");
            using var storage = navigator.Storage;
            using var root = await storage.GetDirectory();
            string name = $"syncoffsets-{Guid.NewGuid():N}.bin";
            var data = new byte[100];
            for (int i = 0; i < data.Length; i++) data[i] = (byte)(i + 1);
            try
            {
                await using (var stream = await OPFSStream.Open(root, name, FileMode.Create, FileAccess.ReadWrite))
                {
                    if (!stream.CanWriteSync || !stream.CanReadSync) return "no sync access: this did not test the sync stream";
                    stream.Write(data, 10, 20);
                    if (stream.Length != 20 || stream.Position != 20) return $"Write(data, 10, 20): {stream.Length} bytes in the file, position {stream.Position}, expected 20 and 20";
                    stream.Write(data, 50, 5);
                    stream.Position = 0;
                    var got = new byte[40];
                    System.Array.Fill(got, (byte)255);
                    int n = stream.Read(got, 7, 12);
                    if (n != 12 || stream.Position != 12) return $"Read(got, 7, 12) returned {n}, position {stream.Position}, expected 12 and 12";
                    for (int i = 0; i < got.Length; i++)
                    {
                        byte want = i >= 7 && i < 19 ? data[10 + i - 7] : (byte)255;
                        if (got[i] != want) return $"Read(got, 7, 12): got[{i}] = {got[i]}, expected {want}";
                    }
                    n = stream.Read(got, 0, 40); // the 13 bytes left: 8 of the first write, 5 of the second
                    if (n != 13 || got[7] != data[29] || got[8] != data[50] || got[12] != data[54]) return $"the rest of the file: {n} bytes, got[7] {got[7]}, got[8] {got[8]}, got[12] {got[12]}";
                }
            }
            finally { try { await root.RemoveEntry(name); } catch { } }
            return "ok";
        }
    }
}
