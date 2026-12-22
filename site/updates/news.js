(function () {
  var Site = window.Site, el = Site.el;
  var list = document.querySelector('[data-news-list]');
  var pager = document.querySelector('[data-pager]');
  var page = 1, pages = 1, admin = false, items = {};

  function pageFromHash() {
    var m = /page=(\d+)/.exec(location.hash);
    return m ? Math.max(1, Number.parseInt(m[1], 10)) : 1;
  }

  function safeLink(link) {
    try { var u = new URL(link); return u.protocol === 'https:' || u.protocol === 'http:' ? u.href : null; } catch (e) { return null; }
  }

  function article(n) {
    var a = el('article', 'news-item');
    a.id = 'news-' + n.id;
    var image = Site.newsImage(n.image);
    if (image) { var img = el('img', 'picture'); img.src = image; img.alt = ''; img.loading = 'lazy'; a.appendChild(img); }
    var body = el('div', 'body');
    var top = el('div', 'meta');
    top.appendChild(el('time', 'date', Site.date(n.date)));
    if (admin) {
      var edit = el('button', 'link edit', 'Edit');
      edit.type = 'button';
      edit.addEventListener('click', function () { open(n); });
      top.appendChild(edit);
    }
    body.appendChild(top);
    body.appendChild(el('h2', null, n.title));
    if (n.text) body.appendChild(el('p', 'text', n.text));
    var link = safeLink(n.link);
    if (link) {
      var more = el('a', 'more', 'Read more ›');
      more.href = link; more.rel = 'noopener noreferrer'; more.target = '_blank';
      body.appendChild(more);
    }
    a.appendChild(body);
    return a;
  }

  function load() {
    page = pageFromHash();
    return fetch('/api/v1/site/news?page=' + page, { cache: 'no-store' })
      .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
      .then(function (p) {
        page = p.number; pages = p.pages; items = {};
        list.textContent = '';
        if (!p.items.length) list.appendChild(el('p', 'small', 'No news yet.'));
        p.items.forEach(function (n) { items[n.id] = n; list.appendChild(article(n)); });
        pager.hidden = pages <= 1;
        pager.querySelector('[data-page-at]').textContent = 'Page ' + page + ' of ' + pages;
        pager.querySelector('[data-page-prev]').disabled = page <= 1;
        pager.querySelector('[data-page-next]').disabled = page >= pages;
        var target = /^#news-\d+$/.test(location.hash) && document.querySelector(location.hash);
        if (target) target.scrollIntoView();
      })
      .catch(function () { list.textContent = ''; list.appendChild(el('p', 'small', 'The news could not be loaded.')); });
  }
  pager.querySelector('[data-page-prev]').addEventListener('click', function () { location.hash = 'page=' + (page - 1); });
  pager.querySelector('[data-page-next]').addEventListener('click', function () { location.hash = 'page=' + (page + 1); });
  window.addEventListener('hashchange', function () { if (/page=/.test(location.hash)) load().then(function () { window.scrollTo(0, 0); }).catch(function () { }); });

  var dialog = document.querySelector('[data-editor]');
  var form = document.querySelector('[data-editor-form]');
  var error = document.querySelector('[data-editor-error]');
  var preview = document.querySelector('[data-editor-image]');
  var removePicture = document.querySelector('[data-editor-remove-picture]');
  var del = document.querySelector('[data-editor-delete]');
  var editing = null, originalDate = '';

  function localInput(seconds) {
    var d = new Date(seconds * 1000);
    var pad = function (v) { return (v < 10 ? '0' : '') + v; };
    return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()) + 'T' + pad(d.getHours()) + ':' + pad(d.getMinutes());
  }

  function open(n) {
    editing = n || null;
    form.reset();
    error.hidden = true;
    document.querySelector('[data-editor-title]').textContent = n ? 'Edit news' : 'Add news';
    form.elements.title.value = n ? n.title : '';
    form.elements.text.value = n ? n.text : '';
    form.elements.link.value = n ? n.link : '';
    form.elements.icon.value = n ? n.icon : '';
    originalDate = n ? localInput(n.date) : '';
    form.elements.date.value = originalDate;
    var image = n && Site.newsImage(n.image);
    preview.hidden = !image;
    if (image) preview.src = image;
    removePicture.hidden = !image;
    del.hidden = !n;
    dialog.showModal();
  }

  function fail(reply) {
    return reply.json().catch(function () { return {}; }).then(function (body) {
      var text = body.message || (reply.status === 401 ? 'Your sign-in has ended. Sign in again.' : reply.status === 403 ? 'Only rank 7 accounts can edit the news.' : 'The server refused it (' + reply.status + ').');
      error.textContent = text;
      error.hidden = false;
      throw new Error(text);
    });
  }

  function send(path, method, json) {
    return Site.request(path, { method: method, json: json }).then(function (r) { return r.ok ? r : fail(r); });
  }

  form.addEventListener('submit', function (e) {
    e.preventDefault();
    error.hidden = true;
    var edit = { title: form.elements.title.value, text: form.elements.text.value, link: form.elements.link.value, icon: form.elements.icon.value,
      date: form.elements.date.value && form.elements.date.value !== originalDate ? form.elements.date.value : null };
    var id = editing && editing.id;
    var saved = id ? send('/api/v1/admin/news/' + id, 'PUT', edit).then(function () { return id; })
      : send('/api/v1/admin/news', 'POST', edit).then(function (r) { return r.json(); }).then(function (b) { return b.id; });
    saved.then(function (newId) {
      var file = form.elements.picture.files[0];
      if (!file) return;
      return Site.request('/api/v1/admin/news/' + newId + '/image', { method: 'POST', body: file, type: file.type || 'application/octet-stream' })
        .then(function (r) { return r.ok ? r : fail(r); });
    }).then(function () { dialog.close(); return load(); }).catch(function () { });
  });
  removePicture.addEventListener('click', function () {
    if (!editing) return;
    send('/api/v1/admin/news/' + editing.id + '/image', 'DELETE').then(function () {
      preview.hidden = true; removePicture.hidden = true; editing.image = ''; return load();
    }).catch(function () { });
  });
  del.addEventListener('click', function () {
    if (!editing || !window.confirm('Delete "' + editing.title + '"? This cannot be undone.')) return;
    send('/api/v1/admin/news/' + editing.id, 'DELETE').then(function () { dialog.close(); return load(); }).catch(function () { });
  });
  document.querySelector('[data-editor-cancel]').addEventListener('click', function () { dialog.close(); });
  var add = document.querySelector('[data-news-add]');
  add.addEventListener('click', function () { open(null); });

  Site.me().then(function (me) {
    admin = !!(me && me.admin);
    add.hidden = !admin;
    return load();
  }).catch(function () { return load(); });
})();
// Last modified by raymond at 3:30 PM EST December 21st, 2026
