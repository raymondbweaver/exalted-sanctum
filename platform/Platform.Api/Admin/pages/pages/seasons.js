"use strict";
Area.page({
  id: "seasons", title: "Seasons",
  show(root) {
    const { el, table, facts, when } = Area;
    const body = el("div");
    root.append(body);
    let now = null;
    const n = value => Number(value).toLocaleString();
    const count = (value, one, many) => n(value) + " " + (value === 1 ? one : many);
    const left = end => {
      const minutes = Math.floor((new Date(end) - Date.now()) / 60000);
      return minutes <= 0 ? "over" : minutes >= 2880 ? Math.floor(minutes / 1440) + " days left" : minutes >= 120 ? Math.floor(minutes / 60) + " hours left" : minutes + " min left";
    };
    const ends = end => [when(end).slice(0, 16), " (", left(end), ")"];

    const converts = [
      "Every living seasonal character becomes a regular one, for good, and keeps what it carries. Items made for the season alone are taken away or exchanged, as each item says.",
      "The seasonal Vault's and Materials Storage's items go to the Seasonal Spoils; the seasonal Potion Rack's and Gift Chest's go to the Gift Chest.",
      "Bought Vault chests stay, as empty regular ones while there is room. The rack's slots and the dust caps do not. Dust is added up to the regular cap. The forge starts over; its blueprints stay."
    ];

    async function change(path, ask) {
      const answer = await Area.confirm(ask);
      if (!answer) return;
      if ("days" in answer) answer.days = Number(answer.days);
      try { Area.say("Done: " + (await Area.send("POST", "seasons/" + path, answer)).done + "."); }
      catch (error) { Area.say(error.message, true); }
      await load();
    }

    function stop() {
      const r = now.running, pass = r.pass;
      return change("stop", {
        title: "Stop " + r.name, words: "stop season", button: "Stop the season",
        text: el("div", null,
          el("p", null, "It ends now, for everybody. " + count(r.characters, "seasonal character", "seasonal characters") + " of " + count(r.accounts, "account", "accounts") + " are changed: "
            + r.online + " now online within seconds, the others when they next sign in. Until then nothing of theirs is touched."),
          el("ul", null, converts.map(line => el("li", null, line)),
            pass ? el("li", null, "The battle pass closes. " + (pass.unclaimed ? count(pass.unclaimed, "reward has", "rewards have") + " been reached and not claimed: nobody is sent them, and they cannot be claimed" : "Rewards not claimed by then cannot be claimed")
              + " unless Extend takes this same season up again. The experience and the claims stay on record.") : null,
            el("li", null, "Missions that belong to the season close; their progress stays on record. Season-long accelerators end.")),
          el("p", null, "Extend can take the season up again later, with its battle pass. The characters changed by then stay regular."))
      });
    }

    const start = () => change("start", {
      title: "Start a season", words: "start season", button: "Start it",
      text: el("div", null,
        el("p", null, "It begins now, for everybody. A name of the game's data brings that season's battle pass and missions: " + now.data.map(s => s.name).join(", ") + ". Any other name has neither."),
        el("p", null, "It is a new season even under an old name: battle pass experience starts at 0." + (now.last ? " To go on with " + now.last.name + " and what players earned in it, use Extend instead." : ""))),
      fields: [{ name: "name", label: "Name", value: "", max: 64, required: true, options: now.data.map(s => s.name) }, { name: "days", label: "Days (1 to " + now.mostDays + ")", value: "30", max: 3, type: "number", required: true }]
    });

    const extend = () => change("extend", {
      title: now.running ? "Extend " + now.running.name : "Take up " + now.last.name + " again", words: "extend season", button: now.running ? "Extend it" : "Take it up",
      text: now.running ? "The season and its battle pass end that many days later. An end cannot be brought forward again, only stopped."
        : "The season that ended last runs again from now for that many days, with its battle pass, everyone's experience in it and their claims. Characters that became regular since it ended stay regular.",
      fields: [{ name: "days", label: "Days (1 to " + now.mostDays + ")", value: "7", max: 3, type: "number", required: true }]
    });

    const endOne = () => change("end", {
      title: "End the season for one player", words: "end season", button: "End it for them",
      text: el("div", null, el("p", null, "The season runs on for everybody else. For this player it is settled at once when they are online, through the Nexus, and otherwise when they next sign in:"),
        el("ul", null, converts.map(line => el("li", null, line)), el("li", null, "Their battle pass goes on: it is the account's."))),
      fields: [{ name: "name", label: "The player's name", value: "", max: 32, required: true }]
    });

    function running() {
      const r = now.running, pass = r && r.pass;
      if (!r) return [el("p", null, "No season is running. Players can make regular characters only." + (now.last ? " The last one was " + now.last.name + ", which ended " + when(now.last.end).slice(0, 16) + "." : ""))];
      return [
        facts([
          ["Season", r.name + ", number " + r.id],
          r.start && ["Began", when(r.start).slice(0, 16)],
          ["Ends", ends(r.end)],
          ["Seasonal characters", n(r.characters) + " alive, of " + count(r.accounts, "account", "accounts") + ", " + r.online + " playing now"],
          !pass && ["Battle pass", r.inData ? "none now" : "none: the game's data has no season of this name"]
        ]),
        pass ? [el("h2", null, "Battle pass: " + pass.name),
          facts([
            ["Ends", ends(pass.end)],
            ["Accounts with experience", n(pass.accounts)],
            ["Experience", n(pass.average) + " on average, " + n(pass.most) + " at most"],
            ["Rewards", n(pass.claims) + " claimed, " + n(pass.unclaimed) + " reached and not claimed"]
          ]),
          el("p", { class: "dim" }, "Of players who are online, what they earned since their last save is not in it yet."),
          el("details", null, el("summary", null, "Every reward"), table([
            { title: "Number", cell: m => m.n, number: true, tight: true }, { title: "Experience", cell: m => n(m.cost), number: true, tight: true },
            { title: "Reached", cell: m => n(m.reached), number: true, tight: true }, { title: "Claimed", cell: m => n(m.claimed), number: true, tight: true }], pass.milestones, "None."))] : ""
      ].flat();
    }

    async function load(background) {
      now = await Area.get("seasons", background);
      const open = !!(body.querySelector("details") || {}).open;
      const button = (text, act, off, danger) => el("button", { type: "button", onclick: act, disabled: off, class: danger ? "danger" : null }, text);
      body.replaceChildren(
        ...running(),
        now.locked ? el("p", { class: "warn" }, "This is a test build on the shared calendar, so nothing can be changed here.") : "",
        el("div", { class: "row above" },
          now.running ? button("Extend", extend, now.locked) : button("Start a season", start, now.locked),
          !now.running && now.last ? button("Take the last one up again", extend, now.locked) : "",
          button("End it for one player", endOne),
          now.running ? button("Stop the season", stop, now.locked, true) : ""),
        el("h2", null, "The calendar"),
        table([
          { title: "Season", cell: s => s.name },
          { title: "Number", cell: s => s.id, number: true, tight: true },
          { title: "State", cell: s => el("span", { class: s.state === "running" ? "good" : null }, s.state), tight: true },
          { title: "Begins", cell: s => when(s.start).slice(0, 16), tight: true },
          { title: "Ends", cell: s => when(s.end).slice(0, 16), tight: true },
          { title: "Battle pass", cell: s => s.pass },
          { title: "Characters", cell: s => n(s.characters), number: true, tight: true },
          { title: "To settle", cell: s => s.state === "over" && s.storages ? count(s.storages, "account", "accounts") : "", tight: true }
        ], now.seasons, "No season yet.", true),
        el("p", { class: "dim" }, "To settle: accounts that still hold something of a season that is over. Each is changed when it next signs in."),
        el("h2", null, "Seasons in the game's data"),
        table([
          { title: "Season", cell: s => s.name },
          { title: "Battle passes", cell: s => s.passes.join(", ") },
          { title: "Missions", cell: s => s.missions, number: true, tight: true },
          { title: "Its own dates", cell: s => (s.start ? when(s.start).slice(0, 10) : "?") + " to " + when(s.end).slice(0, 10), tight: true },
          { title: "In the calendar", cell: s => s.used ? "yes" : "no", tight: true }
        ], now.data, "None.", true),
        el("p", { class: "dim" }, "Times are this PC's. A server that starts adds a season of the data whose dates are not over yet."));
      if (open && body.querySelector("details")) body.querySelector("details").open = true;
    }
    Area.every(20000, load);
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
