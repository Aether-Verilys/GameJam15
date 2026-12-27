mergeInto(LibraryManager.library, {
  GameJam_IsMobileDevice: function () {
    var ua = navigator.userAgent || "";
    var isMobile = /Mobi|Android|iPhone|iPad|iPod/i.test(ua);
    return isMobile ? 1 : 0;
  },

  GameJam_CopyToClipboard: function (textPtr) {
    var text = UTF8ToString(textPtr);
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).catch(function () {});
    }
  },

  GameJam_ToggleFullscreen: function () {
    if (document.fullscreenElement) {
      document.exitFullscreen().catch(function () {});
    } else if (window.unityInstance) {
      window.unityInstance.SetFullscreen(1);
    }
  }
});
