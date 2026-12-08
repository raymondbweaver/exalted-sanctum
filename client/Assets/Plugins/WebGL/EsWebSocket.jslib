// The page's WebSocket for the browser player (#2194, Game/Web/BrowserSocket.cs). Binary messages only: each one that arrives is
// queued here and the game's main thread copies them out every frame (EsWsReceive, message borders ignored, as a stream); the game's
// writes are held until the socket opens. Nothing here calls into the game but EsKeepAwake's step, when frames have stopped.
var EsWebSocketLib = {
  $EsWs: { sockets: {}, next: 1, wake: null },

  EsWsOpen: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    var id = EsWs.next++;
    var s = { ws: null, state: 0, queue: [], at: 0, held: [], error: '' };
    EsWs.sockets[id] = s;
    try { s.ws = new WebSocket(url); }
    catch (e) { s.state = 3; s.error = 'could not open ' + url + ': ' + (e && e.message ? e.message : e); return id; }
    s.ws.binaryType = 'arraybuffer';
    s.ws.onopen = function () {
      s.state = 1;
      try { for (var i = 0; i < s.held.length; i++) s.ws.send(s.held[i]); }
      catch (e) { s.error = 'send failed: ' + (e && e.message ? e.message : e); }
      s.held = [];
    };
    s.ws.onmessage = function (e) {
      if (typeof e.data === 'string') { s.error = 'the server sent a text message'; s.state = 3; try { s.ws.close(1003); } catch (x) { } return; }
      s.queue.push(new Uint8Array(e.data));
      if (EsWs.wake) EsWs.wake();
    };
    // the browser gives no reason for a failed WebSocket (a refused port, a bad certificate and a blocked origin look the same)
    s.ws.onerror = function () { if (!s.error) s.error = 'the WebSocket to ' + url + ' failed'; };
    s.ws.onclose = function (e) {
      s.state = 3;
      if (!s.error) s.error = e.code === 1000 || e.code === 1005 ? '' : 'the WebSocket closed (' + e.code + (e.reason ? ' ' + e.reason : '') + ')';
    };
    return id;
  },

  EsWsState: function (id) {
    var s = EsWs.sockets[id];
    return s ? s.state : 3;
  },

  EsWsSend: function (id, ptr, offset, count) {
    var s = EsWs.sockets[id];
    if (!s || s.state === 3) return 0;
    var data = HEAPU8.slice(ptr + offset, ptr + offset + count); // a copy: the game reuses its frame buffer
    if (s.state === 0) { s.held.push(data); return 1; }
    try { s.ws.send(data); } catch (e) { s.error = 'send failed: ' + (e && e.message ? e.message : e); s.state = 3; return 0; }
    return 1;
  },

  EsWsReceive: function (id, ptr, offset, count) {
    var s = EsWs.sockets[id];
    if (!s) return -1;
    var copied = 0;
    while (copied < count && s.queue.length > 0) {
      var m = s.queue[0];
      var n = Math.min(m.length - s.at, count - copied);
      HEAPU8.set(m.subarray(s.at, s.at + n), ptr + offset + copied);
      copied += n;
      s.at += n;
      if (s.at === m.length) { s.queue.shift(); s.at = 0; }
    }
    if (copied === 0 && s.state === 3) return -1;
    return copied;
  },

  EsWsError: function (id) {
    var s = EsWs.sockets[id];
    var text = s ? s.error : 'closed';
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  // A hidden or covered tab gets no requestAnimationFrame, so Unity runs no frames and the server's NewTicks go unanswered: it drops
  // a player with no Move for 17.5 s (#2213). The game's step (which reads what came and answers the NewTicks standing still, and does
  // nothing when a frame ran lately) is called from the socket's messages, at most once a second: they keep coming about ten a second
  // and are not throttled, where a background timer is cut to once a minute after a few hidden minutes, and a covered window (or the
  // app's browser pane) can stop its frames while document.visibilityState still says visible.
  EsKeepAwake: function (step) {
    var at = 0;
    EsWs.wake = function () {
      var now = Date.now();
      if (now - at < 1000) return;
      at = now;
      {{{ makeDynCall('v', 'step') }}}();
    };
  },

  EsWsClose: function (id) {
    var s = EsWs.sockets[id];
    if (!s) return;
    delete EsWs.sockets[id];
    s.queue = []; s.held = [];
    try { if (s.ws && s.ws.readyState < 2) s.ws.close(1000); } catch (e) { }
  }
};

autoAddDeps(EsWebSocketLib, '$EsWs');
mergeInto(LibraryManager.library, EsWebSocketLib);
