(function () {
  const ip = document.getElementById("preset-ip");
  const user = document.getElementById("preset-user");
  const pass = document.getElementById("preset-pass");
  const primary = document.getElementById("PrimaryRtspUrl");
  const sub = document.getElementById("SubstreamRtspUrl");

  function creds() {
    const host = (ip?.value || "192.168.1.50").trim();
    const username = encodeURIComponent((user?.value || "user").trim());
    const password = encodeURIComponent((pass?.value || "pass").trim());
    return { host, username, password };
  }

  document.getElementById("preset-thingino")?.addEventListener("click", () => {
    const { host, username, password } = creds();
    if (primary) primary.value = `rtsp://${username}:${password}@${host}:554/ch0`;
    if (sub) sub.value = `rtsp://${username}:${password}@${host}:554/ch1`;
  });

  document.getElementById("preset-wyze")?.addEventListener("click", () => {
    const { host, username, password } = creds();
    if (primary) primary.value = `rtsp://${username}:${password}@${host}/live`;
    if (sub) sub.value = "";
  });

  document.getElementById("test-connection")?.addEventListener("click", async () => {
    const form = document.getElementById("camera-form");
    const result = document.getElementById("test-result");
    if (!form || !result) return;
    result.textContent = "Testing…";
    try {
      const response = await fetch("/Cameras/TestForm", {
        method: "POST",
        body: new FormData(form),
        headers: { "X-Requested-With": "XMLHttpRequest" }
      });
      const data = await response.json();
      result.textContent = data.message;
      result.className = "mt-2 small " + (data.success ? "text-success" : "text-danger");
    } catch {
      result.textContent = "Test failed.";
      result.className = "mt-2 small text-danger";
    }
  });
})();
