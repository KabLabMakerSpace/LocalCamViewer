# LocalCamViewer

LocalCamViewer is a **100% offline** ASP.NET Core MVC app for viewing and managing local RTSP security cameras on a LAN. It is aimed at Wyze Cam v3 units flashed with [Thingino](https://github.com/themactep/thingino-firmware) or other local RTSP firmware. Nothing in this app depends on the internet, a vendor cloud, Google Fonts, or a CDN.

The browser cannot play RTSP directly. LocalCamViewer talks to a local [go2rtc](https://github.com/AlexxIT/go2rtc) instance (default `http://localhost:1984`) and serves WebRTC / MSE / MJPEG to the browser. Snapshots, clips, camera settings, and the SQLite database all stay on disk.

## Features

- Live multi-camera grid with 1/2/3/4 column layout, group filter, online/offline badges, and quick snapshots
- Single-camera view with main/sub stream switcher, snapshot capture, and optional ffmpeg clip recording
- Camera CRUD with Thingino and Wyze RTSP presets plus a connection test
- Local gallery for snapshots and clips
- Built-in demo/test-pattern camera so you can exercise the UI before flashing hardware
- SQLite persistence under `App_Data/localcamviewer.db`
- RTSP passwords masked in the UI and logs
- Docker Compose stack (app + go2rtc)

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for `dotnet run`
- [go2rtc](https://github.com/AlexxIT/go2rtc/releases) for real camera playback
- Optional: `ffmpeg` for RTSP probing and clip recording
- Cameras reachable on the same LAN

## Quick start: `dotnet run` + go2rtc

### 1. Start go2rtc

Download the binary for your OS from the [go2rtc releases](https://github.com/AlexxIT/go2rtc/releases) page.

**Linux / Raspberry Pi 5**

```bash
chmod +x go2rtc
./go2rtc
```

**Windows**

```powershell
.\go2rtc.exe
```

Confirm the API is up at [http://localhost:1984](http://localhost:1984).

### 2. Run LocalCamViewer

```bash
cd src/LocalCamViewer.Web
dotnet run
```

Open [http://localhost:5080](http://localhost:5080). The first launch creates `App_Data/localcamviewer.db`, seeds the demo camera, and writes `App_Data/go2rtc.yaml`.

Use the demo camera to verify the grid, live view, snapshots, and gallery. Then follow the built-in **Setup Guide** in the web UI, or [docs/camera-setup-guide.md](docs/camera-setup-guide.md), and add a real camera from **Cameras → Add camera**.

**New camera from scratch?** Start with [docs/camera-setup-guide.md](docs/camera-setup-guide.md). It covers LAN setup, RTSP URLs, go2rtc, adding the camera, and quick troubleshooting. The same walkthrough is on the **Setup Guide** page in the app.

### 3. Optional: install ffmpeg

- Debian / Raspberry Pi OS: `sudo apt-get install -y ffmpeg`
- Windows: install ffmpeg and add it to `PATH`

If ffmpeg is missing, the UI still works; recording and some probe paths show a clear message.

## Docker Compose

From the repository root:

```bash
docker compose up --build
```

- App: [http://localhost:5080](http://localhost:5080)
- go2rtc: [http://localhost:1984](http://localhost:1984) (host network, so it can reach LAN cameras and WebRTC)

Persisted data lives in `./data/app`.

On Raspberry Pi 5, use the same Compose file. The `alexxit/go2rtc` and .NET ASP.NET images are multi-arch (`linux/arm64`).

## Standalone notes by platform

### Windows

1. Install the .NET 10 SDK.
2. Run `go2rtc.exe`.
3. `dotnet run` from `src/LocalCamViewer.Web`.
4. Allow the app and go2rtc through Windows Firewall on private networks.

### Linux PC

```bash
sudo apt-get update
sudo apt-get install -y ffmpeg
# install .NET 10 SDK, then:
./go2rtc &
cd src/LocalCamViewer.Web
dotnet run
```

### Raspberry Pi 5

1. Use 64-bit Raspberry Pi OS.
2. Install the .NET 10 SDK (or publish a `linux-arm64` build on a PC and copy it over).
3. Download the `go2rtc_linux_arm64` binary.
4. `sudo apt-get install -y ffmpeg`
5. Start go2rtc, then run the app. Bind to all interfaces if other LAN devices should open the UI:

```bash
dotnet run --urls http://0.0.0.0:5080
```

For a published build:

```bash
dotnet publish src/LocalCamViewer.Web/LocalCamViewer.Web.csproj -c Release -r linux-arm64 --self-contained false -o ./publish
cd publish
ASPNETCORE_URLS=http://0.0.0.0:5080 ./LocalCamViewer.Web
```

## Configuration

`src/LocalCamViewer.Web/appsettings.json`:

```json
"LocalCam": {
  "Go2RtcBaseUrl": "http://localhost:1984",
  "DatabasePath": "App_Data/localcamviewer.db",
  "MediaRoot": "App_Data/media",
  "SeedDemoCamera": true
}
```

The Settings page can override the go2rtc URL, media folder, and demo mode. Those values are stored in SQLite.

When cameras are added, edited, or deleted, LocalCamViewer:

1. Writes `App_Data/go2rtc.yaml`
2. Syncs streams through the go2rtc HTTP API
3. Shows a warning if go2rtc is offline; camera records are still saved

## Camera URLs

| Firmware | Main stream | Substream |
| --- | --- | --- |
| Thingino (Wyze v3) | `rtsp://user:pass@<ip>:554/ch0` | `rtsp://user:pass@<ip>:554/ch1` |
| Wyze official RTSP | `rtsp://user:pass@<ip>/live` | usually none |

Start with the beginner walkthrough in [docs/camera-setup-guide.md](docs/camera-setup-guide.md), or open **Setup Guide** in the web UI. See [docs/thingino-wyze-v3-setup.md](docs/thingino-wyze-v3-setup.md) for flashing a Wyze Cam v3 with Thingino and adding it here.

## Solution layout

```
src/LocalCamViewer.Core    shared models, URL masking, go2rtc YAML
src/LocalCamViewer.Web     ASP.NET Core MVC UI, SQLite, streaming
tests/LocalCamViewer.Tests xUnit + WebApplicationFactory
```

## Build and test

```bash
dotnet build LocalCamViewer.sln
dotnet test LocalCamViewer.sln
```

## Privacy and deployment

This project is meant for local LAN use only. Do not publish it to a public cloud host. RTSP credentials are stored in the local SQLite database; keep `App_Data/` on a trusted machine.
