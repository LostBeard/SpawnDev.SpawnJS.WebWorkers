using SpawnDev.SpawnJS.JSObjects;

namespace SpawnDev.SpawnJS.WebWorkers.Demo.Tests
{
    /// <summary>
    /// Messages between two instances that are lost on the way, on purpose here.
    /// </summary>
    public class LostMessageTests(WebWorkerService webWorkerService)
    {
        async Task<WebWorker> GetWorker()
        {
            if (!webWorkerService.WebWorkerSupported) throw new SkipTestException("Web Workers not supported by this host.");
            return (await webWorkerService.GetWebWorker())!;
        }
        /// <summary>
        /// The browser now and then cannot read a message ("messageerror"; seen in Firefox). A call whose message or answer was lost fails, it does not wait forever, and no other call does.
        /// </summary>
        [WebWorkerTest(Timeout = 60000)]
        public async Task LostMessage_TheCallFailsAndOthersGoOnTest()
        {
            using var worker = await GetWorker();
            var slow = worker.Run(() => SlowEcho("a"));
            // 1: the call itself. More: also what the two ends ask each other afterwards
            foreach (int messages in new[] { 1, 2, 4 })
            {
                worker.LoseMessages = messages;
                Expect(await Answer(worker.Run(() => LostEcho("b"))), nameof(MessageLostException), $"{messages} messages to the worker lost");
                worker.LoseMessages = 0;
                Expect(await Answer(worker.Run(() => LostEcho("c"))), "worker:c", $"after {messages} lost messages");
            }
            foreach (int answers in new[] { 1, 2, 4 })
            {
                Expect(await Answer(worker.Run(() => LoseMyAnswers(answers, null!))), nameof(MessageLostException), $"{answers} messages of the worker lost");
                Expect(await Answer(worker.Run(() => LostEcho("d"))), "worker:d", $"after {answers} lost messages of the worker");
            }
            Expect(await Answer(slow), "slow:a", "the call that ran meanwhile");
            if (worker.WaitingForResponse) throw new Exception("still waiting for a call");
        }
        /// <summary>
        /// The browser cannot send every result (a function, for example). The caller has to hear of it.
        /// </summary>
        [WebWorkerTest(Timeout = 60000)]
        public async Task ResultThatCannotBeSent_TheCallFailsTest()
        {
            using var worker = await GetWorker();
            var got = await Answer(worker.Run(() => NotSendable()));
            if (!got.EndsWith("Exception")) throw new Exception($"a function as the result: {got} instead of an exception");
            Expect(await Answer(worker.Run(() => LostEcho("e"))), "worker:e", "the next call");
        }
        /// <summary>
        /// Nobody answers the calls a disposed worker still had, or gets after that. They have to fail; the caller would wait forever.
        /// </summary>
        [WebWorkerTest(Timeout = 60000)]
        public async Task DisposedWorker_TheWaitingCallsFailTest()
        {
            var worker = await GetWorker();
            var calls = new[] { Answer(worker.Run(() => Never("a"))), Answer(worker.Run(() => Never("b"))) };
            Expect(await Answer(worker.Run(() => LostEcho("c"))), "worker:c", "a call before");
            worker.Dispose();
            foreach (var call in calls) Expect(await call, nameof(ObjectDisposedException), "a call that ran");
            if (worker.WaitingForResponse) throw new Exception("still waiting for a call");
            Expect(await Answer(worker.Run(() => LostEcho("d"))), nameof(ObjectDisposedException), "a call after that");
            // one that was not ready yet
            var starting = webWorkerService.GetWebWorkerSync()!;
            var early = Answer(starting.Run(() => LostEcho("e")));
            starting.Dispose();
            Expect(await early, nameof(ObjectDisposedException), "a call to a worker that was still starting");
        }
        /// <summary>
        /// A worker pool: a disposed idle worker gets no more work, and nobody waits for a worker of a disposed pool.
        /// </summary>
        [WebWorkerTest(Timeout = 60000)]
        public async Task DisposedWorkers_ThePoolGoesOnTest()
        {
            if (!webWorkerService.WebWorkerSupported) throw new SkipTestException("Web Workers not supported");
            var pool = new WebWorkerPool(webWorkerService, 2, 2, false);
            try
            {
                await pool.SetWorkerCount(2);
                pool.ReplaceDisposedWorkers = false;
                foreach (bool byThePool in new[] { true, false })
                {
                    await pool.SetWorkerCount(2);
                    var idle = pool.GetWorker()!;
                    idle.ReleaseLock();
                    if (byThePool) pool.DisposeWorker(idle); else idle.Dispose();
                    if (pool.WorkersRunning != 1 || pool.WorkersIdle != 1) throw new Exception($"{pool.WorkersRunning} workers, {pool.WorkersIdle} idle instead of 1 and 1 ({byThePool})");
                    for (int i = 0; i < 3; i++) Expect(await Answer(pool.Run(() => LostEcho("a"))), "worker:a", $"a call after that ({byThePool})");
                }
                var busy = Answer(pool.Run(() => Never("b")));
                var queued = Answer(pool.Run(() => LostEcho("c")));
                await Task.Delay(200);
                pool.Dispose();
                Expect(await busy, nameof(ObjectDisposedException), "the call that ran in the pool");
                Expect(await queued, nameof(ObjectDisposedException), "the call that waited for a worker");
                Expect(await Answer(pool.Run(() => LostEcho("d"))), nameof(ObjectDisposedException), "a call to the disposed pool");
            }
            finally { pool.Dispose(); }
            var starting = new WebWorkerPool(webWorkerService, 0, 2, false);
            var ready = Answer(starting.SetWorkerCount(2));
            starting.Dispose();
            if (await ready is var got && got.StartsWith("no answer")) throw new Exception($"SetWorkerCount of a pool disposed meanwhile: {got}");
        }
        public static async Task<string> Never(string value) { await Task.Delay(System.Threading.Timeout.Infinite); return value; }
        static async Task<string> Answer<T>(Task<T> call)
        {
            if (await Task.WhenAny(call, Task.Delay(5000)) != call) return "no answer after 5 s";
            try { return $"{await call}"; }
            catch (Exception ex) { return ex.GetType().Name; }
        }
        static void Expect(string got, string want, string what)
        {
            if (got != want) throw new Exception($"{what}: {got} instead of {want}");
        }
        public static string LostEcho(string value) => $"worker:{value}";
        public static async Task<string> SlowEcho(string value) { await Task.Delay(1500); return $"slow:{value}"; }
        public static string LoseMyAnswers(int answers, [FromLocal] ServiceCallDispatcher caller) { caller.LoseMessages = answers; return "lost"; }
        public static Function NotSendable() => SpawnJSRuntime.Instance!.Get<Function>("postMessage");
    }
}
