(function () {
  var Site = window.Site, el = Site.el, ground = document.querySelector('[data-ground]');
  if (!ground) return;
  Site.nexus.then(function (n) {
    var map = el('div', 'map'), scale, x = n.map.spawn[0], y = n.map.spawn[1] - (ground.clientWidth < 700 ? 3.6 : 5), pieces = {}, tags = [];
    ground.textContent = '';
    ground.appendChild(map);
    function tag(at, text) { if (!at) return; var t = el('span', 'tag', text); map.appendChild(t); tags.push([t, at]); }
    tag([n.map.spawn[0], n.map.spawn[1] + 3], 'You arrive here');
    tag(n.map.portals && [n.map.portals[0], n.map.portals[1] - 3], 'To the Realm');

    function place() {
      var w = ground.clientWidth, h = ground.clientHeight, unit = n.tile * scale;
      var halfW = w / unit / 2, halfH = h / unit / 2;
      x = n.map.width > halfW * 2 ? Math.min(n.map.width - halfW, Math.max(halfW, x)) : n.map.width / 2;
      y = n.map.height > halfH * 2 ? Math.min(n.map.height - halfH, Math.max(halfH, y)) : n.map.height / 2;
      var left = Math.round(w / 2 - x * unit), top = Math.round(h / 2 - y * unit), side = n.piece * scale;
      map.style.transform = 'translate(' + left + 'px,' + top + 'px)';
      for (var r = Math.max(0, Math.floor((-top - 200) / side)); r * side < h - top + 200 && r * n.piece < n.map.height * n.tile; r++) {
        for (var c = Math.max(0, Math.floor((-left - 200) / side)); c * side < w - left + 200 && c * n.piece < n.map.width * n.tile; c++) {
          var key = r + '-' + c;
          if (!pieces[key]) {
            var img = pieces[key] = el('img', 'pixels');
            img.alt = ''; img.draggable = false; img.src = '/game/' + n.map.pictures + '-' + key + '.webp';
            img.style.position = 'absolute';
            map.insertBefore(img, map.firstChild);
          }
          var p = pieces[key].style;
          p.left = c * side + 'px'; p.top = r * side + 'px';
          p.width = Math.min(n.piece, n.map.width * n.tile - c * n.piece) * scale + 'px';
          p.height = Math.min(n.piece, n.map.height * n.tile - r * n.piece) * scale + 'px';
        }
      }
      tags.forEach(function (t) { t[0].style.left = (t[1][0] + 0.5) * unit + 'px'; t[0].style.top = (t[1][1] + 0.5) * unit + 'px'; });
      if (Site.wide()) Site.minimap.nexus(n, x, y, [x - halfW, y - halfH, halfW * 2, halfH * 2]);
    }
    function size() { scale = ground.clientWidth < 700 ? 1 : 2; place(); }
    size();
    window.addEventListener('resize', size);

    var from = null;
    ground.addEventListener('pointerdown', function (e) {
      if (e.button !== 0) return;
      from = { px: e.clientX, py: e.clientY, x: x, y: y };
      ground.setPointerCapture(e.pointerId);
    });
    ground.addEventListener('pointermove', function (e) {
      if (!from) return;
      x = from.x - (e.clientX - from.px) / (n.tile * scale);
      y = from.y - (e.clientY - from.py) / (n.tile * scale);
      place();
    });
    ['pointerup', 'pointercancel'].forEach(function (name) { ground.addEventListener(name, function () { from = null; }); });
    ground.addEventListener('keydown', function (e) {
      var step = { ArrowLeft: [-4, 0], ArrowRight: [4, 0], ArrowUp: [0, -4], ArrowDown: [0, 4] }[e.key];
      if (!step) return;
      e.preventDefault();
      x += step[0]; y += step[1];
      place();
    });
    var mini = Site.minimap.view, held = false;
    function point(e) {
      var box = mini.getBoundingClientRect(), at = Site.minimap.at;
      x = (e.clientX - box.left - mini.clientLeft - at.left) / at.scale;
      y = (e.clientY - box.top - mini.clientTop - at.top) / at.scale;
      place();
    }
    if (mini) {
      mini.style.cursor = 'crosshair';
      mini.addEventListener('pointerdown', function (e) { held = true; mini.setPointerCapture(e.pointerId); point(e); });
      mini.addEventListener('pointermove', function (e) { if (held) point(e); });
      ['pointerup', 'pointercancel'].forEach(function (name) { mini.addEventListener(name, function () { held = false; }); });
    }
  }).catch(function () { });
})();

(function () {
  var Site = window.Site, el = Site.el, list = document.querySelector('[data-classes]');
  if (!list) return;
  Site.json('/game/classes.json').then(function (d) {
    d.classes.sort(function (a, b) { return a.name.localeCompare(b.name); });
    d.classes.forEach(function (c) {
      var item = el('li');
      item.title = c.text;
      item.appendChild(Site.picture('classes.webp', d.sheet, c.picture, 4));
      item.appendChild(el('h3', null, c.name));
      item.appendChild(el('p', null, c.gear.slice(0, 2).join(', ').toLowerCase()));
      list.appendChild(item);
    });
    document.querySelectorAll('[data-class-count]').forEach(function (n) { n.textContent = d.classes.length; });
  }).catch(function () { list.closest('section').hidden = true; });
})();

(function () {
  var Site = window.Site, el = Site.el, atlas = document.querySelector('[data-atlas]');
  if (!atlas) return;
  var lives = document.querySelector('[data-lives]'), pick = document.querySelector('[data-biome-pick]');
  Site.json('/game/realm.json').then(function (d) {
    var buttons = [];
    function show(b) {
      buttons.forEach(function (o) { o.setAttribute('aria-pressed', o.dataset.biome === b.name ? 'true' : 'false'); });
      pick.value = b.name;
      lives.querySelector('h3').textContent = b.name;
      var list = lives.querySelector('ul');
      list.textContent = '';
      b.lives.forEach(function (l) {
        var item = el('li'), stand = el('span', 'stand');
        stand.appendChild(Site.picture('realm-enemies.webp', d.sheet, l[1], l[1][3] > 16 || l[1][2] > 16 ? 1 : 3));
        item.appendChild(stand);
        item.appendChild(el('span', null, l[0]));
        list.appendChild(item);
      });
    }
    d.biomes.forEach(function (b) {
      var button = el('button', null, b.name);
      button.type = 'button';
      button.dataset.biome = b.name;
      button.style.left = b.x + '%'; button.style.top = b.y + '%';
      button.addEventListener('click', function () { show(b); });
      atlas.appendChild(button);
      buttons.push(button);
      var option = el('option', null, b.name);
      option.value = b.name;
      pick.appendChild(option);
    });
    pick.addEventListener('change', function () { show(d.biomes.filter(function (b) { return b.name === pick.value; })[0]); });
    document.querySelectorAll('[data-realm-size]').forEach(function (n) { n.textContent = d.tiles.toLocaleString(); });
    document.querySelectorAll('[data-biome-count]').forEach(function (n) { n.textContent = d.biomes.length; });
    show(d.biomes.filter(function (b) { return b.name === 'Beach'; })[0] || d.biomes[0]);
  }).catch(function () { lives.hidden = true; });
})();

(function () {
  var shots = Array.prototype.slice.call(document.querySelectorAll('[data-shot]'));
  var box = document.querySelector('[data-lightbox]');
  if (!shots.length || !box) return;
  var picture = box.querySelector('img'), caption = box.querySelector('[data-lightbox-caption]'), at = 0;
  function show(i) {
    at = (i + shots.length) % shots.length;
    picture.src = shots[at].getAttribute('data-shot');
    picture.alt = shots[at].querySelector('img').alt;
    caption.textContent = shots[at].getAttribute('data-caption') + ' (' + (at + 1) + ' of ' + shots.length + ')';
  }
  shots.forEach(function (shot, i) { shot.addEventListener('click', function () { show(i); box.showModal(); }); });
  box.querySelector('[data-lightbox-prev]').addEventListener('click', function () { show(at - 1); });
  box.querySelector('[data-lightbox-next]').addEventListener('click', function () { show(at + 1); });
  box.querySelector('[data-lightbox-close]').addEventListener('click', function () { box.close(); });
  box.addEventListener('close', function () { shots[at].focus(); });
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
  var Site = window.Site, el = Site.el, list = document.querySelector('[data-latest-news]');
  if (!list) return;
  Site.json('/api/v1/site/news?page=1', { cache: 'no-store' }).then(function (page) {
    list.textContent = '';
    if (!page.items.length) { list.appendChild(el('li', 'small', 'No news yet.')); return; }
    page.items.slice(0, 4).forEach(function (n) {
      var item = el('li'), name = el('h3'), link = el('a', null, n.title);
      link.href = '/updates/#news-' + n.id;
      item.appendChild(el('time', null, Site.date(n.date, true)));
      name.appendChild(link);
      item.appendChild(name);
      list.appendChild(item);
    });
  }).catch(function () { list.textContent = ''; list.appendChild(el('li', 'small', 'The news could not be loaded.')); });

  var box = document.querySelector('[data-season-box]');
  Site.season.then(function (s) {
    if (!s) { box.hidden = true; return; }
    box.querySelector('h2').textContent = s.name;
    box.querySelector('[data-season-end]').textContent = 'Ends ' + Site.date(new Date(s.end) / 1000) + ', ' + Site.countdown(s.end) + '.';
    var prizes = box.querySelector('[data-season-prizes]'), first = s.passes.filter(function (p) { return new Date(p.end) > Date.now(); })[0];
    if (!first) return;
    first.steps.filter(function (step) { return step[2].length; }).slice(0, 12).forEach(function (step) {
      var slot = el('span', 'slot');
      slot.appendChild(Site.picture('season.webp', s.sheet, step[2][0][2], step[2][0][2][3] > 8 ? 2 : 4));
      slot.title = step[2][0][0];
      prizes.appendChild(slot);
    });
  });
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
