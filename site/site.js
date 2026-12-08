(function () {
  var links = document.querySelectorAll('[data-news-link]');
  var play = document.querySelectorAll('[data-play-link]');
  var version = document.querySelector('[data-field="version"]');
  fetch('/site.json', { cache: 'no-store' })
    .then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); })
    .then(function (s) {
      if (s.newsAdmin) links.forEach(function (a) { a.href = s.newsAdmin; a.hidden = false; });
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
// Last modified by raymond at 11:41 AM EST December 8th, 2026
