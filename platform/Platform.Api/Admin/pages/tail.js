"use strict";
Area.tail = (root, options) => {
  const { el } = Area;
  const KEEP = 4000, colour = { WARN: "warn", ERROR: "bad", FATAL: "bad", DEBUG: "dim" };
  let name = null, next = null, lines = [], paused = false, asked = 0, busy = 0;

  const pick = el("select", { "aria-label": "Log", onchange: () => choose(pick.value) });
  const level = el("select", { "aria-label": "Level", onchange: redraw },
    el("option", { value: "" }, "All lines"), el("option", { value: "warn" }, "Warnings and errors"), el("option", { value: "error" }, "Errors"));
  const find = el("input", { type: "search", placeholder: "Only lines with", "aria-label": "Only lines with", maxlength: 100, oninput: redraw });
  const hold = el("button", { type: "button", onclick: () => { paused = !paused; hold.textContent = paused ? "Go on" : "Pause"; hold.setAttribute("aria-pressed", paused); } }, "Pause");
  const count = el("span", { class: "dim" });
  const box = el("div", { class: "log " + (options.size || ""), role: "log", "aria-live": "off", tabindex: "0" });
  root.append(el("div", { class: "row" }, pick, level, find, hold, count), box);

  function wanted(line) {
    if (level.value === "warn" && !["WARN", "ERROR", "FATAL"].includes(line.level)) return false;
    if (level.value === "error" && !["ERROR", "FATAL"].includes(line.level)) return false;
    return !find.value || line.text.toLowerCase().includes(find.value.toLowerCase());
  }
  const row = line => el("div", { class: colour[line.level] || null }, line.time ? el("span", { class: "dim" }, line.time.slice(5) + " ") : "", line.text);

  function redraw() {
    const shown = lines.filter(wanted);
    box.replaceChildren(...shown.map(row));
    box.scrollTop = box.scrollHeight;
    count.textContent = shown.length === lines.length ? lines.length + " lines" : shown.length + " of " + lines.length + " lines";
  }

  function add(more) {
    const atEnd = box.scrollHeight - box.scrollTop - box.clientHeight < 40;
    lines.push(...more);
    const over = lines.length - KEEP;
    if (over > 0) { lines = lines.slice(over); redraw(); return; }
    box.append(...more.filter(wanted).map(row));
    if (atEnd) box.scrollTop = box.scrollHeight;
    count.textContent = (level.value || find.value ? box.childElementCount + " of " : "") + lines.length + " lines";
  }

  function choose(log) {
    name = log; next = null; lines = []; asked++;
    pick.value = log;
    redraw();
    poll(false).catch(error => Area.say(error.message, true));
    if (options.onlog) options.onlog(log);
  }

  async function poll(background) {
    if (!name || paused && next !== null) return;
    const mine = asked;
    if (busy === mine) return;
    busy = mine;
    let part;
    try { part = await Area.get("logs/tail?log=" + encodeURIComponent(name) + (next === null ? "" : "&from=" + next), background); }
    finally { if (busy === mine) busy = 0; }
    if (mine !== asked) return;
    if (part.began && next !== null) lines.push({ time: "", level: "DEBUG", text: "(the log began a new file)" });
    next = part.next;
    if (part.lines.length) add(part.lines);
  }

  Area.get("logs").then(list => {
    pick.append(...list.logs.map(log => el("option", { value: log.name }, log.title)));
    if (options.onlist) options.onlist(list);
    const first = options.log ? options.log(list.logs) : list.logs[0];
    if (first) choose(first.name);
  }).catch(error => Area.say(error.message, true));
  Area.every(1500, poll);
};
// Last modified by raymond at 11:20 PM EST January 1st, 2027
