# GetUp
This project is a  Unity VR/XR project for Meta Quest, built with the Meta XR SDK, Movement SDK and URP. that supports mental imagery to promote short movement breaks during sedentary activities such as studying. Users observe a prototypical avatar in a simplified virtual laboratory room as it interrupts sitting with a three-minute movement break, so they can imagine themselves doing the same. The intervention consists of three scenes: a menu, a scene with a female avatar and a scene with a male avatar.



## Requirements

- **Unity Hub** with **Unity [6000.3.9f1]** (the exact version is in `ProjectSettings/ProjectVersion.txt`)
  - Add the **Android Build Support** module (incl. OpenJDK and Android SDK & NDK Tools) to build for Quest
- **Git** and **Git LFS**, or **GitHub Desktop** (which includes Git LFS)
- An internet connection on first open (Unity downloads packages, including the Movement SDK from GitHub)

> ⚠️ **Do not use "Download ZIP".** This repository stores textures and 3D models with Git LFS. The ZIP only contains small placeholder files, so the project will show "File could not be read" errors and missing models.

## 1. Clone the project

**With GitHub Desktop (easiest)**

1. Go to **File → Clone Repository…** and choose this repository.
2. Choose a local folder and click **Clone**.
3. If asked, click **Initialize Git LFS**.

**With Terminal**

```bash
# one-time setup (macOS, needs Homebrew)
brew install git-lfs
git lfs install

# clone
git clone [REPOSITORY-URL]
cd [REPOSITORY-FOLDER]
git lfs pull
```

## 2. Open in Unity

1. Open **Unity Hub → Add → Add project from disk** and select the cloned folder.
2. Open it with the Unity version listed above.
3. The first import takes a while (Unity rebuilds its `Library` cache and downloads packages). This is normal.
4. Open the start scene: `Assets/Scenes/Menu.unity`, then press **Play**.

## 3. Build to Meta Quest

1. Enable **Developer Mode** on the headset and connect it via USB.
2. Go to **File → Build Profiles**, select **Android**, and click **Switch Platform**.
3. Make sure the start scene is at the top of the **Scene List**, and the list looks like this:
   <img width="853" height="55" alt="Bildschirmfoto 2026-11-28 um 19 05 37" src="https://github.com/user-attachments/assets/35b99acb-d82d-4940-bf2b-81161c5c708a" />

5. Click **Build and Run**.

## Troubleshooting

| Problem | Fix |
|---|---|
| `Could not create asset … File could not be read` / invisible models | The LFS files are missing. Run `git lfs pull` (or re-clone with GitHub Desktop), then delete the `Library` folder and reopen. |
| `git: 'lfs' is not a git command` | Install Git LFS: `brew install git-lfs`, then `git lfs install`. |
| Package errors for `com.meta.xr.sdk.movement` | Git must be installed and on your PATH, because Unity downloads this package from GitHub. |
| Pink materials | Check that **Project Settings → Graphics** uses the project's URP asset. |
| Strange compile errors after pulling | Close Unity, delete the `Library` folder, and reopen. |
