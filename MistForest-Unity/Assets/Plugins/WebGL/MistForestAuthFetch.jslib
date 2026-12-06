mergeInto(LibraryManager.library, {
  ConfigureAuthFetchCredentials: function (apiBaseUrlPtr) {
    var apiOrigin = new URL(UTF8ToString(apiBaseUrlPtr), window.location.href).origin;

    // UnityWebRequest uses fetch without cross-origin cookies by default.
    if (!window.mistForestOriginalFetch) {
      window.mistForestOriginalFetch = window.fetch.bind(window);
      window.fetch = function (resource, init) {
        var requestUrl = new URL(
          resource instanceof Request ? resource.url : resource,
          window.location.href
        );

        if (
          requestUrl.origin === window.mistForestAuthApiOrigin &&
          requestUrl.pathname.startsWith("/api/auth/")
        ) {
          init = Object.assign({}, init, { credentials: "include" });
        }

        return window.mistForestOriginalFetch(resource, init);
      };
    }

    window.mistForestAuthApiOrigin = apiOrigin;
  },
});
