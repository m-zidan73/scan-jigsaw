# How Scan Jigsaw was made

Scan Jigsaw turns any 3D scan (GLB, glTF or OBJ) into a 3D jigsaw puzzle that you rebuild on a stand. It is a Unity 6 (URP) prototype that runs in the Editor. This document explains how I built it in two days with AI assistance, why I made the design decisions I made, and what worked and what didn't.

**Who did what.**
- **Me:** I came up with the concept, designed every feature, made the decisions, play-tested it and wrote the feedback. I didn't write the code by hand. The one thing I did directly in Unity was adjust the scene lighting, for example by adding a second key light.
- **Claude Code** (Claude Opus 5.5, medium effort): it wrote all the code, the tests and the preview tooling.

**In numbers:**
- 41 commits over 25–26 November 2026.
- About 12,000 lines of C# and HLSL.
- Four rounds of play-testing.
- A playable first version (import, cut, play, snap, win) about 1.5 hours after the first commit.

---

## 1. Why I built it

I was applying to a studio that makes 3D jigsaw puzzles from photogrammetry scans. I wanted to send more than a cover letter, for three reasons:

1. **To show I understand the product.** Rebuilding the core loop (a scan becomes pieces, the pieces snap back together) forced me to face the same design problems as the studio: placing pieces in depth, rotating them, giving hints, and making difficulty fair.
2. **To show Unity and XR skills in practice.** The project includes runtime mesh cutting, custom shaders, a camera rig, an input state machine and a full UI.
3. **To show AI-assisted speed.** Directing an AI to ship a polished prototype in days is a skill in its own right, and I wanted to demonstrate it honestly.

## 2. The workflow

| Phase | What I did | What the AI did |
|---|---|---|
| Brainstorm | Described the idea and answered questions about the controls, depth, the look and the scope | Asked one question at a time, laid out approaches with their trade-offs, and recommended one |
| Design doc | Read and approved the written design | Wrote it, had a separate reviewer agent check it, and came back with the open questions |
| Plan | Approved the task order | Split the design into test-first tasks, starting with the riskiest part (the cutter) |
| Build, milestone 1 | Checked early screenshots of cut pieces | Built import, cutter, scene, camera, interaction, snap effects, clue photos and a placeholder UI, with tests at every step |
| Play-tests 1–4 | Played in the Editor and wrote numbered issue lists | Fixed each list as a batch, added tests, rendered previews and reported what changed |
| Polish | Picked the sound style, a UI reference image and the minimal-menu direction | Found free sound packs (CC0), built a cartoon wood theme in code, a sky and wood grain |
| Feature batch | Chose which ideas from a feature list to build | Built four features at once in parallel sub-agents, each in its own copy of the repo, then merged them |

The order in the commit history:

1. Project setup, import, then the cutter in four steps: seeds and regions, knobs and cutting, thickening, then preview renders.
2. The game scene, the camera, picking up pieces, snapping, and clues and UI.
3. A smoke test and the README.
4. After that, every later commit is a reaction to playing the game.

The rhythm that worked was simple: **play, write a numbered list, get a batch of fixes, play again.** When I didn't know the answer to a design problem (for example where a player should start), I asked for options first and only then decided.

## 3. Key design decisions and my reasoning

**Cutting the surface, not the volume.** Phone scans are open and leaky. Splitting the solid would have needed watertight meshes and a repair step that blurs detail. Instead the cutter splits the scan's surface into regions measured by distance along the surface, adds jigsaw knobs on shared borders, and cuts exactly along them. Each piece is the real scan surface, so it keeps all the texture detail.

**Orbit around what you press on.** When you right-drag, the point under the cursor becomes the centre of rotation. The camera turns around what you are looking at, so it never swings away unexpectedly.

**Depth: the ghost and surface ride.** Placing a piece in 3D with a 2D mouse is the hardest problem in a game like this. My reasoning: players think "this piece goes *there* on the model". So instead of a depth key, a held piece slides along whatever surface is under the cursor: a faint ghost of the finished model, pieces already placed, or the table. You place in 3D by pointing at the shape.

**Rotation in steps, and the number of axes as difficulty.** Free rotation with a mouse was fiddly; getting the exact angle was frustrating. Turning in 15° steps makes "right" reachable. The number of axes a piece may be turned around (1, 2 or 3) turned out to be an honest, readable difficulty setting, clearer than piece count alone. The presets are Easy (25 pieces, 1 axis), Medium (50, X and Y) and Hard (100, all three). On Medium, each piece is scattered around just one of its two axes (Y or X), so it can always be solved with a single axis; see "What didn't work" for why.

**The ghost only on Easy.** With the ghost visible, Medium and Hard lost their challenge. On Easy it shows from the start. On Medium it is a hint button. On Hard and with 100 pieces it isn't offered at all.

**Clue photos only from the front.** A photo of the back of a scan shows nothing useful. Some scans don't face the usual direction, so the game works out where "front" is by finding the most left-right-symmetric view of the model. It then takes 3–5 photos within that front half, more for detailed models.

**"Help, don't solve."** Every hint gives a foothold and never the answer:
- **Hint** gets stronger each time you press it: first the piece glows, then its slot flashes, then you see how it should be turned. Each level adds time to the clock.
- **Edges** lights up only about 35% of the edge pieces.
- **The rotation hint** appears only after you have been stuck for a while, and only on Easy.
- **Starting point:** the game doesn't place a piece for you. A few neighbouring base pieces lie in a row at the front of the table, and their slots are outlined on the stand.

**A new cut every game.** A scan is a limited resource. Cutting it along new lines makes the same model a new puzzle. I also noticed that on a restart I remembered piece shapes, so the second solve wasn't a real puzzle. A pre-cut commercial puzzle can't easily do this; cutting at runtime can.

**Floor edges.** Many real scans include ground around the object. When the game detects flat ground at the bottom of the scan, the Edges hint lights up the outer edge of that floor, which is the natural place to start, like the border of a flat jigsaw.

**Onboarding by doing.** New players get a short practice puzzle (8 pieces, X and Y axes, ghost on) instead of a page of controls. A card shows one step at a time — orbit, pan, zoom, frame, pick up, carry, turn, switch axis, place, finish — and a step completes only when you actually do it. **Next** skips a step you already know, and **Back** returns to the previous one to try it again from the start, so experienced players aren't held up and new players can repeat what they missed. The card names your own key bindings, the piece to use glows, and the practice never touches your saved puzzle. Hints and other help get one closing card rather than a lesson, because they're there for when you're stuck, not something to learn up front.

**Pieces show you their textured side.** Scattered pieces, and pieces after **Tidy**, turn their textured side toward the camera. **Tidy** now lines the loose pieces up in rows in front of the camera, so none hide behind the stand. A second light, which casts no shadow, keeps turning to light the textured sides of the loose pieces, while the main light stays above and casts the shadows.

## 4. How AI assistance made it fast

- **Design first, then build.** A round of questions and a written, reviewed design meant the first build matched what I wanted. The AI kept a list of "calls I made on your behalf" so I could overrule them.
- **Hard algorithms I didn't have to research.** Examples:
  - region growing over the mesh surface (multi-source Dijkstra with noise, for jagged borders);
  - exact cuts by bisection along mesh edges;
  - finding the model's front by mirroring its silhouette;
  - finding the scan's open border by checking which boundary edges have no neighbour piece within the seam gap;
  - finding a floor from up-facing triangles at the bottom.
- **Tests and rendered previews.** By the end there were 188 EditMode tests and 24 PlayMode tests. The AI also wrote editor scripts that render the scene and every menu to PNG files without opening Unity, so I could see a change before I opened the Editor, and it could check its own work while my Editor had the project open.
- **Parallel work.** Sound research ran as five searches at once. Four gameplay features were built by four sub-agents in separate copies of the repo, then merged.
- **A design partner.** When I asked "brainstorm this and tell me before you act", I got concrete options with their trade-offs. Picking from those improved my own thinking more than I expected.
- **Mostly understood me.** I'd estimate it understood about 80% of my prompts the way I meant them. It didn't take my words too literally.

## 5. What didn't work, and why

**UI layout.** This was the weakest area. The AI stacked elements on top of each other and didn't organise menus well. The menus came out crowded with text, and the in-game bar kept growing (Clues, Hint, Tidy, Edges, Restart and Ghost in one row).
- **Why:** the UI is built in code, so nobody sees it until it is rendered, and the AI has a weak sense of visual hierarchy.
- **What fixed it:**
  - rendered UI previews after every change;
  - me asking for minimal menus with explanations in hover tooltips;
  - finally, grouping all the help into one **Clues** menu, leaving three buttons in the bottom bar.

**Features reported as done that I couldn't see.** In one play-test, the rotation hint, the edges helper and key bindings weren't there for me. Some were planned for a later step; one existed but only appeared in a narrow case. Worse, the sky and wood-grain table showed in the previews but never in the game: the line that applied them at start-up was lost in a failed command.
- **Why:** the previews and unit tests called the code directly, so they passed, but the real game never ran it.
- **What fixed it:** tests that load the real game scene and check the result there, and asking for plain "where do I find it" notes.

**Tuning the feel took rounds.** The camera nudge on a snap was too weak, the wobble on a wrong drop too small, and front and back of a piece were hard to tell apart in the lighting. Each took two or more iterations.
- **Why:** a test can check that a number changed, not that it feels good. The only measure was my hands on the mouse, which is why I play-tested on controls and clarity.

**Algorithms that were wrong at first:**
- The first front detection picked the back of a bust's head.
- Matching shared edges exactly failed because pieces have a small gap between them.
- A held piece floated slightly above the ghost.
- A picked-up piece jumped to the surface behind the cursor.

Each was found in play-testing, reproduced in a test, then fixed.

**Medium felt harder than Hard.** On Medium, pieces often needed many back-and-forth turns: Y, then X, then Y again.
- **Why:** each Medium piece was scattered by a turn around Y followed by a turn around X. The player turns around fixed world axes, so undoing it in two moves only works in one order (Y first, then X), and nothing on screen shows that order. Starting with X spoils the clean Y fix. Hard felt easier because its third axis, together with the snap tolerance, gives more ways to get close.
- **What fixed it:** each Medium piece is now scattered around one axis only, Y or X, so a single axis always solves it. The 15° steps and world axes stay, so the coloured rings still match the table's directions. A test checks that every Medium scatter is a single-axis turn. Hard is unchanged for now.

**Tooling friction.**
- **Locked project:** Unity locks a project while it's open, so tests ran on a synced copy.
- **Sub-agent repo copies:** the copies got placeholder files instead of the large scans (Git LFS), which needed care when syncing.
- **Shell quirks** on Windows cost some retries.

## 6. What worked well

- **Speed:** a playable game loop in the first hours, and a full feature set in two days.
- **Hard maths handled:** cutting, knobs, front, edge and floor detection, all without me researching the algorithms.
- **Tests and previews:** they caught regressions and let me review visuals from anywhere.
- **The design conversation:** options with trade-offs, then my decision. This kept the creative decisions with me while the AI did the building.

## 7. Lessons

1. **Play-test early and often.** Most of the real design happened in play-test lists, not in the first design doc.
2. **Ask for options before decisions.** "Brainstorm and tell me before you act" gave better results than asking for a fix straight away.
3. **Insist on seeing it in the real game.** "Built and tested" isn't "visible in Play mode". Ask where to find each feature.
4. **Write feedback as numbered lists.** Every item gets an answer, and nothing gets lost.
5. **Guard the UI yourself.** Ask for previews and push for minimal layouts; layout is where the AI needs the most direction.

## 8. What's next

- **A VR version:** with hands, the depth problem largely disappears, and that is where scan puzzles shine.
- **The remaining features:** undo, dragging several pieces at once, a star rating, photo mode, and a replay of the build on the win screen.
- **User testing:** watching other people play and measuring where they get stuck, instead of relying on my own play-tests.

---

Concept, feature design and decisions: Mohitur Rahman Zidan. Built with Claude Code.
