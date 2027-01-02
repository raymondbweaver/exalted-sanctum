"use strict";
Area.page({
  id: "console", title: "Console",
  show(root) {
    const { el, table } = Area;
    let commands = [], given = [], at = 0;

    const line = el("input", { id: "line", autocomplete: "off", autocapitalize: "off", spellcheck: "false", maxlength: 300, placeholder: "A command, as in the game's chat", "aria-label": "Command", "aria-describedby": "help" });
    const help = el("p", { id: "help", class: "dim" });
    const answers = el("div", { class: "log answers", role: "log", "aria-live": "polite", tabindex: "0" });
    const roll = el("button", { type: "button", onclick: askRoll }, "Roll");
    const state = el("p", { class: "dim" });
    const out = el("div");
    root.append(
      el("div", { class: "row" },
        el("button", { type: "button", onclick: askRestart }, "Restart"),
        el("button", { type: "button", onclick: askDrain }, "Drain"),
        el("button", { type: "button", onclick: () => run("restart cancel") }, "Cancel a restart"),
        roll),
      state, out,
      el("h2", null, "Command"),
      answers,
      el("form", { class: "row line", onsubmit: event => { event.preventDefault(); const text = line.value.trim(); if (text) { line.value = ""; hint(); run(text); } } }, line, el("button", { type: "submit" }, "Give")),
      help);
    Area.tail(out, { size: "half", log: list => list.filter(l => /^world(-[ab])?$/.test(l.name)).sort((a, b) => a.written < b.written ? 1 : -1)[0] || list[0] });

    const typed = () => line.value.replace(/^\
    const matching = () => commands.filter(c => c.name.toLowerCase().startsWith(typed()));
    function hint() {
      const found = line.value.includes(" ") ? commands.filter(c => c.name.toLowerCase() === typed()) : matching();
      help.replaceChildren(...(found.length === 1
        ? [el("b", { class: "mono" }, ("/" + found[0].name + " " + found[0].usage).trim()), ": " + found[0].about + "."]
        : [found.length ? found.map(c => "/" + c.name).join("  ") : "The console has no such command."]));
    }
    line.addEventListener("input", hint);
    line.addEventListener("keydown", event => {
      if (event.key === "Tab" && line.value && !line.value.includes(" ")) {
        const found = matching();
        if (found.length) { event.preventDefault(); line.value = "/" + found[0].name + (found[0].usage ? " " : ""); hint(); }
      } else if (event.key === "ArrowUp" && at > 0) { event.preventDefault(); line.value = given[--at]; hint(); }
      else if (event.key === "ArrowDown" && at < given.length) { event.preventDefault(); line.value = given[++at] || ""; hint(); }
    });

    function said(text, kind) {
      answers.append(el("div", { class: kind }, text));
      while (answers.childElementCount > 500) answers.firstElementChild.remove();
      answers.scrollTop = answers.scrollHeight;
    }

    async function run(text, confirm) {
      text = "/" + text.replace(/^\/+/, "");
      if (!confirm) { if (given[given.length - 1] !== text) given.push(text); at = given.length; said("> " + text, "dim"); }
      try {
        const reply = await Area.send("POST", "console/run", { text, confirm });
        if (reply.confirm) {
          const answer = await Area.confirm({ title: text, text: "This is felt by players.", words: reply.confirm, button: "Give it" });
          if (answer) await run(text, answer.confirm); else said("Not given.", "dim");
          return;
        }
        for (const server of reply.answers)
          for (const l of server.lines) said((server.slot ? "slot " + server.slot + ": " : "") + l, server.ok ? null : "bad");
      } catch (error) { said(error.message, "bad"); }
    }

    async function askRestart() {
      const answer = await Area.confirm({ title: "Restart the world server", words: "restart", button: "Restart it", text: "Everyone is saved and let go; it is back in about a minute. With minutes, the players see the countdown first.",
        fields: [{ name: "minutes", label: "Minutes of countdown, 1 to 60 (empty: 10 seconds)", max: 2 }] });
      if (answer) { said("> /restart " + answer.minutes, "dim"); run("restart " + answer.minutes, answer.confirm); }
    }
    async function askDrain() {
      const answer = await Area.confirm({ title: "Drain the world server", words: "drain", button: "Drain it", text: "New sign-ins are refused and everyone is told. It saves everyone and restarts once it is empty, or at the end of the time.",
        fields: [{ name: "seconds", label: "Seconds, 1 to 3600 (empty: 120)", max: 4 }] });
      if (answer) { said("> /drain " + answer.seconds, "dim"); run("drain " + answer.seconds, answer.confirm); }
    }
    async function askRoll() {
      const answer = await Area.confirm({ title: "Roll onto the files in the folder", words: "roll", button: "Roll", text: "The service restarts the account server and the platform, starts the other slot and hands the players over. This page is away for a few seconds." });
      if (!answer) return;
      try { await Area.send("POST", "console/roll", answer); Area.say("Asked of the service. The line under the buttons says how it ends."); } catch (error) { Area.say(error.message, true); }
    }

    Area.every(10000, async background => {
      const c = await Area.get("console", background);
      commands = c.commands || [];
      if (document.activeElement !== line) hint();
      roll.disabled = !(c.service && c.slots);
      const running = c.servers.map(s => (s.slot ? "slot " + s.slot : "The world server") + (!s.ok ? ": " + s.error : s.draining ? " is draining" : " takes players"));
      state.textContent = (running.join("; ") || "No world server answers.") + (running.length && !/\.$/.test(running.join("; ")) ? ". " : " ")
        + (c.service ? c.slots ? "" : "No roll: the world server runs without slots (serviceSlots in wServer.cfg)." : "No roll: the Windows service does not run this server.")
        + (c.rollAsked ? " A roll is asked for." : "") + (c.rollResult ? " The last roll: " + c.rollResult : "");
    });
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
