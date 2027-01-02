"use strict";
const form = document.getElementById("enter");
const message = document.getElementById("message");
form.addEventListener("submit", async event => {
  event.preventDefault();
  const button = form.querySelector("button");
  const password = document.getElementById("password"), code = document.getElementById("code");
  button.disabled = true;
  message.textContent = "";
  try {
    const reply = await fetch("api/enter", {
      method: "POST", cache: "no-store", headers: { "Content-Type": "application/json", "X-Site-Request": "1" },
      body: JSON.stringify({ password: password.value, code: code.value })
    });
    if (reply.ok) { location.replace("./" + location.hash); return; }
    code.value = "";
    if (reply.status === 404) { message.textContent = "Your sign-in on the site has ended. Sign in there again first."; return; }
    const body = await reply.json().catch(() => null);
    message.textContent = body && body.message ? body.message : "That did not work (" + reply.status + ").";
    code.focus();
  } catch { message.textContent = "The server did not answer. Try again."; }
  finally { button.disabled = false; }
});
// Last modified by raymond at 11:20 PM EST January 1st, 2027
