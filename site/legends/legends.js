(function () {
  var Site = window.Site, el = Site.el;
  var list = document.querySelector('[data-legends]'), note = document.querySelector('[data-legends-note]');
  var tabs = Array.prototype.slice.call(document.querySelectorAll('[data-span]'));
  var EMPTY = { week: 'Nobody has died with fame this week.', month: 'Nobody has died with fame this month.', all: 'Nobody has died yet.' };
  var data = Promise.all([Site.json('/game/classes.json'), Site.json('/game/gear.json')]);
  var asked = 0;

  function killer(name) { var m = /^server\.(?:damage_)?(\w+)$/.exec(name); return m ? m[1].replace(/_/g, ' ') : name; }

  function row(e, first, classes, gear, me) {
    var of = function (tag) { var n = e.querySelector(tag); return n ? n.textContent.trim() : ''; };
    var info = classes.classes.filter(function (c) { return c.type === Number(of('ObjectType')); })[0];
    var item = el('li', 'legend' + (me && me.name === of('Name') ? ' mine' : ''));
    item.appendChild(info ? Site.picture('classes.webp', classes.sheet, info.picture, first && window.innerWidth > 860 ? 12 : 6) : el('span'));
    var body = el('div');
    body.appendChild(el('h2', null, of('Name')));
    var level = Number(of('Level'));
    body.appendChild(el('p', null, (level ? 'Level ' + level + ' ' : '') + (info ? info.name : 'Unknown class') + (of('Killer') ? ', killed by ' + killer(of('Killer')) : '') + ', ' + Site.date(Number(of('DeathTime')), true)));
    item.appendChild(body);
    var fame = el('p', 'fame', Number(of('TotalFame')).toLocaleString()), icon = el('span', 'icon i-fame');
    fame.appendChild(icon);
    fame.appendChild(el('span', 'sr', ' fame'));
    item.appendChild(fame);
    var worn = el('div', 'slots');
    of('Equipment').split(',').slice(0, 4).forEach(function (t) {
      var g = gear.gear[t.trim()], slot = el('span', 'slot small' + (g ? '' : ' empty'));
      if (g && g[2]) {
        slot.appendChild(Site.picture('gear.webp', gear.sheet, g[2], g[2][2] > 12 || g[2][3] > 12 ? 1 : 3));
        slot.title = g[0] + ' (' + g[1] + ')';
        slot.setAttribute('role', 'img');
        slot.setAttribute('aria-label', slot.title);
      }
      worn.appendChild(slot);
    });
    item.appendChild(worn);
    return item;
  }

  function show(span) {
    var turn = ++asked;
    tabs.forEach(function (b) { b.setAttribute('aria-pressed', b.dataset.span === span ? 'true' : 'false'); });
    Promise.all([
      fetch('/fame/list?timespan=' + span, { cache: 'no-store' }).then(function (r) { if (!r.ok) throw new Error(r.status); return r.text(); }), data, Site.me()
    ]).then(function (r) {
      if (turn !== asked) return;
      var dead = Array.prototype.slice.call(new DOMParser().parseFromString(r[0], 'text/xml').querySelectorAll('FameListElem'));
      list.textContent = '';
      dead.forEach(function (e, i) { list.appendChild(row(e, i === 0, r[1][0], r[1][1], r[2])); });
      note.textContent = dead.length ? '' : EMPTY[span];
    }).catch(function () { if (turn === asked) { list.textContent = ''; note.textContent = 'The board could not be loaded. The account server may be down.'; } });
  }
  tabs.forEach(function (b) { b.addEventListener('click', function () { show(b.dataset.span); }); });
  show('all');
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
