// The Demo's SpawnJSBootHook (see the .csproj): bundled into main.classic.js / main.module.js and called before the
// .Net runtime is created, in the window and in every worker. BootHookTests read what it records:
//   __spawnJSBootHookScopes: the scopes it ran in
//   __spawnJSBootHookLoads:  the boot resources that went through its resource loader
// It keeps default loading (and the ServiceWorker cache-first loader where the bundle supplies one).
export function configureBoot(builder, info) {
    (globalThis.__spawnJSBootHookScopes = globalThis.__spawnJSBootHookScopes || []).push(info.scope);
    return builder.withResourceLoader(function (type, name, defaultUri, integrity, behavior) {
        globalThis.__spawnJSBootHookLoads = (globalThis.__spawnJSBootHookLoads || 0) + 1;
        return info.defaultResourceLoader ? info.defaultResourceLoader(type, name, defaultUri, integrity, behavior) : undefined;
    });
}
