(function () {
  var Site = window.Site = {};

  function call(path, options) {
    options = options || {};
    var init = { method: options.method || 'GET', credentials: 'same-origin', cache: 'no-store', headers: {} };
    if (init.method !== 'GET') init.headers['X-Site-Request'] = '1';
    if (options.json !== undefined) { init.headers['Content-Type'] = 'application/json'; init.body = JSON.stringify(options.json); }
    else if (options.body !== undefined) { init.headers['Content-Type'] = options.type || 'application/octet-stream'; init.body = options.body; }
    return fetch(path, init);
  }

  var refreshing = null;
  function refresh() {
    if (refreshing) return refreshing;
    var work = function () {
      return call('/api/v1/site/me').then(function (me) {
        if (me.ok) return true;
        return call('/api/v1/site/refresh', { method: 'POST' }).then(function (r) { return r.ok; });
      });
    };
    refreshing = (navigator.locks && navigator.locks.request ? navigator.locks.request('es-site-refresh', work) : work())
      .catch(function () { return false; })
      .then(function (ok) { refreshing = null; return ok; });
    return refreshing;
  }

  Site.request = function (path, options) {
    return call(path, options).then(function (reply) {
      if (reply.status !== 401) return reply;
      return refresh().then(function (ok) { return ok ? call(path, options) : reply; });
    });
  };

  Site.maybeSignedIn = function () { return /(?:^|;\s*)es_signed=1/.test(document.cookie); };

  var mePromise = null;
  Site.me = function (again) {
    if (!Site.maybeSignedIn()) return (mePromise = Promise.resolve(null));
    if (!mePromise || again) {
      mePromise = Site.request('/api/v1/site/me')
        .then(function (r) { return r.ok ? r.json() : null; })
        .catch(function () { return null; });
    }
    return mePromise;
  };

  Site.signIn = function (username, password) {
    return call('/api/v1/site/login', { method: 'POST', json: { username: username, password: password } }).then(function (r) {
      if (r.ok) return r.json().then(function (me) { mePromise = Promise.resolve(me); header(me); return { me: me }; });
      if (r.status === 429) return { error: 'Too many tries. Wait a minute and try again.' };
      if (r.status === 401) return { error: 'That name or password is not right.' };
      return { error: 'Signing in failed (' + r.status + '). Try again later.' };
    }).catch(function () { return { error: 'The server did not answer. Try again later.' }; });
  };

  Site.signOut = function () {
    return call('/api/v1/site/logout', { method: 'POST' }).catch(function () { }).then(function () {
      mePromise = Promise.resolve(null);
      header(null);
    });
  };

  Site.el = function (tag, className, text) {
    var e = document.createElement(tag);
    if (className) e.className = className;
    if (text !== undefined && text !== null) e.textContent = text;
    return e;
  };

  Site.date = function (seconds) {
    return new Date(seconds * 1000).toLocaleDateString(undefined, { year: 'numeric', month: 'long', day: 'numeric' });
  };

  Site.newsImage = function (image) {
    return /^\/news-images\/[0-9]{1,9}-[0-9a-f]{16}\.(png|jpg)$/.test(image || '') ? '/news/images/' + image.substring('/news-images/'.length) : null;
  };

  function header(me) {
    document.querySelectorAll('[data-account-link]').forEach(function (a) {
      a.textContent = me ? me.name : 'Sign in';
      a.title = me ? 'Your account' : 'Sign in with your game account';
    });
    document.querySelectorAll('[data-sign-out]').forEach(function (b) { b.hidden = !me; });
    document.body.classList.toggle('signed-in', !!me);
    document.body.classList.toggle('admin', !!(me && me.admin));
  }
  document.querySelectorAll('[data-sign-out]').forEach(function (b) {
    b.addEventListener('click', function () { Site.signOut().then(function () { location.href = '/'; }); });
  });
  Site.me().then(header);

  var menu = document.querySelector('[data-menu]');
  if (menu) menu.addEventListener('click', function () {
    var open = document.body.classList.toggle('menu-open');
    menu.setAttribute('aria-expanded', open ? 'true' : 'false');
  });
})();

(function () {
  var play = document.querySelectorAll('[data-play-link]');
  var version = document.querySelector('[data-field="version"]');
  fetch('/site.json', { cache: 'no-store' })
    .then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); })
    .then(function (s) {
      if (s.version && version) version.textContent = s.version;
      if (s.play) play.forEach(function (a) { a.hidden = false; });
    })
    .catch(function () { });
})();

(function () {
  var line = document.querySelector('[data-status]');
  if (!line) return;
  var text = line.querySelector('[data-status-text]');
  function field(name, value, state) {
    var cell = document.querySelector('[data-field="' + name + '"]');
    if (!cell) return;
    cell.textContent = value;
    if (state !== undefined) cell.className = state;
  }
  function show(state, message) {
    line.className = 'status ' + state;
    text.textContent = message;
  }
  function refresh() {
    fetch('/status.json', { cache: 'no-store' })
      .then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); })
      .then(function (s) {
        var players = s.playersOnline == null ? '?' : s.playersOnline;
        if (s.online) show('up', 'Online · ' + players + (players === 1 ? ' player' : ' players'));
        else show('down', 'Offline right now');
        field('players', s.online ? players : '0');
        field('world', s.world ? 'Up' : 'Down', s.world ? 'up' : 'down');
        field('account', s.account ? 'Up' : 'Down', s.account ? 'up' : 'down');
        field('checked', new Date(s.checkedAt).toLocaleTimeString());
      })
      .catch(function () { show('down', 'Status unavailable'); });
  }
  refresh();
  setInterval(refresh, 30000);
})();

(function () {
  var shots = Array.prototype.slice.call(document.querySelectorAll('[data-shot]'));
  var box = document.querySelector('[data-lightbox]');
  if (!shots.length || !box) return;
  var picture = box.querySelector('img');
  var caption = box.querySelector('[data-lightbox-caption]');
  var at = 0;
  function show(i) {
    at = (i + shots.length) % shots.length;
    picture.src = shots[at].getAttribute('data-shot');
    picture.alt = shots[at].querySelector('img').alt;
    caption.textContent = shots[at].getAttribute('data-caption') + '  ·  ' + (at + 1) + ' / ' + shots.length;
  }
  shots.forEach(function (shot, i) {
    shot.addEventListener('click', function () { show(i); box.showModal(); });
  });
  box.querySelector('[data-lightbox-prev]').addEventListener('click', function () { show(at - 1); });
  box.querySelector('[data-lightbox-next]').addEventListener('click', function () { show(at + 1); });
  box.querySelector('[data-lightbox-close]').addEventListener('click', function () { box.close(); });
  box.addEventListener('click', function (e) { if (e.target === box) box.close(); });
  box.addEventListener('keydown', function (e) {
    if (e.key === 'ArrowLeft') show(at - 1);
    else if (e.key === 'ArrowRight') show(at + 1);
  });
  var startX = null;
  box.addEventListener('touchstart', function (e) { startX = e.touches[0].clientX; }, { passive: true });
  box.addEventListener('touchend', function (e) {
    if (startX === null) return;
    var dx = e.changedTouches[0].clientX - startX;
    if (Math.abs(dx) > 40) show(at + (dx < 0 ? 1 : -1));
    startX = null;
  });
})();

(function () {
  var list = document.querySelector('[data-latest-news]');
  if (!list) return;
  fetch('/api/v1/site/news?page=1', { cache: 'no-store' })
    .then(function (r) { if (!r.ok) throw new Error(); return r.json(); })
    .then(function (page) {
      list.textContent = '';
      if (!page.items.length) { list.appendChild(window.Site.el('p', 'small', 'No news yet.')); return; }
      page.items.slice(0, 3).forEach(function (n) {
        var card = window.Site.el('a', 'news-card');
        card.href = '/updates/#news-' + n.id;
        var image = window.Site.newsImage(n.image);
        if (image) { var img = window.Site.el('img'); img.src = image; img.alt = ''; img.loading = 'lazy'; card.appendChild(img); }
        var body = window.Site.el('div', 'body');
        body.appendChild(window.Site.el('time', 'date', window.Site.date(n.date)));
        body.appendChild(window.Site.el('h3', null, n.title));
        body.appendChild(window.Site.el('p', null, n.text.length > 160 ? n.text.substring(0, 157) + '…' : n.text));
        card.appendChild(body);
        list.appendChild(card);
      });
    })
    .catch(function () { list.textContent = ''; list.appendChild(window.Site.el('p', 'small', 'The news could not be loaded.')); });
})();
// Last modified by raymond at 6:35 PM EST December 17th, 2026
