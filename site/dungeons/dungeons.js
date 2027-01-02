(function () {
  var Site = window.Site, el = Site.el;
  var box = document.querySelector('[data-dungeons]'), find = document.querySelector('[data-find]'), found = document.querySelector('[data-found]');
  var levels = document.querySelector('[data-levels]');

  function row(d, data) {
    var a = el('article', 'dungeon');
    a.dataset.words = [d.name].concat(d.bosses.map(function (b) { return b[0]; })).join(' ').toLowerCase();
    a.appendChild(Site.picture('dungeons.webp', data.sheet, d.portal, d.portal[2] > 12 ? 2 : 4, 'gate'));
    var body = el('div');
    body.appendChild(el('h2', null, d.name));
    if (d.text) body.appendChild(el('p', 'say', d.text));
    if (d.bosses.length) {
      var boss = el('p', 'boss');
      boss.appendChild(el('em', null, d.bosses.map(function (b) { return b[0]; }).join(', ')));
      if (d.exalts) boss.appendChild(document.createTextNode('. A kill counts toward exalting ' + d.exalts.join(' and ') + '.'));
      body.appendChild(boss);
    }
    a.appendChild(body);
    var crew = el('div', 'crew');
    d.bosses.forEach(function (b) { var p = Site.picture('dungeons.webp', data.sheet, b[1], 3); p.title = b[0]; crew.appendChild(p); });
    a.appendChild(crew);
    var plan = el('div', 'plan');
    if (d.plan) plan.appendChild(Site.picture('plans.webp', data.plans, d.plan, d.plan[2] <= 60 && d.plan[3] <= 60 ? 2 : 1));
    a.appendChild(plan);
    if (d.plan) a.addEventListener('mouseenter', function () { Site.minimap.show('plans.webp', data.plans, d.plan); Site.minimap.name(d.name); });
    return a;
  }

  Site.json('/game/dungeons.json').then(function (data) {
    var tiers = {}, order = [];
    data.dungeons.forEach(function (d) {
      var t = d.difficulty ? Math.floor(d.difficulty) : 0;
      if (!tiers[t]) { tiers[t] = []; order.push(t); }
      tiers[t].push(d);
    });
    box.textContent = '';
    order.forEach(function (t) {
      var tier = el('section', 'tier'), head = el('header'), rows = el('div'), jump = el('a', null, t ? String(t) : '?');
      if (!t) jump.setAttribute('aria-label', 'No difficulty shown');
      tier.id = 'difficulty-' + (t || 'none');
      jump.href = '#' + tier.id;
      levels.appendChild(jump);
      head.appendChild(el('b', null, t ? String(t) : '?'));
      head.appendChild(el('span', null, t ? tiers[t].length + (tiers[t].length === 1 ? ' dungeon' : ' dungeons') : 'No difficulty shown'));
      tiers[t].forEach(function (d) { rows.appendChild(row(d, data)); });
      tier.appendChild(head);
      tier.appendChild(rows);
      box.appendChild(tier);
    });
    levels.hidden = false;
    box.addEventListener('mouseleave', function () {
      Site.nexus.then(function (n) { if (Site.wide()) { Site.minimap.nexus(n, n.map.spawn[0], n.map.spawn[1]); Site.minimap.name('The Nexus'); } }).catch(function () { });
    });
    document.querySelector('[data-count]').textContent = data.dungeons.length;
    var wanted = /^#difficulty-\w+$/.test(location.hash) && document.querySelector(location.hash);
    if (wanted) wanted.scrollIntoView();
    find.addEventListener('input', function () {
      var q = find.value.trim().toLowerCase(), hits = 0;
      box.querySelectorAll('.dungeon').forEach(function (a) { a.hidden = a.dataset.words.indexOf(q) < 0; if (!a.hidden) hits++; });
      box.querySelectorAll('.tier').forEach(function (s) { s.hidden = !s.querySelector('.dungeon:not([hidden])'); });
      if (box.getBoundingClientRect().top < 0) box.scrollIntoView({ behavior: 'instant' });
      found.textContent = !q ? '' : hits ? hits + ' of ' + data.dungeons.length : 'No dungeon or boss has "' + find.value.trim() + '" in its name.';
    });
  }).catch(function () { box.textContent = ''; box.appendChild(el('p', 'small', 'The dungeons could not be loaded.')); });
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
