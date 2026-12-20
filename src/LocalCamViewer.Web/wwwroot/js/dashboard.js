(function () {
  async function refreshStatus() {
    try {
      const response = await fetch("/status/summary", { headers: { Accept: "application/json" } });
      if (!response.ok) return;
      const data = await response.json();
      for (const camera of data.cameras || []) {
        const badge = document.querySelector(`[data-status-for="${camera.id}"]`);
        if (!badge) continue;
        badge.textContent = camera.online ? "online" : "offline";
        badge.classList.toggle("text-bg-success", camera.online);
        badge.classList.toggle("text-bg-danger", !camera.online);
        badge.classList.toggle("text-bg-secondary", false);
      }
    } catch {
      // LAN viewer should keep running even if a status poll fails.
    }
  }

  document.querySelectorAll(".snapshot-form").forEach((form) => {
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      const button = form.querySelector("button");
      const original = button.textContent;
      button.disabled = true;
      button.textContent = "Saving…";
      try {
        const response = await fetch(form.action, {
          method: "POST",
          body: new FormData(form),
          headers: { "X-Requested-With": "XMLHttpRequest", Accept: "application/json" }
        });
        const data = await response.json();
        button.textContent = data.success ? "Saved" : "Failed";
      } catch {
        button.textContent = "Failed";
      } finally {
        setTimeout(() => {
          button.disabled = false;
          button.textContent = original;
        }, 1500);
      }
    });
  });

  refreshStatus();
  setInterval(refreshStatus, 8000);
})();
