// Browser functions the game calls from Web.cs.
mergeInto(LibraryManager.library, {
  PopSignSave: function (json) {
    try { localStorage.setItem("popsignai", UTF8ToString(json)); return 1; } catch (e) { return 0; }
  },
  PopSignLoad: function () {
    var s = "";
    try { s = localStorage.getItem("popsignai") || ""; } catch (e) {}
    var size = lengthBytesUTF8(s) + 1;
    var ptr = _malloc(size);
    stringToUTF8(s, ptr, size);
    return ptr;
  },
});
