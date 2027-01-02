(function () {
  var Site = window.Site = {};

  function call(path, options) {
    options = options || {};
    var init = { method: options.method || 'GET', credentials: 'same-origin', cache: 'no-store', headers: {} };
    if (init.method !== 'GET') init.headers['X-Site-Request'] = '1';
    if (options.json !== undefined) { init.headers['Content-Type'] = 'application/json'; init.body = JSON.stringify(options.json); }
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

  var mePromise = null, KEEP = 120000;
  function kept() { try { return JSON.parse(sessionStorage.getItem('es_me')); } catch (e) { return null; } }
  function keep(me) {
    try {
      if (me) sessionStorage.setItem('es_me', JSON.stringify({ at: Date.now(), me: { name: me.name, links: me.links } }));
      else sessionStorage.removeItem('es_me');
    } catch (e) {  }
    return me;
  }
  Site.me = function () {
    if (!Site.maybeSignedIn()) { keep(null); return (mePromise = Promise.resolve(null)); }
    if (mePromise) return mePromise;
    var last = kept();
    if (last && last.me && Date.now() - last.at < KEEP) return (mePromise = Promise.resolve(last.me));
    return (mePromise = Site.request('/api/v1/site/me')
      .then(function (r) { return r.ok ? r.json().then(keep) : r.status === 429 && last ? last.me : keep(null); })
      .catch(function () { return last ? last.me : null; }));
  };

  Site.forget = function () { mePromise = Promise.resolve(keep(null)); who(null); };

  Site.signIn = function (username, password) {
    return call('/api/v1/site/login', { method: 'POST', json: { username: username, password: password } }).then(function (r) {
      if (r.ok) return r.json().then(function (me) { mePromise = Promise.resolve(keep(me)); who(me); return { me: me }; });
      if (r.status === 429) return { error: 'Too many tries. Wait a minute and try again.' };
      if (r.status === 401) return { error: 'That name or password is not right.' };
      return { error: 'Signing in failed (' + r.status + '). Try again later.' };
    }).catch(function () { return { error: 'The server did not answer. Try again later.' }; });
  };

  Site.signOut = function () {
    return call('/api/v1/site/logout', { method: 'POST' }).catch(function () { }).then(function () { mePromise = Promise.resolve(keep(null)); who(null); });
  };

  Site.el = function (tag, className, text) {
    var e = document.createElement(tag);
    if (className) e.className = className;
    if (text !== undefined && text !== null) e.textContent = text;
    return e;
  };
  var el = Site.el;

  Site.json = function (path, options) {
    return fetch(path, options).then(function (r) { if (!r.ok) throw new Error(path + ' ' + r.status); return r.json(); });
  };

  Site.date = function (seconds, short) {
    return new Date(seconds * 1000).toLocaleDateString(undefined, { year: 'numeric', month: short ? 'short' : 'long', day: 'numeric' });
  };

  Site.picture = function (file, sheet, rect, scale, className) {
    var p = el('span', 'pixels' + (className ? ' ' + className : ''));
    p.setAttribute('aria-hidden', 'true');
    if (!rect) return p;
    p.style.width = rect[2] * scale + 'px';
    p.style.height = rect[3] * scale + 'px';
    p.style.backgroundImage = 'url("/game/' + file + '")';
    p.style.backgroundSize = sheet[0] * scale + 'px ' + sheet[1] * scale + 'px';
    p.style.backgroundPosition = -rect[0] * scale + 'px ' + -rect[1] * scale + 'px';
    return p;
  };

  Site.newsImage = function (image) {
    return /^\/news-images\/[0-9]{1,9}-[0-9a-f]{16}\.(png|jpg)$/.test(image || '') ? '/news/images/' + image.substring('/news-images/'.length) : null;
  };

  var HEADING = /^(added|changed|fixed|known|other|removed|improved|new)\b[^.!?:]{0,28}$/i;
  Site.prose = function (text) {
    var box = el('div', 'prose'), list = null, headed = false;
    (text || '').split(/\r?\n/).forEach(function (line) {
      var s = line.trim(), item = s.replace(/^[-*\u2022\u2013]\s*/, '');
      if (!s) { if (!headed) list = null; return; }
      if (HEADING.test(s)) {
        box.appendChild(el('h3', null, s === s.toUpperCase() ? s[0] + s.substring(1).toLowerCase() : s));
        list = null; headed = true;
      } else if (headed || item !== s) {
        if (!list) { list = el('ul'); box.appendChild(list); }
        list.appendChild(el('li', null, item));
      } else {
        list = null;
        box.appendChild(el('p', null, s));
      }
    });
    return box;
  };
  Site.digest = function (prose) {
    var order = [], counts = {};
    prose.querySelectorAll('h3 + ul').forEach(function (list) {
      var word = list.previousSibling.textContent.split(' ')[0].toLowerCase();
      if (!counts[word]) { counts[word] = 0; order.push(word); }
      counts[word] += list.children.length;
    });
    if (order.length) return order.map(function (w) { return counts[w] + ' ' + (w === 'known' ? 'known issue' + (counts[w] === 1 ? '' : 's') : w); }).join(', ');
    var first = prose.querySelector('p, li');
    return first ? (first.textContent.length > 150 ? first.textContent.substring(0, 147) + '…' : first.textContent) : '';
  };

  Site.countdown = function (end) {
    var hours = Math.floor((new Date(end) - Date.now()) / 3600000);
    if (hours < 0) return 'over';
    return hours < 48 ? hours + (hours === 1 ? ' hour left' : ' hours left') : Math.floor(hours / 24) + ' days left';
  };

  function who(me) {
    document.querySelectorAll('[data-account-link]').forEach(function (a) {
      a.querySelector('.label').textContent = me ? me.name : 'Sign in';
      a.title = me ? 'Your account' : 'Sign in with your game account';
    });
    document.querySelectorAll('[data-who]').forEach(function (list) {
      list.textContent = '';
      list.hidden = !me;
      if (!me) return;
      (Array.isArray(me.links) ? me.links : []).forEach(function (link) {
        if (!link || typeof link.text !== 'string' || typeof link.href !== 'string' || !/^\/(?![\/\\])/.test(link.href)) return;
        var item = el('li'), a = el('a', null, link.text);
        a.href = link.href;
        item.appendChild(a);
        list.appendChild(item);
      });
      var last = el('li'), out = el('button', 'link', 'Sign out');
      out.type = 'button';
      out.addEventListener('click', function () { Site.signOut().then(function () { location.href = '/'; }); });
      last.appendChild(out);
      list.appendChild(last);
    });
  }
  Site.me().then(who);

  var menu = document.querySelector('[data-menu]');
  if (menu) {
    var toggle = function (open) {
      document.body.classList.toggle('menu-open', open);
      menu.setAttribute('aria-expanded', open ? 'true' : 'false');
      menu.textContent = open ? 'Close' : 'Menu';
    };
    menu.addEventListener('click', function () { toggle(!document.body.classList.contains('menu-open')); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && document.body.classList.contains('menu-open')) { toggle(false); menu.focus(); } });
  }

  Site.published = Site.json('/site.json', { cache: 'no-store' }).catch(function () { return {}; });
  Site.published.then(function (s) {
    document.querySelectorAll('[data-field="version"]').forEach(function (v) { v.textContent = s.version || 'not published'; });
    document.querySelectorAll('[data-field="size"]').forEach(function (v) { if (s.launcherBytes) v.textContent = Math.round(s.launcherBytes / 1048576) + ' MB '; });
    if (s.play) {
      document.querySelectorAll('[data-play-link]').forEach(function (a) { a.hidden = false; });
      document.querySelectorAll('[data-play-none]').forEach(function (a) { a.hidden = true; });
    }
  });

  function field(name, value, state) {
    document.querySelectorAll('[data-field="' + name + '"]').forEach(function (cell) {
      cell.textContent = value;
      if (state !== undefined) { cell.classList.toggle('up', state === true); cell.classList.toggle('down', state === false); }
    });
  }
  function bar(name, up) {
    document.querySelectorAll('[data-bar="' + name + '"]').forEach(function (b) {
      b.classList.toggle('up', up === true);
      b.classList.toggle('down', up === false);
      b.querySelector('[data-value]').textContent = up === null ? '?' : up ? 'Up' : 'Down';
    });
  }
  function status() {
    Site.json('/status.json', { cache: 'no-store' }).then(function (s) {
      var n = s.online ? s.playersOnline : 0;
      field('players', n === null ? '?' : n);
      field('players-word', n === 1 ? 'player' : 'players');
      field('state', s.online ? 'Online' : 'Offline', s.online);
      field('world', s.world ? 'Up' : 'Down', s.world);
      field('account', s.account ? 'Up' : 'Down', s.account);
      field('checked', new Date(s.checkedAt).toLocaleTimeString());
      field('brief', s.online ? (n === null ? 'Online' : n + ' online') : 'Offline');
      bar('world', s.world); bar('account', s.account);
    }).catch(function () { field('state', 'No answer', false); field('brief', 'No answer'); bar('world', null); bar('account', null); });
  }
  status();
  setInterval(function () { if (!document.hidden) status(); }, 30000);

  Site.season = Promise.all([
    Site.json('/season.json', { cache: 'no-store' }).catch(function () { return null; }),
    Site.json('/game/season.json').catch(function () { return { seasons: [], missions: [] }; })
  ]).then(function (r) {
    var now = Date.now(), live = r[0], data = r[1];
    var runs = function (s) { return new Date(s.start) <= now && now < new Date(s.end); };
    var known = data.seasons.filter(function (s) { return live ? s.name === live.name : runs(s); })[0];
    if (live && !live.name) return null;
    if (!live && !known) return null;
    var season = live || known;
    return {
      name: season.name, start: season.start, end: season.end, pass: live ? live.pass : null, passEnd: live ? live.passEnd : null, passes: known ? known.passes : [], sheet: data.sheet,
      missions: data.missions || []
    };
  }).catch(function () { return null; });
  Site.season.then(function (s) {
    document.querySelectorAll('[data-bar="season"]').forEach(function (b) {
      if (!s) { b.querySelector('[data-value]').textContent = 'none'; return; }
      var from = new Date(s.start), to = new Date(s.end);
      b.querySelector('[data-name]').textContent = s.name;
      b.querySelector('[data-value]').textContent = Site.countdown(s.end);
      b.querySelector('.fill').style.width = Math.min(100, Math.max(0, 100 * (Date.now() - from) / (to - from))) + '%';
    });
  });

  var frame = document.querySelector('[data-minimap]');
  Site.wide = function () { return window.matchMedia('(min-width: 1040px)').matches; };
  Site.nexus = Site.json('/game/nexus.json').then(function (n) {
    var now = new Date(), day = (now.getUTCMonth() + 1) * 100 + now.getUTCDate();
    var from = n.snow.from[0] * 100 + n.snow.from[1], to = n.snow.to[0] * 100 + n.snow.to[1];
    var winter = from > to ? day >= from || day <= to : day >= from && day <= to;
    var map = winter ? n.winter : n.plain;
    return { winter: winter, map: map, tile: n.tile, piece: n.piece, mini: '/game/' + map.pictures + '-map.webp' };
  });
  Site.minimap = {
    view: frame && frame.querySelector('.view'),
    nexus: function (n, x, y, area) {
      if (!frame) return;
      var v = this.view, w = v.clientWidth || 270, h = v.clientHeight || 190;
      var scale = Math.max(1, Math.floor(w / n.map.width)), mw = n.map.width * scale, mh = n.map.height * scale;
      var left = mw <= w ? (w - mw) / 2 : Math.min(0, Math.max(w - mw, w / 2 - x * scale));
      var top = mh <= h ? (h - mh) / 2 : Math.min(0, Math.max(h - mh, h / 2 - y * scale));
      left = Math.round(left); top = Math.round(top);
      this.at = { left: left, top: top, scale: scale };
      var image = v.querySelector('img');
      if (!image || image.dataset.of !== n.mini) {
        v.textContent = '';
        image = el('img', 'pixels');
        image.alt = ''; image.src = n.mini; image.dataset.of = n.mini;
        v.appendChild(image);
        if (area) v.appendChild(el('span', 'here'));
      }
      image.style.cssText = 'left:' + left + 'px;top:' + top + 'px;width:' + mw + 'px;height:' + mh + 'px';
      var here = v.querySelector('.here');
      if (here && area) here.style.cssText = 'left:' + (left + area[0] * scale) + 'px;top:' + (top + area[1] * scale) + 'px;width:' + area[2] * scale + 'px;height:' + area[3] * scale + 'px';
    },
    show: function (file, sheet, rect) {
      if (!frame) return;
      var v = this.view, scale = Math.max(1, Math.floor(Math.min(v.clientWidth / rect[2], v.clientHeight / rect[3])));
      var p = Site.picture(file, sheet, rect, scale);
      p.style.left = Math.round((v.clientWidth - rect[2] * scale) / 2) + 'px';
      p.style.top = Math.round((v.clientHeight - rect[3] * scale) / 2) + 'px';
      v.textContent = '';
      v.appendChild(p);
    },
    empty: function () { if (frame) this.view.textContent = ''; },
    name: function (text) { if (frame) frame.querySelector('[data-place]').textContent = text; }
  };
  if (frame && !frame.hasAttribute('data-own')) {
    var drawn = function () { Site.nexus.then(function (n) { if (Site.wide() && !Site.minimap.view.firstChild) Site.minimap.nexus(n, n.map.spawn[0], n.map.spawn[1]); }).catch(function () { }); };
    drawn();
    window.matchMedia('(min-width: 1040px)').addEventListener('change', drawn);
  }
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
