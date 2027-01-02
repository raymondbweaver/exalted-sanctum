"use strict";
Area.page({
  id: "news", title: "News",
  show(root) {
    const { el, table } = Area;
    const list = el("div"), place = el("div");
    let items = [];
    const clock = date => date.slice(0, 16).replace("T", " ");
    root.append(el("div", { class: "row" }, el("button", { type: "button", onclick: () => edit(null) }, "Add news")), place, list);

    async function load() {
      items = await Area.get("news");
      list.replaceChildren(table([
        { title: "Date (server)", cell: i => clock(i.date), tight: true },
        { title: "Title", cell: i => i.title },
        { title: "Text", cell: i => { const line = i.text.split(/\r?\n/).find(l => l.trim()) || ""; return line.length > 110 ? line.slice(0, 107) + "..." : line; } },
        { title: "Picture", cell: i => i.image ? "yes" : "", tight: true },
        { title: "", cell: i => el("div", { class: "row tight" }, el("button", { type: "button", onclick: () => edit(i) }, "Edit"), el("button", { type: "button", class: "danger", onclick: () => remove(i) }, "Delete")) }
      ], items, "No news yet.", true));
    }

    async function remove(item) {
      const answer = await Area.confirm({ title: "Delete \"" + item.title + "\"", words: "delete news", button: "Delete it", text: "It goes from the site, the launcher and the game, with its picture. It cannot be brought back." });
      if (!answer) return;
      try { await Area.send("DELETE", "news/" + item.id, answer); Area.say("Deleted."); place.replaceChildren(); } catch (error) { Area.say(error.message, true); }
      await load();
    }

    const HEADING = /^(added|changed|fixed|known|other|removed|improved|new)\b[^.!?:]{0,28}$/i;
    function prose(text) {
      const out = [];
      let rows = null, headed = false;
      for (const line of text.split(/\r?\n/)) {
        const s = line.trim(), item = s.replace(/^[-*\u2022\u2013]\s*/, "");
        if (!s) { if (!headed) rows = null; continue; }
        if (HEADING.test(s)) { out.push(el("h4", null, s === s.toUpperCase() ? s[0] + s.slice(1).toLowerCase() : s)); rows = null; headed = true; }
        else if (headed || item !== s) { if (!rows) out.push(rows = el("ul")); rows.append(el("li", null, item)); }
        else { rows = null; out.push(el("p", null, s)); }
      }
      return out;
    }
    const webAddress = link => { try { const u = new URL(link); return u.protocol === "https:" || u.protocol === "http:" ? u : null; } catch { return null; } };

    function edit(item) {
      const input = (name, attributes) => el("input", { name, ...attributes });
      const title = input("title", { maxlength: 128, required: true, value: item ? item.title : "" });
      const text = el("textarea", { maxlength: 4000, rows: 12 });
      text.value = item ? item.text : "";
      const link = input("link", { maxlength: 256, type: "url", placeholder: "https://", value: item ? item.link : "" });
      const date = input("date", { type: "datetime-local", value: item ? item.date.slice(0, 16) : "" });
      const icon = input("icon", { maxlength: 16, value: item ? item.icon : "" });
      const file = input("picture", { type: "file", accept: "image/png,image/jpeg" });
      const preview = el("div", { class: "item" }), save = el("button", { type: "submit" }, item ? "Save" : "Add it");
      let picture = item && item.image ? el("img", { src: item.image.replace(/^\/news-images\

      function draw() {
        const day = date.value ? new Date(date.value) : new Date(), more = webAddress(link.value.trim());
        preview.replaceChildren(
          el("time", null, day.toLocaleDateString(undefined, { year: "numeric", month: "short", day: "numeric" })),
          el("h3", null, title.value.trim() || "The title"),
          picture || "", ...prose(text.value),
          more ? el("p", null, el("span", { class: "more" }, "Read more on " + more.hostname)) : "");
      }
      file.addEventListener("change", async () => {
        const chosen = file.files[0];
        if (!chosen) return;
        if (chosen.size > 3 * 1048576) { Area.say("The picture can be at most 3 MB.", true); file.value = ""; return; }
        try {
          const bitmap = await createImageBitmap(chosen), canvas = el("canvas", { width: bitmap.width, height: bitmap.height });
          canvas.getContext("2d").drawImage(bitmap, 0, 0);
          picture = canvas;
          draw();
        } catch { Area.say("This is no picture that can be shown. It must be a PNG or a JPEG.", true); file.value = ""; }
      });
      async function dropPicture() {
        if (!await Area.confirm({ title: "Remove the picture", text: "The item stays. The picture is deleted from the server.", button: "Remove it" })) return;
        try { await Area.send("DELETE", "news/" + item.id + "/image"); Area.say("The picture is gone."); picture = null; item.image = ""; drop.remove(); draw(); await load(); } catch (error) { Area.say(error.message, true); }
      }
      const drop = item && item.image ? el("button", { type: "button", onclick: dropPicture }, "Remove the picture") : "";

      let id = item && item.id;
      async function store(event) {
        event.preventDefault();
        save.disabled = true;
        const what = { title: title.value, text: text.value, link: link.value, icon: icon.value, date: date.value || null };
        try {
          if (id) await Area.send("PUT", "news/" + id, what);
          else id = (await Area.send("POST", "news", what)).id;
          if (file.files[0]) await Area.send("POST", "news/" + id + "/image", file.files[0]);
          Area.say(item ? "Saved." : "Added.");
          place.replaceChildren();
        } catch (error) { Area.say(error.message, true); save.disabled = false; }
        await load();
      }

      for (const field of [title, text, link, date]) field.addEventListener("input", draw);
      place.replaceChildren(el("div", { class: "editor" },
        el("form", { onsubmit: store },
          el("h2", null, item ? "Edit news" : "Add news"),
          el("label", null, "Title", title),
          el("label", null, "Text. \"Added\", \"Changed\" or \"Fixed\" on a line of its own begins a list, one item a line.", text),
          el("div", { class: "two" }, el("label", null, "Link (none: empty)", link), el("label", null, "Date, the server's time (empty: " + (item ? "as it is" : "now") + ")", date)),
          el("label", null, "Launcher icon, where there is no picture", icon),
          el("label", null, "Picture, PNG or JPEG, at most 3 MB", file),
          el("div", { class: "row" }, save, el("button", { type: "button", onclick: () => place.replaceChildren() }, "Cancel"), drop)),
        el("section", { "aria-label": "Preview" }, el("h2", null, "As the site shows it"), preview)));
      draw();
      title.focus();
      place.scrollIntoView({ block: "nearest" });
    }
    load().catch(error => Area.say(error.message, true));
  }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
