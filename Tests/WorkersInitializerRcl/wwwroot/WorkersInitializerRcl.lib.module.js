// A .NET JS library initializer: dotnet.js imports it before boot downloads and calls these hooks. LibraryInitializerTests
// read the counters in the window and in a worker.
export function onRuntimeConfigLoaded(config) {
    globalThis.__initializerRclConfigLoaded = (globalThis.__initializerRclConfigLoaded || 0) + 1;
}
export function onRuntimeReady(api) {
    globalThis.__initializerRclReady = (globalThis.__initializerRclReady || 0) + 1;
}
