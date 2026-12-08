// The page's canvas sizing for the browser player (#2217; WebGLTemplates/ExaltedSanctum/index.html, fitCanvas). The game passes the
// Render Scale choice (VideoSettings.RenderScale), reads back how many screen pixels one canvas pixel covers for the readout, and
// turns the page's full screen on and off for F11.
var EsPageLib = {
  EsRenderScale: function (mode) {
    if (typeof window.esRenderScale === 'function') window.esRenderScale(mode);
  },

  EsCanvasScale: function () {
    return typeof window.esCanvasScale === 'number' ? window.esCanvasScale : 0;
  },

  // F11: the whole page full screen, so fitCanvas sees an ordinary resize (the key's user activation is still fresh a frame later)
  EsToggleFullscreen: function () {
    try {
      var p = document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen();
      if (p && p.catch) p.catch(function () { });
    } catch (e) { }
  }
};

mergeInto(LibraryManager.library, EsPageLib);
