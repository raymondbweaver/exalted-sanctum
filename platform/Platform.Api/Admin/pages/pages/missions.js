"use strict";
Area.page({
  id: "missions", title: "Missions",
  show(root) {
    const { el, table, when } = Area;
    const list = el("div"), one = el("div");
    let now = null, shown = "";
    const n = value => Number(value).toLocaleString();
    const short = time => when(time).slice(0, 16);
    const button = (text, act, off, danger) => el("button", { type: "button", onclick: act, disabled: off, class: danger ? "danger" : null }, text);
    const rule = tree => tree.rule === "winter" ? "in winter" : tree.rule === "never" ? "never" : "in the season " + tree.rule;
    const whole = text => el("span", { class: "whole" }, text);
    const windowText = s => s.start && s.end ? [whole(short(s.start)), " to ", whole(short(s.end))] : s.start ? ["from ", whole(short(s.start))] : ["until ", whole(short(s.end))];
    const setText = s => !s ? "" : el("span", null, s.off ? "switched off" : "open ", s.off && (s.start || s.end) ? ", window " : "", s.start || s.end ? windowText(s) : "", " (" + s.by + ", ", whole(short(s.at)), ")");

    async function send(path, what, again) {
      try { Area.say("Done: " + (await Area.send("POST", "missions/" + path, what)).done + "."); } catch (error) { Area.say(error.message, true); }
      await load();
      if (again && shown) await find(shown);
    }

    const local = time => time ? when(time).slice(0, 16).replace(" ", "T") : "";
    const utc = text => text ? new Date(text).toISOString() : null;

    async function windowOf(what, season, mission, set) {
      const answer = await Area.confirm({
        title: "When is it open?", button: "Set it",
        text: what + ". This replaces the game's own rule until you remove it. Leave one empty for no limit on that side. Times are this PC's.",
        fields: [{ name: "start", label: "From", value: local(set && set.start), type: "datetime-local" }, { name: "end", label: "Until", value: local(set && set.end), type: "datetime-local" }]
      });
      if (answer) await send("set", { season, mission, off: !!(set && set.off), start: utc(answer.start), end: utc(answer.end) });
    }

    function switches(what, season, mission, set) {
      const off = !!(set && set.off), locked = now.locked;
      const keep = { season, mission, start: set && set.start, end: set && set.end };
      return el("div", { class: "row tight" },
        off ? button("Switch on", () => keep.start || keep.end ? send("set", { ...keep, off: false }) : send("clear", { season, mission }), locked)
          : button("Switch off", () => send("set", { ...keep, off: true }), locked),
        button("Window", () => windowOf(what, season, mission, set), locked),
        set ? button("Back to the game's rule", () => send("clear", { season, mission }), locked) : "");
    }

    const goal = m => [m.needs.map(c => c.text).join("; ") || m.goal, m.seasonal ? " (seasonal characters only)" : ""];
    const reward = m => m.rewards.concat(m.bxp ? n(m.bxp) + " battle pass experience" : []).join(", ");
    const again = m => m.hours ? m.hours % 24 ? "after " + m.hours + " hours" : "after " + m.hours / 24 + " days" : "once";

    async function load(background) {
      now = await Area.get("missions", background);
      list.replaceChildren(
        now.locked ? el("p", { class: "warn" }, "This is a test build on the shared table, so nothing can be changed here.") : "",
        ...now.trees.flatMap(tree => [
          el("h2", null, tree.name + (tree.season ? ", number " + tree.season : "")),
          el("p", { class: "dim" }, "The game opens it " + rule(tree) + (tree.open ? ", which is now." : ", which is not now."), tree.set ? [" Set for all of it: ", setText(tree.set), "."] : ""),
          switches("All missions of " + tree.name, tree.season, 0, tree.set),
          table([
            { title: "Mission", cell: m => m.name + ", number " + m.mission },
            { title: "Now", cell: m => el("span", { class: m.live ? "good" : "dim" }, m.live ? "live" : "closed"), tight: true },
            { title: "Needs", cell: goal },
            { title: "Reward", cell: reward },
            { title: "Again", cell: again, tight: true },
            { title: "Begun", cell: m => n(m.progressed), number: true, tight: true },
            { title: "Claimed", cell: m => n(m.claimed) + (m.claims > m.claimed ? " (" + n(m.claims) + " times)" : ""), number: true, tight: true },
            { title: "Set", cell: m => setText(m.set) },
            { title: "", cell: m => switches(m.name, tree.season, m.mission, m.set) }
          ], tree.missions, "It has no missions.", true)
        ]),
        el("p", { class: "dim" }, "Begun and Claimed count accounts. A mission that is closed counts nothing and cannot be claimed; its progress is kept. The players' window still lists a mission closed inside an open tree, without its progress."));
    }

    async function find(name) {
      let p;
      try { p = await Area.get("missions/player?name=" + encodeURIComponent(name)); } catch (error) { Area.say(error.message, true); return; }
      shown = p.name;
      const act = (m, path, words, title, text) => async () => {
        const answer = await Area.confirm({ title, text, words, button: title });
        if (answer) await send("player/" + path, { account: p.account, season: m.season, mission: m.mission, confirm: answer.confirm }, true);
      };
      const state = m => m.complete ? "done, to be claimed" : m.waiting ? (m.opensAt ? "claimed, again from " + short(m.opensAt) : "claimed") : m.progress.some(v => v > 0) ? "begun" : "";
      one.replaceChildren(
        el("p", null, p.name + ", account " + p.account + (p.online ? ", playing now" : "")),
        table([
          { title: "Mission", cell: m => m.name + ", " + m.tree },
          { title: "Now", cell: m => el("span", { class: m.live ? "good" : "dim" }, m.live ? "live" : "closed"), tight: true },
          { title: "Progress", cell: m => m.needs.map((c, i) => m.progress[i] + " of " + c.amount).join(", "), tight: true },
          { title: "State", cell: state },
          { title: "Claimed", cell: m => m.claims ? m.claims + (m.claims === 1 ? " time" : " times") + (m.claimedAt ? ", last " + short(m.claimedAt) : "") : "" },
          { title: "", cell: m => el("div", { class: "row tight" },
            button("Reset", act(m, "reset", "reset mission", "Reset the mission", m.name + " of " + p.name + ": its progress is lost, and it is open to be done again, also when it was claimed. Rewards already given stay.")),
            button("Complete", act(m, "complete", "complete mission", "Complete the mission", m.name + " of " + p.name + ": it counts as done, and " + p.name + " can claim " + reward(m) + " in the game"
              + (m.live ? "." : ", once the mission is live.") + (m.claims ? " It was claimed before; this lets it be claimed once more." : "") + " A reward that is claimed cannot be taken back here."))) }
        ], p.missions, "No missions.", true));
    }

    const name = el("input", { maxlength: 32, autocomplete: "off", "aria-label": "The player's name", placeholder: "Player's name", required: true });
    root.append(list, el("h2", null, "One player"),
      el("form", { class: "row", onsubmit: event => { event.preventDefault(); find(name.value.trim()); } }, name, el("button", { type: "submit" }, "Look up")), one);
    Area.every(30000, load);
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
