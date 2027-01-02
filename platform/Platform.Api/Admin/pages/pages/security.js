"use strict";
Area.page({
  id: "security", title: "Security",
  show(root) {
    const { el, table, when } = Area;
    const checks = el("div"), refused = el("div"), sessions = el("div"), staff = el("div"), trail = el("div");
    const find = el("input", { type: "search", maxlength: 100, placeholder: "Name, action, address or text", "aria-label": "Search the audit", autocomplete: "off" });
    root.append(checks, el("h2", null, "Refused in the last day"), refused, el("h2", null, "Open admin sessions"), sessions,
      el("h2", null, "Audit"), el("form", { class: "row", onsubmit: event => { event.preventDefault(); audit(); } }, find, el("button", { type: "submit" }, "Search")), trail,
      el("h2", null, "Staff and admins"), staff);

    const words = { good: "yes", warn: "no", bad: "no", unknown: "not known" };
    const state = c => el("span", { class: { good: "good", warn: "warn", bad: "bad" }[c.state] || "dim" }, words[c.state]);

    async function measure(background) {
      const s = await Area.get("security", background);
      checks.replaceChildren(table([{ title: "Measured now", cell: c => c.what }, { title: "", cell: state, tight: true }, { title: "Detail", cell: c => c.detail, text: true }], s.checks, "", true));
      sessions.replaceChildren(table([
        { title: "Who", cell: x => x.name + (x.mine ? " (this one)" : ""), tight: true }, { title: "From", cell: x => x.address, tight: true }, { title: "Since", cell: x => when(x.created), tight: true },
        { title: "Last used", cell: x => when(x.lastSeen), tight: true }, { title: "Browser", cell: x => x.agent, text: true },
        { title: "End", cell: x => x.mine ? "" : el("button", { type: "button", onclick: () => end(x) }, "End it") }
      ], s.sessions, "None.", true));
      staff.replaceChildren(table([
        { title: "Name", cell: a => a.name, tight: true }, { title: "Rank", cell: a => a.rank === 7 ? "admin" : "staff", tight: true },
        { title: "Authenticator", cell: a => a.rank < 7 ? "" : a.enrolled ? "since " + when(a.enrolled) : el("span", { class: "dim" }, "none: cannot come in here") }, { title: "State", cell: a => a.banned ? el("span", { class: "bad" }, "banned") : "" }
      ], s.enrolled, "Nobody has a rank.", true));
    }

    async function count(background) {
      const r = await Area.get("security/refusals", background);
      refused.replaceChildren(table([
        { title: "What", cell: k => k.title }, { title: "Times", cell: k => k.count, number: true, tight: true }, { title: "Last (server)", cell: k => k.last, tight: true },
        { title: "From", cell: k => k.most.map(m => m.address + " (" + m.count + ")").join(", ") + (k.addresses > k.most.length ? " and " + (k.addresses - k.most.length) + " more" : ""), text: true },
        { title: "Counted since", cell: k => k.since, tight: true }
      ], r.kinds.filter(k => k.count), "Nothing was refused.", true), el("p", { class: "dim" }, "Counted from the servers' logs. Looked for: " + r.kinds.map(k => k.title).join("; ") + "."));
    }

    async function end(x) {
      const answer = await Area.confirm({ title: "End " + x.name + "'s session", text: "From " + x.address + ". They can come in again with their password and a new code.", button: "End it" });
      if (!answer) return;
      try { await Area.send("POST", "security/sessions/" + x.id + "/end"); Area.say("Ended."); } catch (error) { Area.say(error.message, true); }
      measure().catch(error => Area.say(error.message, true));
    }

    let rows = [];
    async function audit(before) {
      try {
        const page = await Area.get("security/audit?find=" + encodeURIComponent(find.value) + (before ? "&before=" + before : ""));
        rows = before ? rows.concat(page.rows) : page.rows;
        trail.replaceChildren(table([
          { title: "When", cell: a => when(a.at), tight: true }, { title: "Who", cell: a => a.name, tight: true }, { title: "From", cell: a => a.address, tight: true },
          { title: "What", cell: a => a.action, tight: true }, { title: "On", cell: a => a.detail, text: true },
          { title: "Result", cell: a => el("span", { class: /^(refused|failed|throttled)/.test(a.result) ? "bad" : a.result === "asked" ? "warn" : null }, a.result === "asked" ? "no result was recorded" : a.result), text: true }
        ], rows, "Nothing.", true), page.next ? el("p", null, el("button", { type: "button", onclick: () => audit(page.next) }, "Older")) : "");
      } catch (error) { Area.say(error.message, true); }
    }

    Area.every(30000, measure);
    Area.every(60000, count);
    audit();
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
