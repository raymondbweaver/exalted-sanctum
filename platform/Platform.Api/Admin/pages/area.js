"use strict";
const Area = (() => {
  const panels = [];
  let shown = null, timers = [], lastInput = Date.now(), sayTimer = 0;
  const id = name => document.getElementById(name);

  for (const kind of ["pointerdown", "pointermove", "keydown", "wheel", "touchstart"])
    addEventListener(kind, () => { lastInput = Date.now(); }, { passive: true });

  function el(tag, attributes, ...children) {
    const node = document.createElement(tag);
    for (const [name, value] of Object.entries(attributes || {})) {
      if (value === null || value === undefined || value === false) continue;
      if (name.startsWith("on")) node.addEventListener(name.slice(2), value);
      else node.setAttribute(name, value === true ? "" : value);
    }
    for (const child of children.flat(Infinity)) if (child !== null && child !== undefined) node.append(child instanceof Node ? child : String(child));
    return node;
  }

  function table(columns, rows, empty, stack) {
    if (!rows.length) return el("p", { class: "dim" }, empty || "Nothing.");
    const kind = c => [c.number && "number", c.tight && "tight", c.text && "text", c.mono && "mono"].filter(Boolean).join(" ") || null;
    const cell = (c, row) => {
      const inside = c.cell(row);
      return el("td", { class: kind(c), "data-title": c.title, "data-empty": inside === "" || inside === null || inside === undefined }, inside);
    };
    return el("div", { class: "scroll" }, el("table", { class: stack ? "stack" : null },
      el("thead", null, el("tr", null, columns.map(c => el("th", { class: c.number ? "number" : null, scope: "col" }, c.title)))),
      el("tbody", null, rows.map(row => el("tr", null, columns.map(c => cell(c, row)))))));
  }

  const facts = pairs => el("dl", { class: "facts" }, pairs.filter(Boolean).map(([name, value]) => [el("dt", null, name), el("dd", null, value)]));

  function say(text, bad) {
    const line = id("say");
    line.textContent = text;
    line.className = bad ? "bad" : "";
    line.hidden = false;
    clearTimeout(sayTimer);
    sayTimer = setTimeout(() => { line.hidden = true; }, bad ? 12000 : 5000);
  }

  async function call(method, path, body, background) {
    const headers = {};
    if (method !== "GET") headers["X-Site-Request"] = "1";
    if (background && Date.now() - lastInput > 60000) headers["X-Background"] = "1";
    const init = { method, headers, cache: "no-store" };
    if (body instanceof Blob) init.body = body;
    else if (body !== undefined && body !== null) { headers["Content-Type"] = "application/json"; init.body = JSON.stringify(body); }
    let reply;
    try { reply = await fetch("api/" + path, init); } catch { throw new Error("The server did not answer."); }
    if (reply.status === 404 && path !== "me") {
      const me = await fetch("api/me", { cache: "no-store", headers: { "X-Background": "1" } }).catch(() => null);
      if (me && me.status === 404) { location.reload(); return new Promise(() => { }); }
      throw new Error("Not found.");
    }
    const type = reply.headers.get("Content-Type") || "";
    const answer = type.includes("json") ? await reply.json().catch(() => null) : null;
    if (!reply.ok) throw new Error(answer && answer.message ? answer.message : "That failed (" + reply.status + ").");
    return answer;
  }

  function every(ms, work) {
    const mine = { off: false, handle: 0 };
    timers.push(mine);
    const run = async first => {
      if (mine.off) return;
      if (first || !document.hidden) try { await work(!first); } catch (error) { if (!mine.off) say(error.message, true); }
      if (!mine.off) mine.handle = setTimeout(run, ms, false);
    };
    run(true);
  }

  function confirm({ title, text, words, button, fields }) {
    return new Promise(resolve => {
      const inputs = (fields || []).map(f => ({ name: f.name, label: f.label, input: el("input", { value: f.value || "", maxlength: f.max || 200, required: f.required, type: f.type, list: f.options && "for-" + f.name }),
        offered: f.options && el("datalist", { id: "for-" + f.name }, f.options.map(value => el("option", { value }))) }));
      const typed = words ? el("input", { autocomplete: "off", spellcheck: "false", "aria-label": "Type " + words }) : null;
      const go = el("button", { type: "submit", class: "danger", disabled: !!words }, button || "Do it");
      const dialog = el("dialog", null, el("form", { onsubmit: event => { event.preventDefault(); if (!go.disabled) done(true); } },
        el("h2", null, title), text instanceof Node ? text : text ? el("p", null, text) : null,
        inputs.map(f => el("p", null, el("label", null, f.label, f.input), f.offered)),
        typed ? el("p", null, "Type ", el("b", { class: "mono" }, words), " to go on.", typed) : null,
        el("div", { class: "row" }, el("button", { type: "button", onclick: () => done(false) }, "Cancel"), go)));
      let answered = false;
      function done(yes) {
        if (answered) return;
        answered = true;
        const answer = yes ? { confirm: typed ? typed.value.trim() : "" } : null;
        if (yes) for (const f of inputs) answer[f.name] = f.input.value.trim();
        dialog.close(); dialog.remove();
        resolve(answer);
      }
      if (typed) typed.addEventListener("input", () => { go.disabled = typed.value.trim().toLowerCase() !== words.toLowerCase(); });
      dialog.addEventListener("cancel", event => { event.preventDefault(); done(false); });
      document.body.append(dialog);
      dialog.showModal();
      (inputs[0] ? inputs[0].input : typed || go).focus();
    });
  }

  const two = n => String(n).padStart(2, "0");
  function when(value) {
    if (!value) return "";
    const d = new Date(/[zZ]|[+-]\d\d:\d\d$/.test(value) ? value : value + "Z");
    return d.getFullYear() + "-" + two(d.getMonth() + 1) + "-" + two(d.getDate()) + " " + two(d.getHours()) + ":" + two(d.getMinutes()) + ":" + two(d.getSeconds());
  }
  function since(value) {
    let s = Math.max(0, Math.round((Date.now() - new Date(/[zZ]$/.test(value) ? value : value + "Z")) / 1000));
    const d = Math.floor(s / 86400), h = Math.floor(s % 86400 / 3600), m = Math.floor(s % 3600 / 60);
    return d ? d + " d " + h + " h" : h ? h + " h " + m + " min" : m ? m + " min" : s + " s";
  }

  function open() {
    const wanted = panels.find(p => "#" + p.id === location.hash) || panels[0];
    for (const t of timers) { t.off = true; clearTimeout(t.handle); }
    timers = [];
    if (shown && shown.hide) shown.hide();
    shown = wanted;
    for (const link of id("nav").children) if (link.hash === "#" + wanted.id) link.setAttribute("aria-current", "page"); else link.removeAttribute("aria-current");
    document.title = wanted.title + " - Admin";
    const tab = id("nav").querySelector("[aria-current]");
    if (tab) tab.scrollIntoView({ block: "nearest", inline: "center" });
    const root = el("div", null, el("h1", null, wanted.title));
    id("page").replaceChildren(root);
    wanted.show(root);
  }

  async function start() {
    id("nav").append(...panels.map(p => el("a", { href: "#" + p.id }, p.title)));
    id("leave").addEventListener("click", async () => { try { await call("POST", "leave"); } catch { } location.href = "/"; });
    addEventListener("hashchange", open);
    try {
      const me = await call("GET", "me");
      id("who").textContent = me.name + ", until " + when(me.endsAt).slice(11, 16);
    } catch (error) { say(error.message, true); }
    open();
  }

  return {
    page: panel => { panels.push(panel); },
    get: (path, background) => call("GET", path, null, background),
    send: (method, path, body) => call(method, path, body),
    el, table, facts, say, every, confirm, when, since, start
  };
})();
// Last modified by raymond at 11:20 PM EST January 1st, 2027
