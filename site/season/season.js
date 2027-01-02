(function () {
  var Site = window.Site, el = Site.el;
  var box = document.querySelector('[data-season]'), when = document.querySelector('[data-season-when]');

  function prize(s, reward, big) { return Site.picture('season.webp', s.sheet, reward[2], reward[2][3] > 8 || reward[2][2] > 8 ? 2 : big); }

  function pass(s, p) {
    var part = el('section'), head = el('div', 'head'), track = el('ol', 'track');
    head.appendChild(el('h2', null, p.name));
    var over = new Date(p.end) <= Date.now();
    head.appendChild(el('p', 'lead', (over ? 'Ended ' : 'Ends ') + Site.date(new Date(p.end) / 1000) + (over ? '' : ', ' + Site.countdown(p.end)) + '. Every reward is free. The number on the right of each is the BXP it takes in all.'));
    part.appendChild(head);
    var given = {};
    p.steps.forEach(function (step) {
      if (step[2].length) given[step[0]] = true;
      step[2].forEach(function (reward) {
        var item = el('li'), top = el('span', 'no'), pic = el('span', 'prize');
        top.appendChild(el('span', null, step[0] ? String(step[0]) : 'Start'));
        top.appendChild(el('span', null, step[1] ? step[1].toLocaleString() : 'free'));
        item.appendChild(top);
        pic.appendChild(prize(s, reward, 5));
        item.appendChild(pic);
        item.appendChild(el('span', 'name', reward[1] > 1 ? reward[1] + ' ' + (reward[0] === 'Gold' ? 'gold' : '× ' + reward[0]) : reward[0]));
        track.appendChild(item);
      });
    });
    part.appendChild(track);
    var empty = [], from = 0;
    for (var n = 1; n <= p.total + 1; n++) {
      if (n <= p.total && !given[n]) { if (!from) from = n; }
      else if (from) { empty.push(from === n - 1 ? String(from) : from + ' to ' + (n - 1)); from = 0; }
    }
    if (empty.length) part.appendChild(el('p', 'small more', 'Of its ' + p.total + ' steps, ' + empty.join(', ') + (empty.length === 1 && empty[0].indexOf(' ') < 0 ? ' has' : ' have') + ' no reward yet.'));
    return part;
  }

  function missions(s) {
    var open = s.missions.filter(function (m) { return m.active === s.name || (m.active === 'winter' && s.winter); });
    if (!open.length) return null;
    var part = el('section'), list = el('ul', 'missions');
    var head = el('div', 'head');
    head.appendChild(el('h2', null, 'Missions'));
    part.appendChild(head);
    open.forEach(function (m) {
      var item = el('li'), pay = el('div', 'pay');
      item.appendChild(el('h3', null, m.name));
      m.rewards.forEach(function (r) { pay.appendChild(prize(s, r, 4)); });
      pay.appendChild(el('span', null, m.bxp.toLocaleString() + ' BXP and ' + m.rewards.map(function (r) { return r[0]; }).join(', ')));
      item.appendChild(pay);
      item.appendChild(el('p', null, m.text + '. ' + (m.every ? 'Starts again ' + m.every + ' hours after you claim it.' : 'Once.')));
      list.appendChild(item);
    });
    part.appendChild(list);
    return part;
  }

  function pays(d) {
    var part = el('section'), head = el('div', 'head'), list = el('ul', 'pays');
    head.appendChild(el('h2', null, 'What fills it'));
    head.appendChild(el('p', 'lead', 'Kills and missions pay BXP. These are the dungeons whose bosses pay the most, all of a dungeon\'s bosses together; a seasonal character gets 10% more.'));
    part.appendChild(head);
    d.dungeons.filter(function (x) { return x.bxp; }).sort(function (a, b) { return b.bxp - a.bxp; }).slice(0, 14).forEach(function (x) {
      var item = el('li'), stand = el('span', 'stand');
      stand.appendChild(Site.picture('dungeons.webp', d.sheet, x.portal, x.portal[2] > 12 ? 1 : 2));
      item.appendChild(stand);
      item.appendChild(el('span', null, x.name));
      item.appendChild(el('span', null, x.bxp.toLocaleString() + ' BXP'));
      list.appendChild(item);
    });
    part.appendChild(list);
    return part;
  }

  Promise.all([Site.season, Site.nexus.catch(function () { return {}; }), Site.json('/game/dungeons.json').catch(function () { return null; })]).then(function (r) {
    var s = r[0];
    when.textContent = '';
    if (!s) {
      document.querySelector('[data-season-name]').textContent = 'No season is running';
      when.appendChild(el('p', null, 'The next one shows here when it starts.'));
      return;
    }
    s.winter = r[1].winter;
    document.querySelector('[data-season-name]').textContent = s.name;
    document.title = s.name + ' · Exalted Sanctum';
    var from = new Date(s.start), to = new Date(s.end), days = Math.round((to - from) / 86400000), bar = el('div', 'bar season'), fill = el('span', 'fill');
    fill.style.width = Math.min(100, Math.max(0, 100 * (Date.now() - from) / (to - from))) + '%';
    bar.appendChild(fill);
    bar.appendChild(el('span', null, 'Day ' + Math.min(days, Math.floor((Date.now() - from) / 86400000) + 1) + ' of ' + days));
    bar.appendChild(el('span', null, Site.countdown(s.end)));
    when.appendChild(bar);
    when.appendChild(el('p', 'lead', Site.date(from / 1000) + ' to ' + Site.date(to / 1000) + '.' + (s.winter ? ' It is winter in the game until 30 January: the Nexus lies in snow and the Realm has its winter biome.' : '')));
    s.passes.slice().sort(function (a, b) { return (new Date(a.end) <= Date.now()) - (new Date(b.end) <= Date.now()); }).forEach(function (p, i) {
      box.appendChild(pass(s, p));
      if (i) return;
      var m = missions(s);
      if (m) box.appendChild(m);
      if (r[2]) box.appendChild(pays(r[2]));
    });
  }).catch(function () { when.textContent = ''; when.appendChild(el('p', 'small', 'The season could not be loaded.')); });
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
