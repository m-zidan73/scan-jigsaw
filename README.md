# Scan Jigsaw

Turn any 3D scan into a 3D jigsaw puzzle. Import a GLB, glTF or OBJ scan (for example from a phone scanning app), choose 25, 50 or 100 pieces, and the game cuts the scan into interlocking pieces with round knobs and irregular, jagged borders. Then rebuild it on a stand.

It's a PC prototype that runs in the Unity Editor (Play mode; no standalone build).

How it was made, the design reasoning, and what worked and didn't with AI assistance: [documentation.md](documentation.md).

## Run it

1. Open the `unity/` folder in **Unity 6000.4.9f1** (URP).
2. Open `Assets/ScanJigsaw/Scenes/Main.unity`.
3. Press **Play**.
4. Pick a bundled sample, or **Import scan…** to load your own file.

New to it? **Tutorial** on the start screen (offered on first launch) is an 8-piece practice puzzle that walks through the camera, picking up, turning and placing pieces, one step at a time. It never touches your saved puzzle.

If the scene is missing or out of date, use **Tools ▸ Scan Jigsaw ▸ Build Main Scene**.

## Controls

| Input | Nothing held | Holding a piece |
|---|---|---|
| Left-drag on a loose piece | pick it up where it lies (it eases onto the cursor as you move) and move it; release leaves it where it is | — |
| Left-click on a loose piece | carry it: it follows the cursor until the next click | click again to drop it (or snap it, if close) |
| Left-drag elsewhere | pan the camera | — |
| Right-drag | orbit around the point you pressed on (a small dot marks it) | turn the piece in 15° steps around the active axis |
| Middle-click | — | switch the active axis (Medium: Y, X; Hard: Y, X, Z) |
| Q / E | — | turn the piece one 15° step either way |
| Scroll | glide toward the point under the cursor | same |
| Home | frame the whole table | same |
| Esc | — | drop the piece |
| F9 (Editor only) | place all but the last 5 pieces | same |

Keys can be changed under **Controls** (start screen) or **Keys** (in game). The **Touchpad** preset switches the axis with Tab instead of the middle button, so no middle button is needed.

### Difficulty

The setup screen is kept short: buttons carry a word or two, and hovering any of them shows what it means in a tooltip beside it. The three presets:

| Preset | Pieces | Axes | Ghost |
|---|---|---|---|
| **Easy** | 25 | 1 axis (Y) | shown |
| **Medium** | 50 | X and Y | on request (ghost button) |
| **Hard** | 100 | X, Y and Z | none |

**Advanced** opens separate rows for the piece count and the axes; a mix that isn't a preset shows as "Custom". The axes are the ones a held piece can turn around. Pieces start turned on the same 15° grid, only around those axes, and each one is turned so its textured front faces the opening camera (on Easy, as far as turning around Y allows). Easy also shows the ghost model from the start; on Medium it starts hidden, and the ghost button in the bottom bar shows or hides it as a hint. Hard and 100-piece puzzles have no ghost and no ghost button. While holding a piece, coloured rings show the axes (X red, Y green, Z blue); the active one is bright, with a tick every 15°, and an arc and label show how far you have turned. On Easy (one axis), once you seem stuck on a piece, the ring also shows a turn hint: a faint pale tick with a dot marks where the piece's facing (a short stub inside the ring) has to go to match its slot; it flashes when the angle is right, then hides. Medium and Hard have no turn hint.

### Rotation difficulty

**Observation (play-test):** on Medium, pieces often needed many back-and-forth turns (Y, then X, then Y again), so Medium felt harder than Hard.

**Why:** a Medium piece was scattered by a turn around Y followed by a turn around X. The player turns around fixed world axes, and undoing that combination in two moves only works in one order (Y first, then X). Nothing on screen shows that order; starting with X spoils the clean Y fix, so players went back and forth. Hard felt easier because the third axis, together with the 30° snap tolerance, gives more ways to get close.

**Fix:** each Medium piece is now scattered around **one** axis only, Y or X, picked at random per piece, in 15° steps. Every Medium piece can be solved with a single axis. Easy stays Y only, every scatter stays on the 15° grid, and the axes stay world axes so the coloured rings keep matching the table's directions. Hard is unchanged for now (Y, X and Z combined).

### Help with depth and placement

- **Surface ride:** a held piece rides on whatever is under the cursor: the see-through ghost of the model, pieces already placed, or the table. A thin line and a soft drop shadow show where it would land.
- **Ghost:** the ghost shows the whole shape on the stand, so you place pieces by pointing at the right spot; a held piece sits in its surface rather than on top of it. It is on from the start only on Easy; on Medium the ghost button toggles it. Hard and 100-piece puzzles have no ghost. Hidden, it stays invisible but still catches pieces.
- **Two-step hint:** near its slot, the slot glows softly. Very close and roughly aligned, it glows brightly and pulls the piece in like a magnet. The piece then snaps home with a glowing outline and a ripple of light through the model.
- **Hint button, three levels:** each press for the same piece gives more help, for 2.5 s: (1) the piece glows (the held piece if you hold one, else a random loose piece); (2) its slot flashes too; (3) a see-through copy also shows the right way round, sinking into the slot. More presses replay level 3. Placing that piece, or 20 s without a hint, starts over with a new piece. Hints cost time: +10 s, +20 s and +30 s on the timer for levels 1, 2 and 3; the button shows the level ("Hint 2/3") while a hint is showing. Rules are in `HintLadder`.
- **Tidy:** spreads the loose pieces around the stand again and turns each one so its textured front faces your view.
- **Edges:** lights up about a third of the pieces on the scan's open edge (the same ones each time), so you have a foothold but still find most of the edge yourself. Closed scans with no open edge grey the button out.
- **Rotation hint (Easy):** once you've held a piece for 12 s in total, or dropped it by its slot at the wrong angle, a faint tick on the guide ring shows where to turn it.
- **Save and resume:** the puzzle saves itself every 10 s, after each placed piece, when you go back to the menu and when Play mode stops. **Continue** on the start screen picks it up exactly where you left it; finishing the puzzle clears the save.
- **Wrong-spot wobble:** let go of a piece right by its own slot but turned the wrong way, and it wobbles in place instead of snapping (it stays where you dropped it). A short coloured label above it says which allowed axis to turn it around, for example "Turn around X" in red. These drops are counted for a later star rating.
- **Snap feel and combos:** on each snap the camera gives a quick push toward the piece and eases back. The push grows with how long the piece took, from first picking it up to the snap: about 5% of the camera distance for a quick one, up to 16% for one that took a minute or more. Snaps less than 8 s apart build a combo: a brighter outline and ripple, a higher snap sound, and a "Combo ×N" label from ×2.
- **Clues:** 3 to 5 photos of the finished model (more for more detailed scans), all of the model's front (where the main texture is) from different angles, heights and distances, including close-ups, on cards you can drag around and click to enlarge. Scrolling over a card zooms its photo in and out around the cursor; the camera stays put.
- **Pieces:** the front shows the scan; the back is plain, very dark card.
- **Lights:** the key light ("Key Light") shines from above, is the main light and casts the shadows. Any other directional light in the scene is a shadowless fill that keeps turning to shine onto the textured fronts of the pieces still to be placed.
- **Look:** cartoon wood UI drawn in code (wood-plank panels in a stone frame, chunky red buttons that turn green when selected, yellow title ribbons), a warm dusk gradient sky, and generated wood grain on the table and stand. No image files are needed.
- **Sound:** a soft pluck on pick-up, random wooden taps on drop, a quiet glass tone near the slot and a rising one very close, a snap that climbs in pitch during a combo streak, a steel-drum jingle on completion, and UI clicks. Sounds are CC0 by Kenney (kenney.nl); see `unity/Assets/ScanJigsaw/Resources/Sounds/Kenney-License.txt`.

## How the cutter works

1. **Seeds:** points spread evenly over the scan's surface, one per piece. Each separate part of the scan gets at least one.
2. **Regions:** each piece grows from its seed across the surface (geodesic distance). Noise on the distances makes the borders wander instead of following straight lines.
3. **Knobs:** every long border gets a round jigsaw knob, owned by one side and pushed into the other. A knob is never bigger than the region it pushes into.
4. **Exact cut:** triangles are split exactly along the borders and knob outlines. The cut points are then smoothed along their edges, so neighbouring pieces share exactly the same border.
5. **Pieces:** each surface patch is a piece, drawn from both sides (the back is tinted). Each piece shrinks slightly toward its pivot, which leaves a thin seam when assembled. An optional thickness setting turns patches into solid pieces with walls.

It all runs in plain C# off the main thread. A ~150k-triangle scan cuts into 100 pieces in about 1–2 s.

### Scan limits

- **Formats:** `.glb`, `.gltf`, `.obj` (with `.mtl` and textures).
- **Size:** up to **300,000 triangles**. Export larger scans at a lower detail.
- **Clean-up:** loose scan debris under 1% of the surface is dropped.
- **Scaling:** models are scaled to 1 m and placed on the stand.
- **Orientation:** use the Rotate buttons if a scan comes in lying down.

## Tests

- EditMode: cutter, OBJ parser, loaders, camera maths, interaction state machine, snap thresholds, scatter layout and clue capture.
- PlayMode: a smoke test that loads the scene, cuts 25, 50 and 100 pieces, snaps a piece, solves the puzzle and checks the win.

```
unity test "<path>\unity" --mode EditMode
unity test "<path>\unity" --mode PlayMode
```

## Sample scans

- "Gothic Statue" by Benny Weimer, [Poly Haven](https://polyhaven.com/a/gothic_statue), CC0.
- "Marble Bust 01" by Rico Cilliers, [Poly Haven](https://polyhaven.com/a/marble_bust_01), CC0.

## Credits

Concept, feature design and decisions: Mohitur Rahman Zidan. Built with Claude Code.
