# Digital Citizenship in Mixed Reality

**Four mixed-reality scenarios that teach digital citizenship by putting a phone in your hand.**
Unity 6 · Meta Quest 3 · browser build included · bilingual EN + TR.

A classmate walks over, holds out their phone, and hands it to you. From then on nothing
interactive floats in the room: every question, option, red flag and lesson is on the screen you are
holding, and you answer by touching it. Three decisions per scenario, closing in an embodied
reflection rather than a text box.

| Scenario | Sub-dimension | The red flag |
|---|---|---|
| **S1 · Phishing refusal** — classroom | Digital security | `free-gamecoins-claim.xyz` |
| **S2 · Misinformation** — library | Media & information literacy | `Source: Anonymous` |
| **S3 · Before you post** — bedroom | Privacy & e-presence | `Live location: ON` |
| **S4 · The upstander** — schoolyard | Digital etiquette | *"…just a joke?"* |

Companion to *Metaverse Gamifying Learning Environment in Unity with Meta XR Building Blocks for
Quest 3* (Sırvermez, 2026).

## Play it — no Unity, no headset

The built player ships in this archive. A Unity build cannot load over `file://`, so serve it:

```bash
cd docs && python -m http.server 8080     # → http://localhost:8080/
```

`/play/` is the game (click to touch the phone · **F** raises it · RMB look · WASD move) ·
`/policies.html` is the privacy policy and design dossier · `/building-blocks.html` is an
interactive Meta XR Building Blocks tutorial. The last two also open straight from `file://`;
only `/play/` needs the server.

## What is in the archive

**In:** the runtime (`Assets/_Project/Scripts/Runtime/`), the five scenes, 119 voice clips and the
bilingual string table, `Packages/` + `ProjectSettings/`, and `docs/` — **including the built,
playable WebGL player**.

**Out:** `Assets/ExternalAssets/Mixamo` (709 MB — **Adobe's licence forbids redistribution**),
`Assets/ExternalAssets/Quaternius` (498 MB — CC0, omitted for size), the Pixabay ambience, and
`Assets/_Project/Scripts/Editor/` (the build tooling, excluded by choice).

**So:** opening the Unity project from this archive gives you the code, scenes and text, but the
characters and environments are missing prefab references and the `DC` build menu will not exist.
**The reproducible artefact is `docs/play/`** — it needs none of that. Every excluded asset is named
with its source and licence in [`CREDITS.md`](CREDITS.md).

## Building it

Unity **6000.2.4f1**, URP, new Input System only (legacy `Input` throws). Fetch the vendor assets
from `CREDITS.md`, then `DC → ⚙ Build Everything`. For Quest: `DC → ⚙ Mode: Quest` → build Android.
For web: `DC → ⚙ Mode: Web` → `DC → ⚙ Publish WebGL to docs/`.

**The Meta SDK and WebGL cannot coexist** — that is why the mode switch exists.
`com.meta.xr.sdk.all` ships assemblies with no platform restriction, so Unity compiles them into a
WebGL player, where `RuntimeOptimizerPlugin.cs` fails with `CS1032`: it puts a `#define` after its
`using` lines inside an `#if` that is only true on platforms Meta does not support, so reaching the
define is itself the error. Removing the package costs nothing here — no runtime script has a
compile-time Meta dependency (`PassthroughToggle` uses reflection precisely so it can be absent).

## How it works

The CC0 furniture imports with `addColliders: 0`, so physics cannot tell anyone where a desk is.
`RoomModel` rasterises every renderer in the walk band into an occupancy grid, builds a clearance
field, and runs A\* over it — characters walk *around* the furniture on a verified path, and the
model is rebuilt each run, so rearranging the set by hand needs no code change. Everything is
created under `SceneRoot` (scenarios load additively over the hub, so anything parentless would
outlive the unload), and every position is relative to the learner's real pose. Touch works three
ways: mouse, a finger poke tested against the screen plane, and gaze-and-hold as a safety net.

**Assessment (xAPI):** formative, never graded — `chose-decision-branch`, `used-report-tool`,
`submitted-reflection` (with `analyseCorrectOnAttempt`), `earned-badge`. No LRS endpoint is
configured, so nothing is transmitted; statements queue locally.

## Known limitations

1. **Never tested on a headset** — the poke depends on `LeftHandAnchor`/`RightHandAnchor`. Verified
   in the editor and browser only.
2. **The report tool is unreachable on Quest** (`ReportToolUI` only listens for the keyboard `Y`) —
   reporting is one of the four structural pillars, so this is a real gap.
3. **The hub still uses floating panels**; only the scenarios moved onto the phone.
4. **Character materials are mis-wired** — only Dax's were extracted, and his normal map is Alex's.
5. **No automated tests.**

## Licence

Code MIT · docs, site and the generated voice clips CC BY 4.0 · third-party assets keep their own
([`CREDITS.md`](CREDITS.md)). Meta XR SDK material shown in `docs/building-blocks.html` belongs to
Meta Platforms, Inc. under the Oculus SDK Licence and appears for instruction.

## Cite

> Sırvermez, U. (2026). *Digital Citizenship in Mixed Reality: four Meta Quest 3 scenarios*
> [Software]. Zenodo. https://doi.org/10.5281/zenodo.XXXXXXX

Replace the DOI with the one Zenodo mints on publication.

---

Uğur Sırvermez · Bursa Uludağ University ·
[ORCID 0000-0001-7266-6408](https://orcid.org/0000-0001-7266-6408) · <ugursirvermez@hotmail.com>
