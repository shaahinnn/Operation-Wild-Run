# Operation - Wild Run

A 3D Unity lane-based runner across jungle, outpost, and cave environments. Built with C# gameplay systems and Blender-authored environment models.

**[▶ Watch the gameplay demo](https://github.com/shaahinnn/Operation-Wild-Run/releases/download/demo-v1.0/Operation.-.Wild.Run.mp4)**

## Gameplay systems

- Three-lane movement with jumping and sliding
- Procedural chunk spawning and obstacle patterns
- Distance-based speed and obstacle difficulty
- Menu, distance HUD, game-over, and audio systems

## Technical breakdown

- **Player controller:** `PlayerControl` tracks the selected lane and handles lane changes, jumping, sliding, collider height, and animation/audio feedback.
- **Chunk generation:** `LevelGenerator` advances track chunks; `Chunk` creates obstacle encounters and carries safe-lane choices between rows.
- **Difficulty and distance:** `DistanceManager` reports run distance to the generator. Hazard probabilities and movement speed increase with distance, while the best distance is saved with `PlayerPrefs`.
- **Design challenge:** Keep each obstacle sequence readable as the run gets harder. The route logic carries forward reachable lanes and uses distance-based hazard chances instead of choosing every row independently.

## Screenshots

### Title screen
![Operation - Wild Run title screen with Deploy menu and best distance](Screenshots/title-screen.png)

### Jungle run — 65 m
![Runner approaching obstacles on a jungle road at 65 metres](Screenshots/gameplay-jungle-65m.png)

### Outpost run — 368 m
![Runner approaching barricades on an outpost route at 368 metres](Screenshots/gameplay-outpost-368m.png)

### Jungle run — 590 m
![Runner crossing an open jungle route at 590 metres](Screenshots/gameplay-jungle-590m.png)

### Cave route — 352 m
![Runner approaching rocks at the cave entrance at 352 metres](Screenshots/gameplay-cave-352m.png)

## Open the project

- Unity Editor: **6000.3.17f1**
- Open the project folder in Unity Hub.
- Main scenes: Assets/Scenes/Home.unity and Assets/Scenes/Game Scene.unity.
- Unity package manifests are kept in Packages/manifest.json and Packages/packages-lock.json.

## Third-party assets

To respect source-asset licenses, this public repository omits the contents of Assets/Third Party Assets/, the raw Mixamo FBX downloads in Assets/Animation/, and WAV files in Assets/Audio/. Some scenes may show missing asset references until you obtain the relevant content from its original provider and import it at the original paths. Attribution and provenance notes are retained in THIRD-PARTY-NOTICES.md and Assets/Audio/Licenses/.

The MIT license applies only to original work authored for this project. Third-party assets and dependencies remain under their own license terms.