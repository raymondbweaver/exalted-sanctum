// The browser player's store of plugin content (batch 58, docs/PLUGINS-SYNC.md; Game/Web/WebContent.cs): files by their SHA-256 and the
// server's last list, in the page's IndexedDB, which a reload keeps. The game asks (EsContentAsk) and looks each frame whether the answer
// is in; nothing here calls into the game. It checks what comes out by its hash, so nothing here has to be trusted. Where the browser gives
// no IndexedDB (a private window), a file is held for as long as the page is open.
var EsContentLib = {
  $EsContent: {
    asks: {}, next: 1, held: {}, urls: {}, db: null, waiting: null,

    // then(db), or then(null) without one
    open: function (then) {
      if (EsContent.db) { then(EsContent.db); return; }
      if (EsContent.waiting) { EsContent.waiting.push(then); return; }
      EsContent.waiting = [then];
      var done = function (db) {
        var list = EsContent.waiting; EsContent.waiting = null; EsContent.db = db;
        if (db) db.onclose = db.onversionchange = function () { try { db.close(); } catch (e) { } EsContent.db = null; };
        for (var i = 0; i < list.length; i++) list[i](db);
      };
      try {
        var r = window.indexedDB.open('es-plugin-content', 1);
        r.onupgradeneeded = function () { r.result.createObjectStore('files'); };
        r.onsuccess = function () { done(r.result); };
        r.onerror = function () { done(null); };
        r.onblocked = function () { done(null); };
      } catch (e) { done(null); }
    },

    get: function (key, then) {
      if (EsContent.held[key]) { then(EsContent.held[key]); return; }
      EsContent.open(function (db) {
        if (!db) { then(null); return; }
        try {
          var r = db.transaction('files').objectStore('files').get(key);
          r.onsuccess = function () { then(r.result && r.result.bytes ? new Uint8Array(r.result.bytes) : null); };
          r.onerror = function () { then(null); };
        } catch (e) { then(null); }
      });
    }
  },

  // starts reading a file; the answer is EsContentSize's
  EsContentAsk: function (keyPtr) {
    var id = EsContent.next++, ask = EsContent.asks[id] = { done: false, bytes: null };
    EsContent.get(UTF8ToString(keyPtr), function (bytes) { ask.bytes = bytes; ask.done = true; });
    return id;
  },

  // -2 still reading, -1 not there, else its length
  EsContentSize: function (id) {
    var ask = EsContent.asks[id];
    if (!ask) return -1;
    if (!ask.done) return -2;
    if (!ask.bytes) { delete EsContent.asks[id]; return -1; }
    return ask.bytes.length;
  },

  EsContentTake: function (id, ptr, length) {
    var ask = EsContent.asks[id];
    delete EsContent.asks[id];
    if (!ask || !ask.bytes || ask.bytes.length !== length) return 0;
    HEAPU8.set(ask.bytes, ptr);
    return 1;
  },

  EsContentPut: function (keyPtr, ptr, length) {
    var key = UTF8ToString(keyPtr), bytes = HEAPU8.slice(ptr, ptr + length);
    EsContent.held[key] = bytes; // until the store has it
    EsContent.open(function (db) {
      if (!db) return;
      try {
        var t = db.transaction('files', 'readwrite');
        t.objectStore('files').put({ bytes: bytes.buffer, at: Date.now() }, key);
        t.oncomplete = function () { if (EsContent.held[key] === bytes) delete EsContent.held[key]; };
      } catch (e) { } // full or refused: it stays held
    });
  },

  // forgets the files the list (keys with a comma between) does not name, unwritten for days
  EsContentPrune: function (keysPtr, days) {
    var named = {}, keys = UTF8ToString(keysPtr).split(',');
    for (var i = 0; i < keys.length; i++) named[keys[i]] = true;
    EsContent.open(function (db) {
      if (!db) return;
      try {
        var before = Date.now() - days * 86400000;
        var r = db.transaction('files', 'readwrite').objectStore('files').openCursor();
        r.onsuccess = function () {
          var c = r.result;
          if (!c) return;
          if (!named[c.key] && !(c.value && c.value.at > before)) c.delete();
          c.continue();
        };
      } catch (e) { }
    });
  },

  // a sound as an address the browser's decoder takes; asked for as a file, and given back with EsContentFreeUrl
  EsContentUrl: function (id) {
    var ask = EsContent.asks[id], text = '';
    delete EsContent.asks[id];
    if (ask && ask.bytes) text = URL.createObjectURL(new Blob([ask.bytes]));
    var size = lengthBytesUTF8(text) + 1, buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  EsContentFreeUrl: function (urlPtr) { URL.revokeObjectURL(UTF8ToString(urlPtr)); }
};

autoAddDeps(EsContentLib, '$EsContent');
mergeInto(LibraryManager.library, EsContentLib);
