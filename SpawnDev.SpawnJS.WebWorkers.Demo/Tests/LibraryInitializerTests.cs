using SpawnDev.SpawnJS.WebWorkers;

namespace SpawnDev.SpawnJS.WebWorkers.Demo.Tests
{
    /// <summary>
    /// A referenced package / RCL with a .NET JS library initializer (<c>*.lib.module.js</c>) bundles and runs. With
    /// WasmBundlerFriendlyBootConfig, dotnet.js imports the initializer statically from <c>_content/&lt;PackageId&gt;/</c>; the
    /// build bundle staged it at the wwwroot root instead, so the build failed with "statically imports 1 file(s) that were
    /// not produced by this build" (Lore, SpawnGen, with SpawnDev.Blazor.BootRecovery; fixed in 2.2.10). The Demo references
    /// Tests/WorkersInitializerRcl, whose initializer counts its two hooks.
    /// </summary>
    public class LibraryInitializerTests(WebWorkerService webWorkerService)
    {
        const int ReadyTimeoutMs = 8000;

        /// <summary>"configLoaded,ready" counters of WorkersInitializerRcl's initializer in this instance.</summary>
        public static string InitializerCounts()
        {
            var js = SpawnJSRuntime.Instance!;
            int configLoaded = js.Has("__initializerRclConfigLoaded") ? js.Get<int>("__initializerRclConfigLoaded") : 0;
            int ready = js.Has("__initializerRclReady") ? js.Get<int>("__initializerRclReady") : 0;
            return $"{configLoaded},{ready}";
        }

        /// <summary>The window ran the RCL's initializer: onRuntimeConfigLoaded and onRuntimeReady once each.</summary>
        [WebWorkerTest(Timeout = 30000)]
        public Task LibraryInitializerRanInTheWindowTest()
        {
            var counts = InitializerCounts();
            if (counts != "1,1") throw new Exception($"the RCL's JS initializer did not run once in the window (configLoaded,ready = {counts})");
            return Task.CompletedTask;
        }

        /// <summary>A dedicated worker boots the same bundle and ran the initializer too.</summary>
        [WebWorkerTest(Timeout = 30000)]
        public async Task LibraryInitializerRanInADedicatedWorkerTest()
        {
            if (!webWorkerService.WebWorkerSupported) throw new SkipTestException("Web Workers not supported by this host.");
            using var worker = webWorkerService.GetWebWorkerSync() ?? throw new SkipTestException("GetWebWorkerSync returned null.");
            if (await Task.WhenAny(worker.WhenReady, Task.Delay(ReadyTimeoutMs)) != worker.WhenReady)
                throw new Exception("the worker never became ready");
            var counts = await worker.Run(() => InitializerCounts());
            if (counts != "1,1") throw new Exception($"the RCL's JS initializer did not run once in the worker (configLoaded,ready = {counts})");
        }
    }
}
