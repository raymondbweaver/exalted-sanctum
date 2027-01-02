"use strict";
Area.page({
  id: "overview", title: "Overview",
  show(root) {
    const { el, table, facts, when, since } = Area;
    const body = el("div");
    root.append(body);
    const state = (good, yes, no) => el("span", { class: good ? "good" : "bad" }, good ? yes : no);
    const mb = n => n === null || n === undefined ? "" : n.toLocaleString() + " MB";
    const rank = n => n === 7 ? "admin" : n === 6 ? "staff" : "";

    function servers(o) {
      const rows = [];
      for (const w of o.world.servers) {
        const s = w.status, name = "World server" + (w.slot ? ", slot " + w.slot : "");
        rows.push(!s ? { name, state: state(false, "", "no answer"), note: w.error }
          : { name, state: s.draining ? el("span", { class: "warn" }, "draining") : state(true, "running"), version: s.version, start: s.startedAt, memory: s.workingSetMb,
              note: "port " + s.port + (s.testBuild ? ", TEST BUILD" : "") });
      }
      if (!o.world.servers.length)
        rows.push({ name: "World server", state: state(false, "", o.world.listening ? "no channel" : "not running"),
          note: o.world.listening ? "Port " + o.world.port + " listens, but the server started without adminSite:true. Restart it." : "Nothing listens on port " + o.world.port + "." });
      const a = o.account;
      rows.push({ name: "Account server", state: state(a.listening, "running", "not running"), start: a.process && a.process.startedAt, memory: a.process && a.process.workingSetMb, note: "port " + a.port });
      rows.push({ name: "Platform", state: state(true, "running"), start: o.platform.process.startedAt, memory: o.platform.process.workingSetMb, note: "answers this page" });
      if (o.service) rows.push({ name: "Windows service", state: state(true, "running"), start: o.service.startedAt, memory: o.service.workingSetMb, note: "restarts the three above" });
      rows.push({ name: "Database", state: state(o.database.ok, "running", "no answer"), version: o.database.version, note: "answered in " + o.database.ms + " ms" });
      return table([
        { title: "Server", cell: r => r.name, tight: true },
        { title: "State", cell: r => r.state, tight: true },
        { title: "Version", cell: r => r.version || "", tight: true },
        { title: "Up", cell: r => r.start ? el("span", { title: when(r.start) }, since(r.start)) : "", tight: true },
        { title: "Memory", cell: r => mb(r.memory), number: true, tight: true },
        { title: "Notes", cell: r => r.note || "" }
      ], rows, "", true);
    }

    function world(w) {
      const s = w.status, t = s.tick, stuck = s.loopAgeMs > 2000;
      return [
        el("h2", null, "World server" + (w.slot ? ", slot " + w.slot : "")),
        facts([
          ["Players", s.online + " of " + s.maxPlayers],
          ["Realms", s.worlds.filter(x => x.realm).map(x => x.name + " (" + x.players + ")").join(", ") || "none open"],
          ["Worlds", s.worldCount],
          t && ["Tick", el("span", { class: t.busy95Ms >= t.budgetMs ? "bad" : t.busy95Ms * 2 >= t.budgetMs ? "warn" : null },
            t.busyAverageMs + " ms on average, 95% under " + t.busy95Ms + " ms, worst " + t.busyMaxMs + " ms, of " + t.budgetMs + " ms")],
          t && ["Ticks over budget", t.overBudget + " of " + t.ticks + " in the last 10 s" + (t.late ? ", " + t.late + " began a tick late" : "")],
          stuck && ["Logic thread", el("span", { class: "bad" }, "has not begun a tick for " + (s.loopAgeMs / 1000).toFixed(1) + " s")],
          ["Memory", mb(s.workingSetMb) + ", " + mb(s.heapMb) + " of it objects in use; the machine's memory is " + s.pcMemoryPercent + "% taken"]
        ])
      ];
    }

    Area.every(5000, async background => {
      const o = await Area.get("overview", background);
      const live = o.world.servers.filter(w => w.status);
      const players = live.flatMap(w => w.status.players).sort((a, b) => a.name.localeCompare(b.name));
      const online = live.reduce((n, w) => n + w.status.online, 0);
      const disk = o.disk;
      body.replaceChildren(
        el("p", { class: "dim" }, (o.deployed ? "Deployed: v" + o.deployed.replace(/^v/, "") + ". " : ""), "Read at " + when(o.at).slice(11) + ", every 5 seconds."),
        servers(o),
        disk ? el("p", { class: disk.freeGb < 5 ? "bad" : disk.freeGb < 20 ? "warn" : "dim" }, "Disk " + disk.name + " " + disk.freeGb + " GB free of " + disk.totalGb + " GB") : "",
        ...live.flatMap(world),
        el("h2", null, "Players online (" + online + ")"),
        table([
          { title: "Name", cell: p => p.name, tight: true },
          { title: "World", cell: p => p.world },
          { title: "Rank", cell: p => rank(p.rank), tight: true }
        ], players, "Nobody is online."),
        players.length < online ? el("p", { class: "dim" }, "The first " + players.length + " are shown.") : "",
        el("h2", null, "Last errors"),
        table([
          { title: "Time (server)", cell: e => e.time, tight: true, mono: true },
          { title: "Log", cell: e => e.log, tight: true },
          { title: "Line", cell: e => e.text, text: true, mono: true }
        ], o.errors, "No error in the logs.", true));
    });
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
