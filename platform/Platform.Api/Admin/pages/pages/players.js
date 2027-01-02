"use strict";
Area.page({
  id: "players", title: "Players",
  show(root) {
    const { el, table, facts, when } = Area;
    const name = el("input", { type: "search", maxlength: 64, placeholder: "Player's name", "aria-label": "Player's name", autocomplete: "off", spellcheck: "false" });
    const found = el("div"), one = el("section"), limited = el("div");
    root.append(el("form", { class: "row", onsubmit: search }, name, el("button", { type: "submit" }, "Find")), one, found, el("h2", null, "Banned or muted now"), limited);

    const marks = p => {
      const parts = [p.online && el("span", { class: "good" }, "online"), p.banned && el("span", { class: "bad" }, "banned"), p.muted && el("span", { class: "warn" }, "muted")].filter(Boolean);
      return parts.length ? parts.flatMap((part, i) => i ? [", ", part] : [part]) : "";
    };
    const rank = n => n === 7 ? "admin" : n === 6 ? "staff" : "player";
    const open = p => el("button", { type: "button", class: "link", onclick: () => show(p.id) }, p.name);
    const columns = [
      { title: "Name", cell: open, tight: true }, { title: "Number", cell: p => p.id, number: true, tight: true }, { title: "Rank", cell: p => rank(p.rank), tight: true },
      { title: "Last seen", cell: p => when(p.lastSeen) || "never", tight: true }, { title: "State", cell: marks }
    ];

    async function search(event) {
      if (event) event.preventDefault();
      if (!name.value.trim()) return;
      try {
        const players = await Area.get("players?name=" + encodeURIComponent(name.value.trim()));
        found.replaceChildren(table(columns, players, "No player's name has that in it.", true), players.length === 50 ? el("p", { class: "dim" }, "The first 50. Type more of the name.") : "");
      } catch (error) { Area.say(error.message, true); }
    }

    async function show(id) {
      try {
        const o = await Area.get("players/" + id), p = o.player;
        const act = (what, label, kind) => el("button", { type: "button", class: kind || null, onclick: () => ask(p, what, label) }, label);
        one.replaceChildren(
          el("h2", null, p.name),
          facts([["Number", p.id], ["Rank", rank(p.rank)], ["State", marks(p) || "offline"], o.where && ["Is in", o.where], ["Last seen", when(p.lastSeen) || "never"], p.since && ["Registered", when(p.since).slice(0, 10)]]),
          o.reach
            ? el("div", { class: "row acts" }, p.banned ? act("unban", "Unban") : act("ban", "Ban", "danger"), p.muted ? act("unmute", "Unmute") : act("mute", "Mute"), p.online ? act("kick", "Kick") : null)
            : el("p", { class: "dim" }, "Staff and admins are not banned, muted or kicked from here."),
          table([
            { title: "When", cell: h => when(h.at), tight: true }, { title: "What", cell: h => h.act, tight: true }, { title: "Reason", cell: h => h.reason, text: true },
            { title: "By", cell: h => h.by + (h.source === "game" ? ", in the game" : ""), tight: true }
          ], o.history, "Nothing was done to this account since the history began.", true));
        one.scrollIntoView({ block: "nearest" });
      } catch (error) { Area.say(error.message, true); }
    }

    const what = {
      ban: "Ends the account's sign-ins and its game connection. It cannot sign in until it is unbanned.", unban: "The account can sign in again.",
      mute: "Nobody hears its chat until it is unmuted.", unmute: "Its chat is heard again.", kick: "Ends its game connection. It may come back at once."
    };
    async function ask(p, act, label) {
      const answer = await Area.confirm({ title: label + " " + p.name, text: what[act], words: act === "ban" ? p.name : null, button: label, fields: [{ name: "reason", label: "Reason, kept with the account", required: true, max: 200 }] });
      if (!answer) return;
      try {
        const done = await Area.send("POST", "players/" + p.id + "/" + act, answer);
        Area.say(label + ": done" + (done.here ? ", in the game too." : ".") + (done.reached ? "" : " The world server did not answer, so a player who is in the game may still be there."), !done.reached);
        await Promise.all([show(p.id), restricted(), search()]);
      } catch (error) { Area.say(error.message, true); }
    }

    async function restricted(background) {
      const r = await Area.get("players/restricted", background);
      limited.replaceChildren(table([
        { title: "Name", cell: x => open(x.player), tight: true }, { title: "State", cell: x => marks(x.player), tight: true }, { title: "Since", cell: x => when(x.at), tight: true },
        { title: "Reason", cell: x => x.reason || "", text: true }, { title: "By", cell: x => x.by || "", tight: true }
      ], r.players, "Nobody.", true), r.all ? "" : el("p", { class: "dim" }, "The newest 500."));
    }
    Area.every(30000, restricted);
    name.focus();
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
