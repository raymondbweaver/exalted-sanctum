"use strict";
const parameters = new URLSearchParams(location.hash.slice(1));
let token = parameters.get("token");
const purpose = parameters.get("purpose");
history.replaceState(null, "", location.pathname);
const form = document.getElementById("form");
const message = document.getElementById("message");
const button = document.getElementById("submit");
const password = document.getElementById("password");
const confirm = document.getElementById("confirm");
document.getElementById("show-password").addEventListener("change", event => {
  password.type = confirm.type = event.target.checked ? "text" : "password";
});
if (!/^[a-f0-9]{64}$/i.test(token || "") || !["reset", "verify"].includes(purpose)) {
  message.textContent = "This link is no longer available. Open the full link from your latest email, or request a new one from the game.";
} else {
  document.getElementById("title").textContent = purpose === "reset" ? "Reset password" : "Verify email";
  document.getElementById("passwords").hidden = purpose !== "reset";
  password.required = confirm.required = purpose === "reset";
  button.textContent = purpose === "reset" ? "Reset password" : "Verify email";
  message.textContent = purpose === "reset" ? "Choose a new password with 8 to 128 characters." : "Confirm that you own the email address that received this link.";
  form.hidden = false;
}
form.addEventListener("submit", async event => {
  event.preventDefault();
  if (purpose === "reset" && password.value !== confirm.value) {
    message.textContent = "The passwords do not match.";
    return;
  }
  if (purpose === "reset" && (password.value.length < 8 || password.value.length > 128)) {
    message.textContent = "Use a password with 8 to 128 characters."; return;
  }
  button.disabled = true; button.textContent = "Please wait…";
  try {
    const response = await fetch("/api/v1/recovery/" + (purpose === "reset" ? "reset-password" : "verify-email"), {
      method: "POST", headers: { "Content-Type": "application/json" },
      body: JSON.stringify(purpose === "reset" ? { token, newPassword: password.value } : { token })
    });
    if (response.ok) {
      document.getElementById("title").textContent = purpose === "reset" ? "Password updated" : "Email verified";
      token = null;
      password.value = confirm.value = "";
      form.hidden = true;
      message.textContent = purpose === "reset" ? "Password reset. Sign into the game with your new password." : "Email verified. Sign into the game again to refresh your account.";
    } else {
      message.textContent = response.status === 429 ? "Too many requests. Try again shortly." : response.status >= 500 ? "The account service is temporarily unavailable. Please try again." : "This link has expired or has already been used. Return to the game and request a new link.";
      form.hidden = response.status < 500 && response.status !== 429;
      button.disabled = false; button.textContent = "Try again";
    }
  } catch {
    message.textContent = "The account service could not be reached. Try again.";
    button.disabled = false; button.textContent = "Try again";
  }
});
// Last modified by raymond at 12:52 AM EST December 6th, 2026
