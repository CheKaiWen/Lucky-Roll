// The web build's side of SaveStore.cs: the page's localStorage, which keeps the same names from one
// itch.io upload to the next. Every call is guarded, so a browser that blocks storage simply reports
// that it has nothing, and the game falls back to Unity's PlayerPrefs.
mergeInto(LibraryManager.library, {
  LuckyStorage_Available: function () {
    try {
      var probe = "LuckyRoll.Store/probe";
      window.localStorage.setItem(probe, "1");
      window.localStorage.removeItem(probe);
      return 1;
    } catch (error) {
      return 0;
    }
  },

  // Returns a new UTF-8 string that the C# side frees, or null when there is no such value.
  LuckyStorage_Get: function (name) {
    try {
      var value = window.localStorage.getItem(UTF8ToString(name));
      if (value === null) return 0;
      var size = lengthBytesUTF8(value) + 1;
      var buffer = _malloc(size);
      stringToUTF8(value, buffer, size);
      return buffer;
    } catch (error) {
      return 0;
    }
  },

  LuckyStorage_Set: function (name, value) {
    try {
      window.localStorage.setItem(UTF8ToString(name), UTF8ToString(value));
      return 1;
    } catch (error) {
      return 0;
    }
  },

  LuckyStorage_Remove: function (name) {
    try {
      window.localStorage.removeItem(UTF8ToString(name));
    } catch (error) {
    }
  }
});
