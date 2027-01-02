"use strict";
Area.page({
  id: "plugins", title: "Plugins",
  show(root) {
    const { el, table, facts, when } = Area;
    const body = el("div"), upload = el("div");
    let now = null, busy = false;
    const n = value => Number(value).toLocaleString();
    const count = (value, one, many) => n(value) + " " + (value === 1 ? one : many);
    const size = bytes => bytes >= 1048576 ? (bytes / 1048576).toFixed(1) + " MB" : Math.max(1, Math.round(bytes / 1024)) + " KB";
    const button = (text, act, danger) => el("button", { type: "button", onclick: act, class: danger ? "danger" : null }, text);
    const mono = text => el("span", { class: "mono" }, text);

    async function send(path, what, done) {
      try { await Area.send("POST", "plugins/" + path, what); Area.say(done); } catch (error) { Area.say(error.message, true); }
      await load();
    }

    const running = id => {
      for (const w of now.worlds.filter(w => w.set)) {
        const loaded = w.set.loaded.find(p => p.id === id), refused = w.set.refused.find(p => p.id === id);
        if (loaded) return { loaded };
        if (refused) return { refused };
        if (w.set.disabled.includes(id)) return { disabled: true };
      }
      return {};
    };
    const nowText = e => {
      const r = running(e.id);
      if (r.loaded) return el("span", { class: "good" }, "loaded, " + r.loaded.version);
      if (r.refused) return el("span", { class: "bad" }, "refused");
      return now.worlds.some(w => w.set) ? "not loaded" : "not known";
    };
    const nextText = e => {
      const r = running(e.id);
      if (e.problem) return el("span", { class: "bad" }, e.problem);
      if (!now.worlds.some(w => w.set)) return e.on ? "read" : "off";
      if (!e.on) return r.loaded ? el("span", { class: "warn" }, "off") : "off";
      return !r.loaded ? el("span", { class: r.refused ? null : "warn" }, r.refused ? "tried again" : "new") : r.loaded.version !== e.version ? el("span", { class: "warn" }, "version " + e.version) : "the same";
    };

    const off = e => {
      const needed = now.folder.filter(o => o.on && o.needs.includes(e.id));
      return Area.confirm({ title: "Switch " + (e.name || e.id) + " off", button: "Switch it off",
        text: "From the next start it is not loaded. Its items stay with the players, sealed: they cannot be used, dropped or sold until it is back." + (needed.length ? " " + needed.map(o => o.name || o.id).join(", ") + " needs it and will be refused." : "") })
        .then(yes => yes && send("off", { file: e.file }, "Off from the next start."));
    };
    const remove = e => {
      const needed = now.folder.filter(o => o.on && o.needs.includes(e.id));
      return Area.confirm({ title: "Remove " + (e.name || e.id), words: "remove plugin", button: "Remove it",
        text: "It is moved to plugins\\_removed on the server and kept there; nothing here deletes it or brings it back. From the next start it is not loaded. Its items stay with the players, sealed. Its numbers stay its own."
          + (needed.length ? " " + needed.map(o => o.name || o.id).join(", ") + " needs it and will be refused." : "") })
        .then(answer => answer && send("remove", { file: e.file, confirm: answer.confirm }, "Removed, and kept in _removed."));
    };

    function server(w) {
      const s = w.set, title = "Loaded now" + (w.slot ? ", slot " + w.slot : "");
      if (!s) return [el("h2", null, title), el("p", { class: "bad" }, w.error)];
      return [
        el("h2", null, title),
        table([
          { title: "Plugin", cell: p => p.id, tight: true },
          { title: "Version", cell: p => p.version, tight: true },
          { title: "Adds", cell: p => [[p.objects, "object", "objects"], [p.items, "of them an item", "of them items"], [p.grounds, "ground", "grounds"], [p.enemies, "enemy that fights", "enemies that fight"], [p.bosses, "boss", "bosses"],
            [p.dungeons, "open dungeon", "open dungeons"]].filter(c => c[0]).map(c => count(...c)).join(", ") || "nothing" },
          { title: "Players download", cell: p => count(p.clientFiles, "file", "files") + ", " + size(p.clientBytes), tight: true },
          { title: "Closed dungeons", cell: p => p.closed.length ? el("span", { class: "bad" }, p.closed.join("; ")) : "" }
        ], s.loaded, "No plugin is loaded.", true),
        s.refused.length ? [el("h2", null, "Refused at the start"), table([
          { title: "Plugin", cell: p => p.id, tight: true }, { title: "Why", cell: p => p.why, text: true }], s.refused, "", true)] : "",
        facts([
          s.disabled.length && ["Off", s.disabled.join(", ")],
          s.hash && ["Content", [mono(s.hash), ", the same in both servers' logs when they hold the same"]],
          s.freeObjects && ["Numbers left", n(s.freeObjects) + " for objects and items, " + n(s.freeGrounds) + " for grounds"]
        ])
      ].flat();
    }

    async function load(background) {
      now = await Area.get("plugins", background);
      body.replaceChildren(
        ...(now.worlds.length ? now.worlds.flatMap(server) : [el("p", { class: "bad" }, "No world server answers, so what is loaded is not known. The folder can still be changed.")]),
        el("h2", null, "The folder, for the next start"),
        el("p", null, "Both servers read it when they start. A change here counts after a restart of both, from the ", el("a", { href: "#console" }, "Console"), "."),
        table([
          { title: "Plugin", cell: e => e.name && e.name !== e.id ? e.name + " (" + e.id + ")" : e.id },
          { title: "Now", cell: nowText, tight: true },
          { title: "Next start", cell: nextText },
          { title: "Size", cell: e => size(e.bytes) + (e.zip ? ", zip" : ", folder") + (e.files ? ", " + count(e.files, "file", "files") : ""), tight: true },
          { title: "Needs", cell: e => e.needs.join(", ") },
          { title: "In the audit", cell: e => mono(e.ref), tight: true },
          { title: "", cell: e => el("div", { class: "row tight" }, e.on ? button("Switch off", () => off(e)) : button("Switch on", () => send("on", { file: e.file }, "On from the next start.")), button("Remove", () => remove(e), true)) }
        ], now.folder, "The folder has no plugin.", true),
        now.kept.length ? el("details", null, el("summary", null, "Removed and kept (" + now.kept.length + ")"), table([
          { title: "In plugins\\_removed", cell: k => k.file, mono: true, text: true }, { title: "When", cell: k => when(k.at), tight: true }, { title: "In the audit", cell: k => mono(k.ref), tight: true }], now.kept, "", true)) : "");
      if (!busy) waiting(now.waiting);
    }

    const file = el("input", { type: "file", accept: ".zip", "aria-label": "The plugin's zip" });
    const go = el("button", { type: "submit" }, "Upload and check");
    const told = el("p", { class: "dim", role: "status" });
    const result = el("div");

    async function take(event) {
      event.preventDefault();
      const zip = file.files[0];
      if (!zip || busy) return;
      if (now && zip.size > now.maxMb * 1048576) { Area.say("The zip is bigger than " + now.maxMb + " MB.", true); return; }
      busy = true; go.disabled = true; result.replaceChildren();
      told.textContent = "Uploading and checking. This takes up to a minute.";
      try {
        const answer = await Area.send("POST", "plugins/upload", zip);
        told.textContent = "";
        waiting(answer);
        file.value = "";
      } catch (error) { told.textContent = ""; result.replaceChildren(el("p", { class: "bad" }, "Refused: " + error.message)); }
      busy = false; go.disabled = false;
    }

    let drawn = "";
    function waiting(w) {
      if (!w) { if (drawn) result.replaceChildren(); drawn = ""; return; }
      if (drawn === w.upload && result.childElementCount) return;
      drawn = w.upload;
      const there = now ? now.folder.filter(e => e.id === w.id) : [];
      const verdict = { ok: ["good", "The servers would load it."], closed: ["warn", "The servers would load it, and " + count(w.closed, "dungeon of it stays", "dungeons of it stay") + " closed."],
        refused: ["bad", "The servers would refuse it, so it is not installed."] }[w.verdict] || ["bad", "It could not be checked, so it is not installed."];
      result.replaceChildren(
        facts([
          ["Plugin", (w.name && w.name !== w.id ? w.name + " (" + w.id + ")" : w.id) + (w.version ? ", version " + w.version : ", without a version")],
          there.length && ["Takes the place of", there.map(e => "version " + (e.version || "?") + (e.on ? "" : ", which is off")).join("; ") + ", which is kept in _removed"],
          ["File", [size(w.bytes) + ", sha-256 ", mono(w.sha256)]],
          ["Uploaded", when(w.at) + " by " + w.by + "; it waits an hour"],
          ["The checker", el("span", { class: verdict[0] }, verdict[1] + (w.warnings ? " " + count(w.warnings, "warning", "warnings") + "." : ""))]
        ]),
        el("pre", { tabindex: "0", "aria-label": "The checker's report" }, w.report),
        el("div", { class: "row" },
          w.loads ? button("Install it", () => install(w)) : "",
          button("Throw the upload away", () => send("discard", { upload: w.upload }, "The upload is gone."))));
    }

    const install = w => Area.confirm({
      title: "Install " + (w.name || w.id), words: "install plugin", button: "Install it",
      text: el("div", null,
        el("p", null, "It goes into the plugins folder" + (w.enabled ? "" : ", switched off by its own plugin.json") + ". Both servers load it at their next start, not before."),
        el("p", null, "The first start with it gives every new item, enemy and ground of it a number, for good: a number is never given again, also when the plugin is removed. Everything under its client folder can then be read by every player."))
    }).then(answer => answer && send("install", { upload: w.upload, confirm: answer.confirm }, "Installed, from the next start."));

    upload.append(el("h2", null, "A new plugin, or a new version"),
      el("p", null, "Its zip is read and checked first, as the servers check it. Nothing is installed until you say so below the report."),
      el("form", { class: "row", onsubmit: take }, file, go), told, result);
    root.append(body, upload);
    Area.every(30000, load);
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
