# Flash a Wyze Cam v3 with Thingino and add it to LocalCamViewer

This guide is for a **test Wyze Cam v3** that you own, on a network you control. After flashing, the camera serves RTSP on your LAN and LocalCamViewer can display it with no Wyze cloud account.

Thingino project: [https://github.com/themactep/thingino-firmware](https://github.com/themactep/thingino-firmware)

Always read the current Thingino release notes for the Wyze Cam v3 (`wyze_v3`) image. File names and installer steps change between releases.

## What you need

- Wyze Cam v3 (the original v3, not v3 Pro, unless Thingino lists that model)
- microSD card, 8 GB or larger, FAT32
- A Windows, Linux, or macOS computer with a card reader
- 2.4 GHz Wi-Fi credentials for the LAN LocalCamViewer will use
- The camera USB power supply

## 1. Download the Thingino image

1. Open the Thingino firmware releases or the project’s documented download page.
2. Get the **Wyze Cam v3** image. Typical names look like `thingino-wyze_v3.bin` or an installer archive that contains that image.
3. If the release ships an SD-card installer (`thingino-installer` or similar), prefer that package. It is the usual microSD flash path for Wyze cameras.

## 2. Flash via microSD

Wyze Cam v3 units can load a recovery/installer image from a FAT32 microSD card at boot.

1. Format the card as FAT32.
2. Copy the Thingino installer files to the **root** of the card, exactly as the release notes describe. Some builds want a file named like `demo.bin` or `factory_t31_ZMC6tiIDQN`. Use the names from **your** downloaded release, not a guess.
3. Power the camera **off**.
4. Insert the microSD card.
5. Hold the setup/reset button if the Thingino notes for Wyze v3 say to, then power the camera on.
6. Wait several minutes. The IR LEDs or status LED usually change when flashing finishes. Do not unplug power during the write.
7. Power off, remove the card, and power the camera back on.

If the camera still boots stock Wyze firmware, re-check the image name, card format, and the button/power sequence in the Thingino docs for `wyze_v3`.

## 3. Configure local Wi-Fi

On first Thingino boot the camera typically starts its own setup access point.

1. Join the camera’s Wi-Fi AP from a phone or laptop. The SSID is often similar to `THINGINO-xxxx`.
2. Open the Thingino portal (commonly `http://172.16.0.1` or the address shown in the Thingino docs).
3. Set a strong root/admin password.
4. Enter your **2.4 GHz** LAN SSID and password. Wyze Cam v3 does not use 5 GHz.
5. Save and wait for the camera to join your LAN.

The camera should now be a normal LAN device. It does not need the Wyze app or internet access for RTSP.

## 4. Find the camera’s LAN IP

Use any of these:

- Your router’s DHCP client list
- `ping thingino.local` or the hostname shown in Thingino (mDNS)
- A LAN scan such as `nmap -sn 192.168.1.0/24` from a machine on the same subnet
- The Thingino web UI, once you know the address

Reserve a DHCP lease for the camera so the RTSP URL stays stable.

Open `http://<camera-ip>` and confirm the Thingino UI loads.

## 5. Confirm RTSP

Thingino’s default RTSP paths on Wyze v3 are:

- Main: `rtsp://<user>:<pass>@<ip>:554/ch0`
- Sub: `rtsp://<user>:<pass>@<ip>:554/ch1`

Use the username and password you set in Thingino (often `thingino` plus the password you chose). From a PC with ffmpeg:

```bash
ffprobe -rtsp_transport tcp -i "rtsp://thingino:YOURPASSWORD@192.168.1.50:554/ch0"
```

You can also open the URL in VLC: **Media → Open Network Stream**.

If RTSP is disabled, enable the RTSP / prudynt service in the Thingino UI, then retry.

## 6. Add the camera to LocalCamViewer

1. Start go2rtc and LocalCamViewer (see the root `README.md`).
2. Open **Cameras → Add camera**.
3. Enter the camera LAN IP, username, and password.
4. Click **Thingino Wyze v3**. The form fills:
   - Primary: `rtsp://user:pass@<ip>:554/ch0`
   - Substream: `rtsp://user:pass@<ip>:554/ch1`
5. Give the camera a name and group, then **Test connection**.
6. Save. LocalCamViewer syncs the stream to go2rtc.
7. Open the live grid. The camera should show an online badge and a preview.

If the preview stays blank:

- Confirm go2rtc is online on the Settings page
- Confirm the Pi/PC running go2rtc can reach `192.168.x.x:554`
- Prefer the substream on a busy Wi-Fi camera or a Raspberry Pi dashboard
- Re-run **Test** on the Cameras page

## 7. Optional snapshot URL

If you enable a JPEG snapshot endpoint in Thingino, paste it into **Snapshot URL**. LocalCamViewer will use it for stills when available and otherwise grab a frame through go2rtc.

## Wyze official RTSP (unflashed)

Some stock Wyze firmware builds expose RTSP after you enable it in the vendor app. That path still depends on Wyze software and is not required for LocalCamViewer. If you use it anyway, the **Wyze official RTSP** preset fills `rtsp://user:pass@<ip>/live`.

For a fully offline camera, Thingino (or another local RTSP firmware) is the intended setup.
