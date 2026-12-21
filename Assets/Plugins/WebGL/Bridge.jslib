mergeInto(LibraryManager.library, {
  SF_Send: function (ptr) {
    var s = UTF8ToString(ptr);
    try { if (typeof window.onGameState === 'function') window.onGameState(s); } catch (e) { console.error(e); }
  },
  SF_Axis: function (i) {
    var a = window.SFIN; if (!a) return 0;
    var v = a[i] || 0; if (i >= 2) a[i] = 0; return v;
  }
});
