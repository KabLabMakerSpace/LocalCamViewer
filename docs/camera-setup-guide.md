# Camera setup guide

This is a short, beginner-friendly walkthrough for getting a local camera onto your LAN and into LocalCamViewer. Everything stays on your network. You do not need a vendor cloud account for Thingino or other local RTSP cameras.

If you are flashing a Wyze Cam v3 with Thingino, use [thingino-wyze-v3-setup.md](thingino-wyze-v3-setup.md) for the full microSD steps, then come back here to add the camera.

## Before you start

- LocalCamViewer and [go2rtc](https://github.com/AlexxIT/go2rtc) running on a PC or Raspberry Pi on the same LAN as the camera. See the root [README.md](../README.md) for install steps.
- The camera powered on.
- Your Wi-Fi name and password (Wyze Cam v3 uses **2.4 GHz** only), or an Ethernet cable if the camera has a jack.

## Step 1: Get the camera on your local network

1. Connect the camera:
   - **Wi-Fi:** join the camera to your **2.4 GHz** SSID. Many small cameras cannot use 5 GHz.
   - **Ethernet:** plug the camera into the same router or switch as the computer running LocalCamViewer.
2. Find the camera’s LAN IP. Use any of these:
   - Your router’s **DHCP client list** (look for the camera hostname or MAC address).
   - **mDNS**, for example `ping thingino.local` or the hostname shown in the camera’s local web UI.
   - A **LAN scan** from a machine on the same subnet, for example `nmap -sn 192.168.1.0/24`.
3. In the router, add a **DHCP reservation** for that camera so the IP does not change. LocalCamViewer stores the RTSP URL; a new IP would break the stream.

Write down the reserved IP, for example `192.168.1.50`.

## Step 2: Enable RTSP on the camera

RTSP is the local video stream LocalCamViewer reads. Enable it on the camera, then copy the URL that matches your firmware.

### Wyze Cam v3 with Thingino (recommended for 100% offline)

Thingino replaces the stock firmware so the camera can serve RTSP with no Wyze cloud. Full microSD flashing steps: [thingino-wyze-v3-setup.md](thingino-wyze-v3-setup.md).

After the camera is on your LAN:

1. Open `http://<camera-ip>` and sign in to the Thingino UI.
2. If RTSP is off, enable the RTSP / prudynt service.
3. Use the username and password you set in Thingino (often `thingino` plus your password).

Stream URLs:

- Main: `rtsp://<user>:<pass>@<ip>:554/ch0`
- Substream: `rtsp://<user>:<pass>@<ip>:554/ch1`

Example: `rtsp://thingino:YOURPASSWORD@192.168.1.50:554/ch0`

### Wyze official RTSP firmware

Some stock Wyze builds can expose RTSP after you turn it on in the vendor app and set an RTSP username and password. That path still uses Wyze software. For a fully offline camera, prefer Thingino.

- Main: `rtsp://<user>:<pass>@<ip>/live`
- Substream: usually none

Example: `rtsp://wyzeuser:YOURPASSWORD@192.168.1.50/live`

### Generic RTSP / ONVIF IP cameras

Reolink, Amcrest, Tapo, Hikvision, and similar cameras usually already speak RTSP on the LAN.

1. Open the camera’s **local** web UI or vendor app (on the LAN, not a cloud-only page).
2. Enable **RTSP** (and ONVIF if the camera lists it).
3. Create a dedicated **camera username and password**. Do not reuse your router admin password.
4. Copy the RTSP URL from the camera’s stream or network page. Paths differ by brand; paste the exact URL the camera shows.

If the camera lists a main stream and a lower-resolution substream, copy both. LocalCamViewer can use the substream on the grid.

## Step 3: Verify go2rtc is running

The browser cannot play RTSP by itself. LocalCamViewer sends camera streams through a local go2rtc process.

1. Start go2rtc if it is not already running (see the README).
2. Open **Settings** in LocalCamViewer.
3. Confirm go2rtc shows **online**, and that the URL is `http://localhost:1984` or the address you configured.
4. You can also open that URL in a browser on the same machine. The go2rtc page should load.

If Settings shows go2rtc **offline**, start go2rtc, then click **Sync streams to go2rtc now**.

## Step 4: Add and test the camera in LocalCamViewer

1. Open **Cameras → Add camera**.
2. Enter a **name** and **group** (for example `Porch` / `Outside`).
3. Enter the camera **LAN IP**, **username**, and **password** in the quick-fill row.
4. Click a preset, or paste custom RTSP URLs:
   - **Thingino Wyze v3** fills `/ch0` and `/ch1`.
   - **Wyze official RTSP** fills `/live`.
   - Other cameras: paste the main URL into **Primary RTSP URL** and the substream into **Substream RTSP URL** if you have one.
5. Click **Test connection**. Fix the URL or password if the test fails.
6. Click **Save**.
7. Open the **Live Grid** and confirm the camera appears with a preview.

On busy Wi-Fi, or on a Raspberry Pi dashboard with several cameras, prefer the **substream** for the grid. Open a single camera and switch to the main stream when you need full resolution.

## Step 5: Quick troubleshooting

| Symptom | What to check |
| --- | --- |
| Blank feed | Confirm go2rtc is online in **Settings**. Open the camera URL in VLC on the same LAN. Prefer the substream if Wi-Fi is congested. |
| Wrong password / 401 | Re-enter the camera RTSP username and password. Thingino credentials are the ones you set in Thingino, not a Wyze app login. |
| Port 554 blocked or wrong IP | Ping the reserved IP. Confirm the PC running go2rtc can reach `<ip>:554`. Guest Wi-Fi and client isolation often block camera ports. |
| go2rtc offline | Start go2rtc, then confirm `http://localhost:1984` (or your configured URL) loads. Update the URL in **Settings** if go2rtc runs on another host. |
| Clip recording unavailable | Install optional `ffmpeg` and make sure it is on `PATH`. Live view still works without it. |

If a test still fails, re-check the reserved IP, RTSP enable switch, and credentials, then run **Test** again on the Cameras page.
