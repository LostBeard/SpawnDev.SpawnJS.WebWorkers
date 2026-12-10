using SpawnDev.SpawnJS.WebWorkers;

namespace SpawnDev.SpawnJS.WebWorkers.Demo.Tests
{
    /// <summary>
    /// SpawnJSBootHook (2.2.10): the app's <c>configureBoot(builder, info)</c> is bundled into main.classic.js /
    /// main.module.js and runs before the runtime is created, in the window and in every worker, so an app can install
    /// a resource loader for its boot files (Lore, SpawnGen: .gz-only boot files on a host that serves them uncompressed,
    /// an integrity check of the inflated bytes, one retry past the HTTP cache). The Demo's boot-hook.js records each
    /// scope it ran in and counts the boot resources that went through its loader.
    /// </summary>
    public class BootHookTests(WebWorkerService webWorkerService)
    {
        const int ReadyTimeoutMs = 8000;

        /// <summary>The scopes the hook ran in, in this instance (empty when it never ran).</summary>
        public static string HookScopes() =>
            SpawnJSRuntime.Instance!.Has("__spawnJSBootHookScopes")
                ? string.Join(",", SpawnJSRuntime.Instance.Get<string[]>("__spawnJSBootHookScopes"))
                : "";

        /// <summary>Boot resources that went through the hook's resource loader, in this instance.</summary>
        public static int HookLoads() =>
            SpawnJSRuntime.Instance!.Has("__spawnJSBootHookLoads") ? SpawnJSRuntime.Instance.Get<int>("__spawnJSBootHookLoads") : 0;

        /// <summary>The window booted through the hook, and its resource loader saw the boot files.</summary>
        [WebWorkerTest(Timeout = 30000)]
        public Task BootHookRanInTheWindowTest()
        {
            var scopes = HookScopes();
            if (!scopes.Contains("Window")) throw new Exception($"the boot hook did not run in the window (scopes '{scopes}')");
            var loads = HookLoads();
            if (loads <= 0) throw new Exception("the boot hook's resource loader saw no boot resources in the window");
            return Task.CompletedTask;
        }

        /// <summary>A dedicated worker boots the same bundle: the hook ran there too, with the worker's scope.</summary>
        [WebWorkerTest(Timeout = 30000)]
        public async Task BootHookRanInADedicatedWorkerTest()
        {
            if (!webWorkerService.WebWorkerSupported) throw new SkipTestException("Web Workers not supported by this host.");
            using var worker = webWorkerService.GetWebWorkerSync() ?? throw new SkipTestException("GetWebWorkerSync returned null.");
            if (await Task.WhenAny(worker.WhenReady, Task.Delay(ReadyTimeoutMs)) != worker.WhenReady)
                throw new Exception("the worker never became ready");
            var scopes = await worker.Run(() => HookScopes());
            if (!scopes.Contains("DedicatedWorkerGlobalScope")) throw new Exception($"the boot hook did not run in the worker (scopes '{scopes}')");
            var loads = await worker.Run(() => HookLoads());
            if (loads <= 0) throw new Exception("the boot hook's resource loader saw no boot resources in the worker");
        }
    }
}
