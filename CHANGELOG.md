# Changelog

All notable changes to SpawnDev.SpawnJS.WebWorkers.

## 2.2.11 - unreleased

- Depends on SpawnDev.SpawnJS 3.0.20 (was 3.0.14). 3.0.17 fixed synchronous OPFS reads and writes in a dedicated worker:
  `Read` / `Write(byte[], offset, count)` of an `OPFSStream` on a sync access handle ignored offset and count. Test
  `OPFSStream_SyncReadWrite_UseOffsetAndCount_InDedicatedWorker`. 3.0.20 fixes files written in Safari and reads that never ended in Firefox.
- Fixed: `OPFSInPlaceStream` (and `OpenInPlaceStream`, `OpenInPlacePathStream`) could not open a file from a page in Safari, which cannot send a file handle to a worker (`DataCloneError`, found by Lore).
  The worker gets the file's path there. Test `ABrowserThatCannotSendHandles_OpensByPathTest`.
- Fixed: a call whose message or answer the browser could not read at the other end ("messageerror") waited forever. It fails with a `MessageLostException` now, and other calls go on. That happens when an
  argument or a result cannot go to that kind of instance (a `SharedArrayBuffer` to a shared worker), and in Firefox, rarely, without a reason (found by Lore in SpawnJS's `OPFSRangeReader`). Messages without
  an answer (events, progress of an `Action`, a cancellation) can still get lost; the console says so.
- Fixed: a call whose result cannot be sent at all (a function, for example) waited forever too. It fails with the browser's reason.
- Fixed: calls that were waiting when their worker (or other instance) was disposed waited forever, also calls to a worker that was still starting. They fail with an
  `ObjectDisposedException` now, and so does a call made after that, and `WhenReady`.
- Fixed in `WebWorkerPool`: an idle worker that was disposed (`DisposeWorker`, or its own `Dispose`) stayed in the pool, and the next call went to it and never ended. Calls that wait for a free worker
  when the pool is disposed fail with an `ObjectDisposedException`; they waited forever too.

## 2.2.10 - 2026-12-11 - SpawnJSBootHook; JS initializers in the bundle; SpawnDev.SpawnJS 3.0.14

- Depends on SpawnDev.SpawnJS 3.0.14 (was 3.0.13).

- **FIX: an app referencing a package with a JS initializer (`*.lib.module.js`) failed to build the bundle** ("statically
  imports 1 file(s) that were not produced by this build", Lore with SpawnDev.Blazor.BootRecovery). The build bundle staged
  each static web asset at its RelativePath, without its BasePath (`_content/<PackageId>/`), where dotnet.js imports a
  package's initializer from. Publish was not affected. Tests `LibraryInitializerTests` (the Demo references
  Tests/WorkersInitializerRcl: its initializer ran once in the window and once in a worker); the build failed before the fix.
- **NEW: `SpawnJSBootHook`** (MSBuild property): a JS module of the app (project-relative path) exporting
  `configureBoot(builder, info)`. The bundle imports it into `main.classic.js` / `main.module.js` and calls it before the .Net
  runtime is created, in the window and in every dedicated / shared / service worker that boots the bundle, so an app can
  install a resource loader (`builder.withResourceLoader(...)`) or any other dotnet.js builder option for every scope at once.
  `info` = `{ scope, isServiceWorker, defaultResourceLoader }` (`defaultResourceLoader`: the ServiceWorker cache-first loader,
  which the hook's own loader replaces). Asked by Lore (SpawnGen): boot files kept only as `.gz` on a host that serves them
  uncompressed, an integrity check of the inflated bytes, one retry past the HTTP cache. A hook path that does not exist fails
  the build. Tests `BootHookTests` (window + dedicated worker; red-checked with the call disabled); suite 21/0, published 21/0.

## 2.2.9 - 2026-12-02 - SpawnDev.SpawnJS 3.0.13

- Depends on SpawnDev.SpawnJS 3.0.13 (was 3.0.12). No code change.
- SpawnDev.SpawnJS 3.0.13: `Array<T>` is `IEnumerable<T>` (foreach / LINQ in one interop call, a snapshot); ranged
  `ToArray(start, count)` / `ToList(start, count)` are one JS `slice()` instead of one call per element.

## 2.2.8 - 2026-11-26 - SpawnDev.SpawnJS 3.0.12

- Depends on SpawnDev.SpawnJS 3.0.12 (was 3.0.10). No code change.
- SpawnDev.SpawnJS 3.0.12: `SpawnJSRuntime.AppBaseUri` works under Node (a .NET WebAssembly console app); it was
  empty there (`self` is not declared in Node, and `file:` URLs have the origin "null").

## 2.2.7 - 2026-11-23 - Blazor workers boot in a published (fingerprinted) .NET 10 app

- **FIX: a Blazor app's worker could not boot from a PUBLISHED .NET 10 app with fingerprinted assets.** A .NET 10 publish with
  `OverrideHtmlAssetPlaceholders` (the template's setting) ships only `_framework/dotnet.<hash>.js` and maps the plain name to it
  in index.html's import map. Blazor imports the runtime entry by its plain name; a worker has no import map, so the module
  worker (`spawndev.spawnjs.webworkers.module.js`, the default for Blazor apps) requested `_framework/dotnet.js`, got a 404 and
  never answered. The worker now starts Blazor with a `loadBootResource` that resolves the `dotnetjs` resource through the import
  map it parses from index.html. `dotnet run` (the dev server serves plain names too) and apps without fingerprinting were not
  affected, which is how it went unseen. Found 2026-11-23: a published DemoBlazor's worker timed out; a plain-named copy of
  `dotnet.js` made it boot; with the fix it boots without one.
- **TEST: the TestRunner can test the Blazor demo and the PUBLISHED app.** `--app SpawnDev.SpawnJS.WebWorkers.DemoBlazor` runs the
  Blazor demo's self-tests (`?tests=`, `WorkerSelfTests`: a worker boots and runs the app's JS initializer, which calls its own
  export); `--published` publishes the app and serves the published wwwroot (`StaticSiteServer`) instead of `dotnet run`. Red with
  the previous worker script (no answer in 30 s), green with 2.2.7; the Demo suite 19/19 both with `dotnet run` and `--published`.
- **FIX: a module loaded in a worker can call its own exported function.** When the worker loads a module through the module
  patcher (no dynamic import in the worker, or an import map in index.html, which every .NET 10 template app has), the patcher
  rewrote `export function X` into the function EXPRESSION `_exportsOverride.X = function X`, whose name is bound only inside
  itself. A module whose own code calls its exported function threw "X is not defined": a Blazor JS initializer doing that
  (SpawnDev.Blazor.BootRecovery 1.0.0 calls `installBootRecovery()`) stopped the worker's .NET boot. Exported functions now stay
  declarations (hoisted, bound in the module scope as in a real ES module) and are added to the exports after the module body.
  Found 2026-11-22 (same patcher in SpawnDev.BlazorJS.WebWorkers 3.2.9).

## 2.2.6 - 2026-11-16

- **Depends on SpawnDev.SpawnJS 3.0.10 (was 3.0.5): WebAuthn JSON converters, trimmed apps about 630 KB smaller (a narrower trim descriptor) and the 3.0.6 - 3.0.8 fixes (see SpawnDev.SpawnJS's CHANGELOG). An app that got SpawnJS only through this package stayed on 3.0.5.** No change of its own. The demos move to 2.2.6 (and DemoBlazor to SpawnDev.SpawnJS.Blazor 3.0.8).

## 2.2.5 - 2026-10-27

- **Depends on SpawnDev.SpawnJS 3.0.5** (was 3.0.0). 3.0.5 fixes `JSTape` allocating memory quadratic in a message's
  size once a call's arguments outgrew one tape segment (64 KB): a big `PostMessage` to a worker could run the
  browser out of memory (1,500 MB in 3,002 pinned segments for a 250,000-character string plus 3,000 small values;
  now 1.9 MB). An app that got SpawnJS only through this package stayed on 3.0.0. No change of its own. Tests: 19/0
  (TestRunner `--debug`, the working tree).

## 2.2.4 - 2026-10-08

- **Fix: an app that gets this package only through another package or project now gets the worker bundle.** NuGet
  writes `exclude="Build,Analyzers"` on a package's dependencies, so an app referencing only e.g.
  `SpawnDev.SpawnJS.BrowserExtension` (2.2.2 depends on WebWorkers) or `SpawnDev.AI.Server` imported only
  `buildTransitive/*.props` (generated by the Razor SDK for static web assets) and never `build/*.targets`: no
  `main.classic.js` / `main.module.js`, no bundle attribute, no error. The package now ships
  `buildTransitive/SpawnDev.SpawnJS.WebWorkers.targets`, which imports `build/`. NuGet then imports only the
  `buildTransitive` copy for direct references too, so nothing is imported twice.
- **Every build action is now gated on a browser WASM application** (`UsingMicrosoftNETSdkWebAssembly` +
  `OutputType=Exe`; previously `OutputType=Exe` alone). Needed because the targets now reach transitive consumers: a
  hosted ASP.NET server or test project referencing a WASM client is also an Exe. Red-checked: without the gate a
  `Microsoft.NET.Sdk.Web` project with a ProjectReference to a WebWorkers library FAILS to build
  (`SpawnJS.WebWorkers bundle: _framework not found`).
- Test: `Tests/Transitive/check.ps1` restores real consumers of the built nupkg in a throwaway folder with an
  isolated package cache: a library that depends on WebWorkers, apps that reference it by package and by project, a
  direct consumer, and a server project. 12/12 on 2.2.4; on 2.2.3 the two indirect apps fail (4 checks: no bundle,
  publish has neither entrypoint). TestRunner Release on the 2.2.4 nupkg 19/19; `Tests/BuildProps/check.ps1` 12/12.

## 2.2.3 - 2026-10-08

- **Fix: Blazor SDK apps that do not use the Blazor JS runtime get `main.classic.js` / `main.module.js` again
  (2.1.19 - 2.2.2 regression).** Blazor worker mode (`SpawnJSWebWorkersBlazor=true`, which turns the classic bundle
  off) keyed on the Blazor SDK alone. SpawnJS.RazorRenderer apps use that SDK only to compile `.razor` and boot through
  `main.classic.js`, so they published without it and the page failed with `SyntaxError: Unexpected token '<'`
  unless the csproj set `<SpawnJSWebWorkersBlazor>false</...>`. Blazor mode now also requires
  `BlazorWebAssemblyJSPath`, set by `Microsoft.AspNetCore.Components.WebAssembly`'s `build/*.props`. It is the property
  the Blazor SDK adds `blazor.webassembly.js` from, so it is set exactly when the app ships the Blazor JS runtime. The
  opt-out line still works and is now redundant. Real Blazor apps are unchanged.
- Docs: README "How the boot path is chosen" and Docs/blazor.md explain the detection, and why a Blazor app cannot use
  the bundle. The bundle's `WasmBundlerFriendlyBootConfig` makes `dotnet.js` import `.wasm` assets bundler-style,
  which `blazor.webassembly.js` cannot load, and `main.classic.js` boots with `runMain` without `Blazor.start()`.
- Test: `Tests/BuildProps/check.ps1` adds a fourth consumer shape (Blazor SDK, no Components.WebAssembly, no opt-out).
  12/12 pass. Red-checked with the SDK-only condition restored: the new case fails all 3 assertions.

## 2.2.2 - 2026-10-06

Offline PWAs with a .NET ServiceWorker (classic bundle). Found with MiniRover, which now opens with no network.

- **A .NET ServiceWorker could not start offline.** A ServiceWorker's own fetches never pass through its fetch
  handler, so when the browser restarted the worker with no network, .NET's boot fetched `_framework` files from the
  network and failed, and every request the event-holder was holding (the page's own navigation too) waited forever.
  In a ServiceWorker the bundle loader now gives .NET a resource loader that serves its files from Cache Storage when
  the app cached them (JS modules keep the default path), then falls back to the network.
- **Held ServiceWorker events no longer hang if .NET fails to start.** The loader releases them
  (`ReleaseMissedServiceWorkerEvents`): fetches go to the network, other events complete, and the error is logged.
- **`ServiceWorkerConfig.ImportServiceWorkerAssets` works with the classic bundle.** Only the legacy worker script
  imported the asset manifest named by the `importServiceWorkerAssets` query parameter, so
  `ServiceWorkerEventHandler.AssetsManifest` was always null for bundle apps. The event-holder now imports it during
  the worker's first synchronous evaluation (classic workers; a module worker logs why it cannot).
- Verified in MiniRover: online load, the worker caches every file, then with the web server gone and all
  ServiceWorkers stopped, the app reopens from a cold worker (2.6 s); before the fix the offline reload hung.
  TestRunner 19/19.


## 2.2.1 - 2026-10-01

- **Trim safe, enforced.** `IsTrimmable`; every trim (IL2xxx) warning is a build error. The trim analyzer went from
  31 warnings to 0. How:
  - Service-type entry points (`AddService`/`AddKeyedService` and overrides, `New<TService>`, `RegisterServiceWorker<TService>`)
    carry `[DynamicallyAccessedMembers(PublicConstructors)]`; `InterfaceCallDispatcher<T>` / `GetService<T>` carry `All`.
  - Wire-boundary reflection (the worker re-resolving a type/method by NAME) is suppressed with one stated justification:
    both sides run the same trimmed build and the name came from a statically referenced member on the caller side.
  - `CreateTypedAction` looks its helpers up by `nameof` instead of an interpolated name (an unknown name makes every
    public method of the type reflection-reached: IL2111 on the annotated `AddService` overloads).
  - `await (dynamic)x` removed from `MethodInfoExtension.InvokeAsync` (Microsoft.CSharp runtime binder): `Task<T>` via
    SpawnJS `GetResult`, boxed `ValueTask<T>` via `AsTask` (kept by `DynamicDependency`).
- **NOT `IsAotCompatible`.** `GetService`/`GetKeyedService` (DispatchProxy) are `[RequiresDynamicCode]`; two runtime generic
  closures remain. All run on browser .NET (Mono interpreter, and Mono AOT through its interpreter fallback), not NativeAOT.
  The AOT analyzer stays on so those 10 IL3050 sites stay visible.
- **Fix: a worker method that throws synchronously now surfaces its own exception type.** `MethodInfo.Invoke` wrapped it in
  `TargetInvocationException`, which serialized under that name and came back as a plain `Exception`, so
  `catch (OperationCanceledException)` around a sync worker call never matched. Now `BindingFlags.DoNotWrapExceptions`.
  `ExceptionSerializer` also rebuilds common BCL exceptions (cancellation, argument, IO, ...) without reflection, and
  `ArgumentNullException`/`ArgumentOutOfRangeException`/`ObjectDisposedException` get the message (not the param name).
- **Tests:** `WebWorkerReflectionPathTests` (6), one per reflection path: callback `Action<T>` args, `Task<T>`/`ValueTask<T>`/
  `ValueTask` returns, generic + overloaded methods, exception types, runtime `AddService`, `New(() => new T(...))`.
  The exception test failed before the DoNotWrapExceptions fix.
- **Gate:** 19/19 against this working tree (`--debug`), and 19/19 against a TRIMMED Release publish of the Demo on the
  2.2.1-local.2 package (`dotnet publish -c Release -p:PublishTrimmed=true`; this SDK defaults to `TrimMode=full`), served
  statically and run with `--url`. The trimmer cut the library from 346 types / 1659 methods to 233 / 1132. The Demo roots
  its own assembly (`TrimmerRootAssembly`) so the reflection-discovered tests cannot be trimmed out of the run.

## 2.2.0 - 2026-09-30

- **On SpawnDev.SpawnJS 3.0.0** (one-crossing interop). Minor bump: an app that pins SpawnDev.SpawnJS 2.x directly now
  gets NU1605 from this package's dependency. DemoBlazor moves to SpawnDev.SpawnJS.Blazor 3.0.0.
- Gate: live suite 13/13 against this working tree (TestRunner --debug), Tests/BuildProps/check.ps1 all cases pass.
- **Fix (staged as 2.1.20-local.1, never released on its own): a consumer's `SpawnJSWebWorkersBlazor=false` in its csproj was ignored (2.1.19 regression).** The Blazor ->
  ClassicBundle -> WasmBundlerFriendlyBootConfig defaults were computed in `build/*.props`, which NuGet imports BEFORE
  the consuming project's body, so they saw the consumer's setting as empty. A Blazor-SDK app that boots through SpawnJS
  (RazorRenderer, no Blazor JS runtime - e.g. a browser extension) set the opt-out and STILL got
  `SpawnJSWebWorkersClassicBundle=false`: no `main.classic.js` / `main.module.js` in its output. The derived defaults now
  live in `build/*.targets` (evaluated after the project body); the WASM SDK reads `WasmBundlerFriendlyBootConfig` only
  inside its `_ResolveWasmConfiguration` target, so the targets-time default still reaches it. Both existing consumer
  shapes (Blazor runtime, plain WASM) evaluate identically to 2.1.19.
- **Test:** `Tests/BuildProps/check.ps1` evaluates DemoBlazor, Demo and a Blazor-SDK opt-out fixture. Red-checked
  against the 2.1.19 props/targets: the opt-out case fails (ClassicBundle 'false', WasmBundlerFriendlyBootConfig '').

## 2.1.19

- **Blazor WASM worker boot.** Blazor apps (`Microsoft.NET.Sdk.BlazorWebAssembly`) no longer fall through
  to plain `dotnet.js` + `runMain`, which threw `ES6 module blazor-internal was not imported yet` inside
  `WebAssemblyHostBuilder.CreateDefault` / `NavigationManager.getBaseURI`. Workers now load
  `spawndev.spawnjs.webworkers.module.js` (faux-env + fingerprint-aware `blazor.webassembly.js` +
  `Blazor.start`) so `setModuleImports("blazor-internal", …)` runs before managed entry. MSBuild sets
  `SpawnJSWebWorkersBlazor=true` from the Blazor SDK (stamps `[assembly: SpawnJSWebWorkersBlazor(true)]`)
  and defaults the plain-.Net classic bundle off so `WasmBundlerFriendlyBootConfig` is not forced onto a
  stock Blazor page boot. Classic Blazor loader (`spawndev.spawnjs.webworkers.js`) is also restored with
  import-map-aware `importOverride` that uses native `import()` when available (avoids `new Function`
  breaking on `#private` fields in .Net 10 runtimes). Plain .Net WASM / Avalonia keep `main.classic.js`.

## 2.1.10

- **Requires `SpawnDev.SpawnJS` >= 2.1.9**, which is where the app-root resolver stopped matching the
  framework folder BY NAME. That is the other half of the `SpawnJSWebWorkersFrameworkFolderName` fix
  released in 2.1.9: this package rewrites the backslash-escaped reference in the published output, and
  SpawnJS no longer depends on the name at all. Either alone is sufficient - both were verified
  independently - but a WebWorkers consumer only ever receives SpawnJS transitively, so without this
  version bump the SpawnJS fix could not reach one.

  SpawnJS 2.1.9 identifies the framework folder by WHAT was loaded rather than what the folder is called:
  the runtime entry and every boot-manifest resource live in it, so the app root is its parent, while a
  bundled `main.classic.js` / `main.module.js` already sits AT the app root. No behaviour change for a
  normal `_framework` publish.

## 2.1.9

- **The bundle now keeps every bundled module's ORIGINAL base URL** (GitHub issue #1). Bundling lifts the
  whole boot graph out of `_framework/` up to the app root, which silently re-based everything the .Net
  runtime resolves at RUNTIME - and Rollup cannot rewrite those, because the URLs only exist at runtime:
  - `import.meta.url`, which the loader stores as `loaderHelpers.scriptUrl` and turns into
    `scriptDirectory` / `locateFile`. It reported the app root instead of `_framework/`.
  - a dynamic `import(url)` with a non-literal specifier - which is how EVERY `JSHost.ImportAsync` module
    is loaded (`dotnet.runtime.js` does a bare `import(module_url)`). Avalonia's
    `JSHost.ImportAsync("avalonia", "./avalonia.js")` therefore resolved to `_framework/avalonia.js`
    unbundled and to `/avalonia.js` - a 404 - from the bundle, and the same applied to any library or app
    that ships a JS module beside `_framework` and imports it relatively.

  The bundler now reports each module's own original location and resolves its relative dynamic imports
  against its own original directory, so the bundle resolves exactly as the unbundled output did. Avalonia
  browser apps work with no import map and no copy of `avalonia.js` into wwwroot. The classic bundle also
  captures its own script URL ONCE at top-level evaluation instead of re-reading `document.currentScript`
  at each use (which is null from an async continuation and silently fell back to the PAGE url under a CDN
  load) - which also makes `main.classic.js` smaller.
- **`SpawnJSWebWorkersFrameworkFolderName` now also rewrites backslash-escaped references** to the renamed
  folder (`_framework\/`, the form a JS regex literal or a JSON string uses). SpawnJS derives the app root
  with `path.replace(/(^|\/)_framework\/$/, '$1')`; with that reference missed, the app root pointed
  INSIDE the renamed folder and every worker was requested at `<root>/framework/main.classic.js` (404).
- **A needed static web asset that has no file on disk is now reported.** The build path silently skipped
  any `_framework/*` or `*.lib.module.js` asset whose candidate paths did not exist, which surfaced much
  later as an unresolved import naming the importer instead of the missing asset.
- **Fingerprint placeholders that state their value are honored.** `name#[.{fingerprint=abc}]!.ext` means
  the fingerprint IS `abc`; the task substituted the item's own `Fingerprint` metadata instead, which is a
  different value whenever the placeholder names another asset's fingerprint. The unresolved-import error
  also now lists what was staged under a near-miss name, so a fingerprint mismatch is visible rather than
  guessed at.

## 2.1.3

- **Bundle no longer stages a stale build-output copy of an asset.** A static web asset has two paths:
  `Identity` (its logical location, which for a generated asset is a COPY in the build output) and
  `OriginalItemSpec` (the producer it was copied from, typically under `obj/`). The bundle task preferred
  the copy whenever it existed - but MSBuild does not always refresh it. Upgrading a package that ships a
  `*.lib.module.js` JS initializer changes that initializer's fingerprint and the SDK regenerates the
  bundler-friendly `obj/dotnet.js`, while `bin/<cfg>/<tfm>/wwwroot/_framework/dotnet.js` is left behind
  still statically importing the OLD fingerprinted name. Fingerprints are fixed width, so the stale copy is
  the SAME LENGTH and no size check notices. The build then failed with a bare Rollup
  `Could not resolve ./../<name>.<oldfp>.lib.module.js` - and the same stale copy is what a dev server would
  serve, under a route and integrity computed from the fresh content, so the app was broken bundled or not.
  The task now picks the candidate whose SHA-256 matches the asset's own `Integrity` (which is computed from
  the producer), reports when it had to fall back to the producer, and warns if neither candidate matches.
- **Unresolved boot-graph imports are reported as a build error, not a Rollup stack trace.** Before running
  Rollup the task verifies that every relative static import in the assembled `dotnet(.<fp>).js` resolves to
  a file this build actually produced, and names the importer and each missing target if not.

## 1.0.6

- **Classic/module bundle now only runs for applications, not class libraries.** The bundle enable gate
  additionally requires `OutputType == Exe`. A WASM/Blazor app (which has an entrypoint and a `_framework`
  runtime) is `Exe`; a Razor class library is `Library` and has neither. Previously an RCL that merely
  referenced this package would attempt the rollup during its own build and fail with
  `_framework not found under ...spawnjs-bundle\build\stage\wwwroot`. RCLs now skip the bundle automatically -
  no per-library `<SpawnJSWebWorkersClassicBundle>false</SpawnJSWebWorkersClassicBundle>` opt-out required
  (the flag still works as an explicit override). No effect on WASM/Blazor app builds.

## 1.0.1

- **CDN-correct worker script URLs.** `WebWorkerService` now resolves worker entrypoints against
  `SpawnJSRuntime.AppBaseUri` (the app's own load origin) instead of `document.baseURI` (the host page's
  base). Under a CDN load - where the app is served from a different path than the host page - worker
  scripts (`main.classic.js` / `main.module.js` / `_framework/*`) previously resolved to the page root and
  failed to load; they now resolve to the app origin correctly. Requires `SpawnDev.SpawnJS >= 1.1.4`.

## 1.0.0

First stable release.

- **Classic + module worker bundle.** Workers (Dedicated, Shared, Service) now load from bundled entrypoints
  built from the app's own output - `main.classic.js` (classic, the default) and `main.module.js` (ES module) -
  instead of the previous module-only worker script. The classic bundle loads via a plain `<script src>` or
  `importScripts()`, enabling `<script>`-tag and browser-extension scopes.
- The bundle reuses the app's existing `_framework` output as-is: **only two JS files are added, no assets are
  duplicated.** Produced by an offline, self-contained Rollup toolchain (requires Node.js on PATH at
  build/publish).
- Works for both `dotnet build` (dev / `dotnet run`) and `dotnet publish`, with a skip-when-unchanged cache.
- `WebWorkerService` selects the entrypoint automatically (classic by default, module on request), gated by a
  build-stamped `[assembly: SpawnJSWebWorkersClassicBundle(true)]` attribute (`NonModuleScriptAvailable`).
- The app boots through the bundle (`index.html` -> `main.module.js`); the raw `main.js` is superseded.
  `WasmBundlerFriendlyBootConfig=true` is set automatically (opt out with `SpawnJSWebWorkersClassicBundle=false`).
- **Browser extensions:** publish-only, opt-in `SpawnJSWebWorkersFrameworkFolderName` /
  `SpawnJSWebWorkersContentFolderName` rename the underscore-prefixed `_framework` / `_content` folders (illegal
  at an extension root) and rewrite references in the published output.
- See [Docs/build-properties.md](Docs/build-properties.md) for all MSBuild properties.
