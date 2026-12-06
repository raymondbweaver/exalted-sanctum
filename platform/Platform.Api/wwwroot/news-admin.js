"use strict";
const $ = id => document.getElementById(id);
const message = $("message");
let tokens = null;
let editing = null;
let editingImage = "";
const MAX_PICTURE = 3 * 1024 * 1024;

function say(text) { message.textContent = text; }

async function call(path, options = {}, retried = false) {
  const headers = Object.assign({ "Content-Type": "application/json" }, options.headers || {});
  if (tokens) headers.Authorization = "Bearer " + tokens.accessToken;
  const response = await fetch(path, Object.assign({}, options, { headers }));
  if (response.status === 401 && tokens && !retried) {
    const refresh = await fetch("/api/v1/auth/refresh", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ refreshToken: tokens.refreshToken }) });
    if (refresh.ok) { tokens = await refresh.json(); return call(path, options, true); }
    signedOut("Your sign-in ended. Sign in again.");
  }
  return response;
}

async function reason(response, fallback) {
  try { const body = await response.json(); if (body && body.message) return body.message; } catch { }
  return response.status === 429 ? "Too many requests. Try again shortly." : response.status >= 500 ? "The service is unavailable right now. Try again." : fallback;
}

function signedOut(text) {
  tokens = null; editing = null;
  $("editor").hidden = true; $("signin").hidden = false;
  $("list").replaceChildren();
  say(text);
}

$("signin").addEventListener("submit", async event => {
  event.preventDefault();
  const button = event.submitter || $("signin").querySelector("button");
  button.disabled = true;
  try {
    const login = await fetch("/api/v1/auth/login", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ username: $("login").value.trim(), password: $("password").value }) });
    $("password").value = "";
    if (!login.ok) { say(login.status === 401 ? "Wrong email, account name or password." : await reason(login, "Could not sign in.")); return; }
    tokens = await login.json();
    const me = await (await call("/api/v1/auth/me")).json();
    if (me.rank < 7) {
      await call("/api/v1/auth/logout", { method: "POST" });
      signedOut("This account is rank " + me.rank + ". Only rank 7 accounts can write the news.");
      return;
    }
    $("who").textContent = "Signed in as " + me.username + " (rank " + me.rank + ")";
    $("signin").hidden = true; $("editor").hidden = false;
    say("Add an item, or edit or remove one below.");
    clearForm();
    await load();
  } catch { say("The service could not be reached. Try again."); }
  finally { button.disabled = false; }
});

$("signout").addEventListener("click", async () => {
  try { await call("/api/v1/auth/logout", { method: "POST" }); } catch { }
  signedOut("Signed out.");
});

$("text").addEventListener("input", () => { $("count").textContent = $("text").value.length; });

function localInput(value) {
  return value ? String(value).slice(0, 16) : "";
}

function showCurrent(path) {
  editingImage = path || "";
  $("current").hidden = !editingImage;
  if (editingImage) $("current-picture").src = editingImage;
  else $("current-picture").removeAttribute("src");
  $("remove-picture").checked = false;
}

function clearForm() {
  editing = null;
  for (const id of ["title", "text", "link", "date", "icon"]) $(id).value = "";
  $("picture").value = "";
  showCurrent("");
  $("count").textContent = "0";
  $("item-title").textContent = "Add news"; $("save").textContent = "Add"; $("cancel").hidden = true;
}

$("cancel").addEventListener("click", () => { clearForm(); say("Edit cancelled."); });

$("item").addEventListener("submit", async event => {
  event.preventDefault();
  const body = { title: $("title").value.trim(), text: $("text").value.trim(), link: $("link").value.trim(), icon: $("icon").value.trim(), date: $("date").value || null };
  const picture = $("picture").files[0] || null;
  if (picture && picture.type !== "image/png" && picture.type !== "image/jpeg") { say("The picture must be a PNG or a JPEG."); return; }
  if (picture && picture.size > MAX_PICTURE) { say("The picture can be at most 3 MB; this one is " + (picture.size / 1048576).toFixed(1) + " MB."); return; }
  $("save").disabled = true;
  try {
    const response = await call(editing == null ? "/api/v1/admin/news" : "/api/v1/admin/news/" + editing, { method: editing == null ? "POST" : "PUT", body: JSON.stringify(body) });
    if (!response.ok) { say(await reason(response, "Could not save the item.")); return; }
    const id = editing == null ? (await response.json()).id : editing;
    if (picture) {
      const sent = await call("/api/v1/admin/news/" + id + "/image", { method: "POST", headers: { "Content-Type": picture.type }, body: picture });
      if (!sent.ok) { say("Saved: " + body.title + ", but the picture was not: " + await reason(sent, "Could not store the picture.")); await load(); return; }
    } else if (editing != null && editingImage && $("remove-picture").checked) {
      await call("/api/v1/admin/news/" + id + "/image", { method: "DELETE" });
    }
    say(editing == null ? "Added: " + body.title : "Saved: " + body.title);
    clearForm();
    await load();
  } catch { say("The service could not be reached. Try again."); }
  finally { $("save").disabled = false; }
});

async function load() {
  const response = await call("/api/v1/admin/news");
  if (!response.ok) { say(await reason(response, "Could not read the news.")); return; }
  const items = await response.json();
  const list = $("list");
  list.replaceChildren();
  if (items.length === 0) { const li = document.createElement("li"); li.textContent = "No news yet."; list.append(li); }
  items.forEach((item, index) => {
    const li = document.createElement("li");
    if (index < 7) li.className = "shown";
    const head = document.createElement("div"); head.className = "head";
    const title = document.createElement("span"); title.className = "title"; title.textContent = item.title;
    const date = document.createElement("span"); date.className = "date"; date.textContent = localInput(item.date).replace("T", " ") + (index < 7 ? "" : " (not shown)");
    head.append(title, date);
    const text = document.createElement("p"); text.className = "text"; text.textContent = item.text.length > 300 ? item.text.slice(0, 300) + "... (" + item.text.length + " characters)" : item.text;
    const meta = document.createElement("p"); meta.className = "meta";
    meta.textContent = [item.link ? "Link: " + item.link : "", item.icon ? "Icon: " + item.icon : ""].filter(Boolean).join("  ·  ");
    const actions = document.createElement("div"); actions.className = "actions";
    const edit = document.createElement("button"); edit.type = "button"; edit.className = "secondary"; edit.textContent = "Edit";
    edit.addEventListener("click", () => {
      editing = item.id;
      $("title").value = item.title; $("text").value = item.text; $("link").value = item.link; $("icon").value = item.icon; $("date").value = localInput(item.date);
      $("count").textContent = item.text.length;
      $("picture").value = ""; showCurrent(item.image);
      $("item-title").textContent = "Edit news"; $("save").textContent = "Save"; $("cancel").hidden = false;
      $("title").focus(); say("Editing: " + item.title);
    });
    const remove = document.createElement("button"); remove.type = "button"; remove.className = "danger"; remove.textContent = "Remove";
    remove.addEventListener("click", async () => {
      if (!confirm("Remove \"" + item.title + "\"? This cannot be undone.")) return;
      const response = await call("/api/v1/admin/news/" + item.id, { method: "DELETE" });
      if (!response.ok) { say(await reason(response, "Could not remove the item.")); return; }
      if (editing === item.id) clearForm();
      say("Removed: " + item.title);
      await load();
    });
    actions.append(edit, remove);
    li.append(head, text);
    if (item.image) { const img = document.createElement("img"); img.className = "picture"; img.src = item.image; img.alt = "Picture of " + item.title; li.append(img); }
    if (meta.textContent) li.append(meta);
    li.append(actions);
    list.append(li);
  });
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
