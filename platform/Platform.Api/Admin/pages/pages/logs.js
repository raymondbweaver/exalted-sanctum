"use strict";
Area.page({
  id: "logs", title: "Logs",
  show(root) {
    const { el, table, when } = Area;
    const out = el("div"), list = el("div");
    const log = el("select", { "aria-label": "Log to save" });
    const from = el("input", { type: "datetime-local", "aria-label": "From", required: true });
    const to = el("input", { type: "datetime-local", "aria-label": "To", required: true });
    const zone = el("span", { class: "dim" });
    root.append(out,
      el("h2", null, "Save a part of a log"),
      el("form", { class: "row", onsubmit: save }, log, el("label", null, "from ", from), el("label", null, "to ", to), el("button", { type: "submit" }, "Save as zip"), zone),
      el("h2", null, "All logs"), list);

    Area.tail(out, {
      onlog: name => { log.value = name; },
      onlist: all => {
        log.append(...all.logs.map(l => el("option", { value: l.name }, l.title)));
        zone.textContent = "The server's time, " + all.now.slice(11, 16) + " now " + all.zone.replace(/ .*/, "") + ".";
        const now = all.now.replace(" ", "T");
        const day = new Date(now + "Z"); day.setUTCDate(day.getUTCDate() - 1);
        from.value = day.toISOString().slice(0, 16);
        to.value = now.slice(0, 11) + "23:59";
        list.replaceChildren(table([
          { title: "Log", cell: l => l.title, tight: true },
          { title: "Size", cell: l => l.bytes < 1e6 ? Math.ceil(l.bytes / 1000).toLocaleString() + " KB" : (l.bytes / 1e6).toFixed(1) + " MB", number: true, tight: true },
          { title: "Last written", cell: l => when(l.written) }
        ], all.logs, "No log is there yet.", true));
      }
    });

    async function save(event) {
      event.preventDefault();
      const button = event.submitter;
      button.disabled = true;
      Area.say("Making the zip.");
      try {
        const reply = await fetch("api/logs/export?log=" + encodeURIComponent(log.value) + "&from=" + encodeURIComponent(from.value) + "&to=" + encodeURIComponent(to.value), { cache: "no-store" });
        if (reply.status === 404) { location.reload(); return; }
        if (!reply.ok) { const why = await reply.json().catch(() => null); throw new Error(why && why.message ? why.message : "That failed (" + reply.status + ")."); }
        const link = el("a", { href: URL.createObjectURL(await reply.blob()), download: (/filename="?([\w.-]+)/.exec(reply.headers.get("Content-Disposition") || "") || [0, log.value + ".zip"])[1] });
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 60000);
        Area.say("Saved.");
      } catch (error) { Area.say(error.message, true); }
      finally { button.disabled = false; }
    }
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
