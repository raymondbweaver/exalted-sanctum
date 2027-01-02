(function () {
  var Site = window.Site, el = Site.el;
  var STAT_NAMES = ['HP', 'MP', 'ATT', 'DEF', 'SPD', 'VIT', 'WIS', 'DEX'];
  var RARITIES = ['Common', 'Uncommon', 'Rare', 'Legendary', 'Divine'];
  var game = null, data = null, said = {};
  var totals = {};

  var signIn = document.querySelector('[data-sign-in]');
  var loading = document.querySelector('[data-loading]');
  var view = document.querySelector('[data-account]');
  var tooltip = document.querySelector('[data-tooltip]');

  function sprite(index, size, className) {
    var s = el('span', 'sprite' + (className ? ' ' + className : ''));
    s.setAttribute('aria-hidden', 'true');
    if (index === null || index === undefined || !game) return s;
    var columns = game.columns;
    s.style.width = size + 'px';
    s.style.height = size + 'px';
    s.style.backgroundSize = (columns * size) + 'px auto';
    s.style.backgroundPosition = (-(index % columns) * size) + 'px ' + (-Math.floor(index / columns) * size) + 'px';
    return s;
  }

  function item(type) { return game.items[type] || null; }
  function tierText(info) { return !info || info.t === undefined ? '' : info.t === 'UT' ? 'UT' : 'T' + info.t; }

  function count(type, place, n) {
    if (type < 0) return;
    var t = totals[type] || (totals[type] = { count: 0, places: {} });
    t.count += n;
    t.places[place] = (t.places[place] || 0) + n;
  }

  function slot(type, place, options) {
    options = options || {};
    var info = type >= 0 ? item(type) : null;
    var s = el('span', 'slot' + (type < 0 ? ' empty' : '') + (options.small ? ' small' : ''));
    if (type < 0) { s.setAttribute('aria-hidden', 'true'); return s; }
    var n = options.count || 1;
    count(type, place, n);
    s.tabIndex = 0;
    s.dataset.type = type;
    s.dataset.name = (info ? info.n : 'Unknown item ' + type).toLowerCase();
    if (options.note) s.dataset.note = options.note;
    s.setAttribute('aria-label', info ? info.n : 'Unknown item ' + type);
    s.appendChild(sprite(info ? info.x : null, options.small ? 24 : 32));
    var tier = tierText(info);
    if (tier) s.appendChild(el('span', 'tier-tag ' + (tier === 'UT' ? 'ut' : 'tiered'), tier));
    if (n > 1) s.appendChild(el('span', 'qty', String(n)));
    return s;
  }

  var texts = null;
  function loadTexts(target) {
    if (texts) return;
    texts = Site.json('/game/item-text.json').then(function (t) { said = t; if (!tooltip.hidden && target === shownFor) showTip(target); }).catch(function () { });
  }
  var shownFor = null;
  function showTip(target) {
    shownFor = target;
    loadTexts(target);
    var type = Number.parseInt(target.dataset.type, 10);
    var info = item(type), more = said[type] || {};
    tooltip.textContent = '';
    var head = el('div', 'tip-head');
    head.appendChild(el('strong', null, info ? info.n : 'Unknown item'));
    var tier = tierText(info);
    if (tier) head.appendChild(el('span', 'tier-tag ' + (tier === 'UT' ? 'ut' : 'tiered'), tier));
    tooltip.appendChild(head);
    if (more.e) tooltip.appendChild(el('p', 'tip-bonus', 'On equip: ' + more.e.join(', ')));
    if (more.d) tooltip.appendChild(el('p', 'tip-text', more.d));
    var facts = [];
    if (more.sb) facts.push('Soulbound');
    if (more.fb) facts.push('Fame bonus ' + more.fb + '%');
    if (more.fp) facts.push('Feed power ' + more.fp);
    if (target.dataset.note) facts.push(target.dataset.note);
    var t = totals[type];
    if (t && t.count > 1) facts.push('You have ' + t.count);
    if (facts.length) tooltip.appendChild(el('p', 'tip-facts', facts.join(', ')));
    tooltip.hidden = false;
    var r = target.getBoundingClientRect();
    var w = tooltip.offsetWidth, h = tooltip.offsetHeight;
    var x = Math.min(Math.max(8, r.left + r.width / 2 - w / 2), window.innerWidth - w - 8);
    var y = r.top - h - 8 < 8 ? r.bottom + 8 : r.top - h - 8;
    tooltip.style.left = (x + window.scrollX) + 'px';
    tooltip.style.top = (y + window.scrollY) + 'px';
  }
  function hideTip() { tooltip.hidden = true; }
  document.addEventListener('mouseover', function (e) { var s = e.target.closest && e.target.closest('.slot[data-type]'); if (s) showTip(s); else hideTip(); });
  document.addEventListener('focusin', function (e) { var s = e.target.closest && e.target.closest('.slot[data-type]'); if (s) showTip(s); else hideTip(); });
  document.addEventListener('click', function (e) { var s = e.target.closest && e.target.closest('.slot[data-type]'); if (s) showTip(s); else hideTip(); });
  document.addEventListener('scroll', hideTip, { passive: true });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape') hideTip(); });

  function row(types, place, className, options) {
    var r = el('div', 'slots ' + (className || ''));
    types.forEach(function (t) { r.appendChild(slot(t, place, options)); });
    return r;
  }

  function quickSlots(text) {
    return (text || '').split(',').filter(function (p) { return p.indexOf(':') > 0; }).slice(0, 3).map(function (p) {
      var parts = p.split(':');
      return { type: Number.parseInt(parts[0], 10), count: Number.parseInt(parts[1], 10) || 0 };
    });
  }

  function petById(id) { return data.pets.filter(function (p) { return p.id === id; })[0] || null; }
  function petName(p) {
    var skin = game.skins[p.skin], form = game.pets[p.type];
    return p.name || (skin && skin.n) || (form && form.n) || 'Pet';
  }
  function petSprite(p, size) {
    var skin = game.skins[p.skin], form = game.pets[p.type];
    return sprite(skin && skin.x !== null ? skin.x : form ? form.x : null, size, 'pet-sprite');
  }

  function character(c) {
    var info = game.classes[c.class] || { n: 'Class ' + c.class, x: null, max: [] };
    var place = info.n + ' ' + c.level;
    var card = el('article', 'char card');
    card.dataset.box = '1';
    var head = el('header');
    head.appendChild(sprite(info.x, 48, 'class-sprite'));
    var title = el('div', 'title');
    title.appendChild(el('h3', null, info.n));
    var maxed = 0;
    c.stats.forEach(function (v, i) { if (info.max[i] > 0 && v >= info.max[i]) maxed++; });
    title.appendChild(el('p', 'small', 'Level ' + c.level + ', ' + c.fame.toLocaleString() + ' fame'));
    head.appendChild(title);
    head.appendChild(el('span', 'maxed' + (maxed === 8 ? ' all' : ''), maxed + '/8'));
    card.appendChild(head);

    var stats = el('dl', 'stats');
    STAT_NAMES.forEach(function (name, i) {
      var v = c.stats[i], max = info.max[i];
      var d = el('div', max > 0 && v >= max ? 'max' : '');
      d.title = max > 0 ? name + ' ' + v + ' of ' + max + (v >= max ? ' (maxed)' : ' (' + (max - v) + ' to go)') : name + ' ' + v;
      d.appendChild(el('dt', null, name));
      d.appendChild(el('dd', null, v === undefined ? '–' : String(v)));
      stats.appendChild(d);
    });
    card.appendChild(stats);

    card.appendChild(el('h4', null, 'Equipment'));
    card.appendChild(row(c.items.slice(0, 4), place, 'equip'));
    card.appendChild(el('h4', null, 'Inventory'));
    card.appendChild(row(c.items.slice(4, 12), place));
    if (c.backpackSlots > 0) {
      card.appendChild(el('h4', null, 'Backpack'));
      var pack = c.items.slice(12, 12 + c.backpackSlots);
      while (pack.length < c.backpackSlots) pack.push(-1);
      card.appendChild(row(pack, place));
    }
    var quick = quickSlots(c.quickSlots);
    var pet = c.pet ? petById(c.pet) : null;
    if (quick.length || pet) {
      var foot = el('div', 'char-foot');
      if (quick.length) {
        var q = el('div');
        q.appendChild(el('h4', null, 'Quick slots'));
        var qr = el('div', 'slots');
        quick.forEach(function (s) { qr.appendChild(s.type >= 0 && s.count > 0 ? slot(s.type, place, { count: s.count }) : slot(-1)); });
        q.appendChild(qr);
        foot.appendChild(q);
      }
      if (pet) {
        var p = el('div', 'char-pet');
        p.appendChild(el('h4', null, 'Pet'));
        var pr = el('div', 'pet-line');
        pr.appendChild(petSprite(pet, 32));
        pr.appendChild(el('span', null, petName(pet)));
        p.appendChild(pr);
        foot.appendChild(p);
      }
      card.appendChild(foot);
    }
    if (c.location) card.appendChild(el('p', 'small where', 'Last in ' + c.location));
    return card;
  }

  function chest(ch, i) {
    var box = el('div', 'chest card');
    box.dataset.box = '1';
    box.appendChild(el('span', 'chest-no', String(i + 1)));
    var items = ch.items.slice(0, 8);
    while (items.length < 8) items.push(-1);
    box.appendChild(row(items, 'Vault chest ' + (i + 1), 'grid4', { small: true }));
    return box;
  }

  function pet(p) {
    var card = el('article', 'pet card');
    card.dataset.box = '1';
    var head = el('header');
    head.appendChild(petSprite(p, 48));
    var title = el('div', 'title');
    title.appendChild(el('h3', null, petName(p)));
    var form = game.pets[p.type];
    title.appendChild(el('p', 'small', (RARITIES[p.rarity] || 'Rarity ' + p.rarity) + (form && form.f ? ' ' + form.f.toLowerCase() : '')));
    head.appendChild(title);
    card.appendChild(head);
    var list = el('ul', 'abilities');
    p.abilities.forEach(function (a, i) {
      if (!a && i > 0 && !p.levels[i]) return;
      var li = el('li');
      li.appendChild(el('span', null, game.abilities[a] || ('Ability ' + a)));
      li.appendChild(el('span', 'lvl' + (p.levels[i] >= p.maxLevel ? ' max' : ''), p.levels[i] + ' / ' + p.maxLevel));
      list.appendChild(li);
    });
    card.appendChild(list);
    if (p.items.some(function (t) { return t >= 0; })) {
      card.appendChild(el('h4', null, 'Saddlebag'));
      card.appendChild(row(p.items, 'Pet ' + petName(p), '', { small: true }));
    }
    return card;
  }

  function fact(list, name, value) {
    var d = el('div');
    d.appendChild(el('dt', null, name));
    d.appendChild(el('dd', null, value));
    list.appendChild(d);
  }

  function render() {
    totals = {};
    document.querySelector('[data-account-name]').textContent = data.name;
    var chars = document.querySelector('[data-characters]');
    chars.textContent = '';
    if (!data.characters.length) chars.appendChild(el('p', 'small', 'No living characters.'));
    data.characters.forEach(function (c) { chars.appendChild(character(c)); });

    var vault = document.querySelector('[data-vault]');
    vault.textContent = '';
    data.vault.forEach(function (c, i) { vault.appendChild(chest(c, i)); });
    if (!data.vault.length) vault.appendChild(el('p', 'small', 'No vault chests yet.'));
    document.querySelector('[data-vault-count]').textContent = data.vault.length + (data.vault.length === 1 ? ' chest' : ' chests');

    var gifts = document.querySelector('[data-gifts]');
    gifts.textContent = '';
    data.gifts.forEach(function (g) {
      var note = g.spoils ? 'Seasonal Spoils' + (g.expires ? ', until ' + String(g.expires).substring(0, 10) : '') : 'Gift chest';
      var s = slot(g.type, g.spoils ? 'Seasonal Spoils' : 'Gift chest', { note: note });
      if (g.spoils) s.classList.add('spoils');
      gifts.appendChild(s);
    });
    if (!data.gifts.length) gifts.appendChild(el('p', 'small', 'The gift chest is empty.'));
    document.querySelector('[data-gift-count]').textContent = String(data.gifts.length);

    var potions = document.querySelector('[data-potions]');
    potions.textContent = '';
    var held = 0;
    data.potions.forEach(function (t) { if (t >= 0) { held++; potions.appendChild(slot(t, 'Potion storage', { small: true })); } });
    if (!data.potionSlots) potions.appendChild(el('p', 'small', 'No potion storage yet.'));
    else if (!held) potions.appendChild(el('p', 'small', 'No potions stored.'));
    document.querySelector('[data-potion-count]').textContent = held + ' / ' + data.potionSlots;

    var pets = document.querySelector('[data-pets]');
    pets.textContent = '';
    data.pets.forEach(function (p) { pets.appendChild(pet(p)); });
    if (!data.pets.length) pets.appendChild(el('p', 'small', 'No pets yet.'));
    document.querySelector('[data-pet-count]').textContent = String(data.pets.length);

    var owned = 0;
    Object.keys(totals).forEach(function (t) { owned += totals[t].count; });
    var maxedChars = data.characters.filter(function (c) {
      var info = game.classes[c.class];
      return info && c.stats.every(function (v, i) { return !(info.max[i] > 0) || v >= info.max[i]; });
    }).length;
    var facts = document.querySelector('[data-totals]');
    facts.textContent = '';
    fact(facts, 'Characters', data.characters.length + ' / ' + data.maxCharacters);
    fact(facts, '8/8 characters', String(maxedChars));
    fact(facts, 'Fame', data.fame.toLocaleString());
    fact(facts, 'Total fame', data.totalFame.toLocaleString());
    fact(facts, 'Gold', data.gold.toLocaleString());
    fact(facts, 'Items owned', owned.toLocaleString());
    fact(facts, 'Different items', Object.keys(totals).length.toLocaleString());
    totalsTable();
    filter();
  }

  var sortBy = 'count', sortDown = true;
  function totalsTable() {
    var table = document.querySelector('[data-totals-table]');
    table.textContent = '';
    var head = el('thead'), tr = el('tr');
    [['name', 'Item'], ['tier', 'Tier'], ['count', 'How many'], ['where', 'Where']].forEach(function (c) {
      var th = el('th');
      var b = el('button', 'link', c[1] + (sortBy === c[0] ? (sortDown ? ' ▾' : ' ▴') : ''));
      b.type = 'button';
      b.addEventListener('click', function () { sortDown = sortBy === c[0] ? !sortDown : c[0] !== 'name'; sortBy = c[0]; totalsTable(); filter(); });
      th.appendChild(b);
      tr.appendChild(th);
    });
    head.appendChild(tr);
    table.appendChild(head);
    var rows = Object.keys(totals).map(function (t) {
      var info = item(t);
      var tier = info && info.t !== undefined ? (info.t === 'UT' ? 100 : info.t) : -1;
      return { type: Number.parseInt(t, 10), name: info ? info.n : 'Unknown item ' + t, tier: tier, count: totals[t].count, places: totals[t].places };
    });
    rows.sort(function (a, b) {
      var v = sortBy === 'name' ? a.name.localeCompare(b.name) : sortBy === 'tier' ? a.tier - b.tier
        : sortBy === 'where' ? Object.keys(a.places).length - Object.keys(b.places).length : a.count - b.count;
      if (v === 0) v = a.name.localeCompare(b.name);
      return sortDown ? -v : v;
    });
    var body = el('tbody');
    rows.forEach(function (r) {
      var line = el('tr');
      line.dataset.name = r.name.toLowerCase();
      var name = el('td', 'item-cell');
      var s = el('span', 'slot small');
      s.tabIndex = 0; s.dataset.type = r.type; s.dataset.name = line.dataset.name;
      s.appendChild(sprite(item(r.type) ? item(r.type).x : null, 24));
      name.appendChild(s);
      name.appendChild(el('span', null, r.name));
      line.appendChild(name);
      line.appendChild(el('td', null, tierText(item(r.type))));
      line.appendChild(el('td', 'num', String(r.count)));
      line.appendChild(el('td', 'where', Object.keys(r.places).map(function (p) { return r.places[p] > 1 ? p + ' ×' + r.places[p] : p; }).join(', ')));
      body.appendChild(line);
    });
    table.appendChild(body);
  }

  var search = document.querySelector('[data-search]');
  var found = document.querySelector('[data-found]');
  var section = 'all';
  function filter() {
    var q = search.value.trim().toLowerCase();
    var hits = 0, places = 0;
    document.querySelectorAll('[data-section]').forEach(function (s) {
      var name = s.getAttribute('data-section');
      s.hidden = section === 'totals' ? name !== 'totals' : name === 'totals' || (section !== 'all' && name !== section);
    });
    document.querySelectorAll('[data-account] .slot[data-type]').forEach(function (s) {
      if (s.closest('[data-totals-table]')) return;
      var match = q.length > 0 && s.dataset.name.indexOf(q) >= 0;
      s.classList.toggle('match', match);
      s.classList.toggle('dim', q.length > 0 && !match);
      if (match) hits++;
    });
    document.querySelectorAll('[data-account] [data-box]').forEach(function (box) {
      var any = !q || box.querySelector('.slot.match');
      box.hidden = !any;
      if (q && any) places++;
    });
    document.querySelectorAll('[data-totals-table] tbody tr').forEach(function (tr) { tr.hidden = q.length > 0 && tr.dataset.name.indexOf(q) < 0; });
    found.hidden = !q || section === 'totals';
    found.textContent = hits ? hits + (hits === 1 ? ' match' : ' matches') + ' in ' + places + (places === 1 ? ' place' : ' places') : 'Nothing matches "' + search.value.trim() + '".';
  }
  search.addEventListener('input', filter);
  document.querySelectorAll('[data-filter]').forEach(function (b) {
    b.addEventListener('click', function () {
      section = b.getAttribute('data-filter');
      document.querySelectorAll('[data-filter]').forEach(function (o) { o.setAttribute('aria-pressed', o === b ? 'true' : 'false'); });
      filter();
    });
  });
  document.querySelector('[data-hide-empty]').addEventListener('change', function (e) { view.classList.toggle('hide-empty', e.target.checked); });

  var gamePromise = null;
  function loadGame() {
    if (!gamePromise) gamePromise = Site.json('/game/items.json');
    return gamePromise;
  }
  function showSignIn() {
    loading.hidden = true; view.hidden = true; signIn.hidden = false;
    signIn.querySelector('input[name="username"]').focus();
  }
  function load() {
    loading.hidden = false; signIn.hidden = true;
    Promise.all([Site.request('/api/v1/site/account'), loadGame()]).then(function (results) {
      if (results[0].status === 401) { Site.forget(); showSignIn(); return; }
      if (!results[0].ok) throw new Error('account ' + results[0].status);
      return results[0].json().then(function (account) {
        data = account; game = results[1];
        render();
        loading.hidden = true; view.hidden = false;
      });
    }).catch(function () {
      loading.hidden = false;
      loading.textContent = 'Your account could not be loaded. Try again in a minute.';
    });
  }
  var form = document.querySelector('[data-sign-in-form]');
  var error = document.querySelector('[data-sign-in-error]');
  form.addEventListener('submit', function (e) {
    e.preventDefault();
    error.hidden = true;
    var button = form.querySelector('button');
    button.disabled = true;
    Site.signIn(form.elements.username.value, form.elements.password.value).then(function (result) {
      button.disabled = false;
      form.elements.password.value = '';
      if (result.error) { error.textContent = result.error; error.hidden = false; return; }
      var next = /[?&]next=\/updates\/(&|$)/.test(location.search);
      if (next) { location.href = '/updates/'; return; }
      load();
    });
  });
  Site.me().then(function (me) { if (me) load(); else showSignIn(); });
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
