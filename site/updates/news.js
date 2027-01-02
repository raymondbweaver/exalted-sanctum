(function () {
  var Site = window.Site, el = Site.el;
  var list = document.querySelector('[data-news-list]');
  var pager = document.querySelector('[data-pager]');
  var page = 1, pages = 1;

  function pageFromHash() {
    var m = /page=(\d+)/.exec(location.hash);
    return m ? Math.max(1, Number.parseInt(m[1], 10)) : 1;
  }

  function safeLink(link) {
    try { var u = new URL(link); return u.protocol === 'https:' || u.protocol === 'http:' ? u.href : null; } catch (e) { return null; }
  }

  function article(n, open) {
    var a = el('article');
    a.id = 'news-' + n.id;
    a.appendChild(el('time', null, Site.date(n.date, true)));
    var box = el('details'), top = el('summary'), prose = Site.prose(n.text), digest = Site.digest(prose);
    top.appendChild(el('h2', null, n.title));
    if (digest) top.appendChild(el('span', 'digest', digest));
    box.appendChild(top);
    box.open = open;
    var image = Site.newsImage(n.image);
    if (image) {
      var img = el('img', 'picture');
      img.alt = ''; img.loading = 'lazy'; img.src = image;
      img.addEventListener('error', function () { img.remove(); });
      box.appendChild(img);
    }
    if (n.text) box.appendChild(prose);
    var link = safeLink(n.link);
    if (link) {
      var p = el('p', 'more'), more = el('a', null, 'Read more on ' + new URL(link).hostname);
      more.href = link; more.rel = 'noopener noreferrer'; more.target = '_blank';
      p.appendChild(more);
      box.appendChild(p);
    }
    a.appendChild(box);
    return a;
  }

  function load() {
    page = pageFromHash();
    return Site.json('/api/v1/site/news?page=' + page, { cache: 'no-store' }).then(function (p) {
      page = p.number; pages = p.pages;
      list.textContent = '';
      if (!p.items.length) list.appendChild(el('p', 'small', 'No news yet.'));
      var wanted = (/^#news-(\d+)$/.exec(location.hash) || [])[1];
      p.items.forEach(function (n, i) { list.appendChild(article(n, wanted ? String(n.id) === wanted : i === 0)); });
      pager.hidden = pages <= 1;
      pager.querySelector('[data-page-at]').textContent = 'Page ' + page + ' of ' + pages;
      pager.querySelector('[data-page-prev]').disabled = page <= 1;
      pager.querySelector('[data-page-next]').disabled = page >= pages;
      var target = /^#news-\d+$/.test(location.hash) && document.querySelector(location.hash);
      if (target) target.scrollIntoView();
    }).catch(function () { list.textContent = ''; list.appendChild(el('p', 'small', 'The news could not be loaded.')); });
  }
  pager.querySelector('[data-page-prev]').addEventListener('click', function () { location.hash = 'page=' + (page - 1); });
  pager.querySelector('[data-page-next]').addEventListener('click', function () { location.hash = 'page=' + (page + 1); });
  window.addEventListener('hashchange', function () { if (/page=/.test(location.hash)) load().then(function () { window.scrollTo(0, 0); }); });
  load();
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
