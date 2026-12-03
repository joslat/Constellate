# Graph visual language

## Principles

Ten rules govern every mark and every gesture. The first makes the rest trustworthy: nothing moves or glows unless the data changed.

1. **Every mark is data.** A particle, pulse or glow exists only because an event happened. There is no ambient animation.
2. **One channel, one meaning.** Shape says what kind of thing it is. Size says how much it matters. Brightness says how recently it was used. A ring says its state. Motion says change.
3. **Hue answers one question at a time.** The active lens decides whether hue means type, agent, community or evidence, and the legend always says which.
4. **Hue never works alone.** Only three hues stay distinct in every pairing, so each identity also carries a shape, a monogram or a position.
5. **Calm at rest, loud on change.** A resting graph is low contrast. Change earns contrast, then decays.
6. **Nothing teleports.** Every element enters from somewhere, leaves to somewhere, and holds its place between frames.
7. **Overview first, detail on demand.** Four zoom levels reveal progressively more, and labels appear only where they fit.
8. **Every gesture is a statement.** A gesture that reads runs a Cypher statement the viewer displays. A gesture that changes something is a write, recorded with you as its author. Either way the screen teaches the graph.
9. **Every verb on every input.** Peek, select, trace and act each have a form for mouse, touch, pen and hands. Nothing depends on hover or on a right button.
10. **Depth has one meaning.** The flat view is the plan view of a layered model: code on the ground, work above it, knowledge on top. Tilting reveals the layers and never rearranges them.

### Colour system

Colour does four separate jobs, and each has its own set.

| Job | Values | Rule |
| --- | --- | --- |
| Ground | Surface `#0f1626`; text `#f0efec`; muted text `#c3c2b7` | Labels never take an identity hue |
| Identity, in fixed order | Blue `#3987e5`, orange `#d95926`, aqua `#199e70`, yellow `#c98500`, magenta `#d55181`, green `#008300`, violet `#9085e9`, red `#e66767` | Assigned by first appearance and never reassigned; a ninth identity folds into "other". Paper white is reserved: solid for you, dashed for the overseer |
| State | Good `#0ca30c`, warning `#fab219`, serious `#ec835a`, critical `#d03b3b` | Reserved for state; always paired with a ring pattern or glyph |
| Recency | Brightness of the node's own colour, from 35% at rest to 100% | Decays with a 30-second half-life in live mode |

The application's frame uses these roles and adds none of its own. Its surface steps, lines and text greys are listed in the Application tab, with their contrast on the ground colour.

I ran the identity set through a palette validator on the navy surface. All eight clear 3:1 contrast and the adjacent-pair checks. When any two may sit side by side, as in a graph, only blue, orange and aqua stay distinct under colour-vision deficiency. That result is the reason for rule 4.

## Encoding

A node is read from the inside out: shape, size, ring, satellites, badges. A relationship is read by its line style, its width and its direction.

### Memory Navigator

The Memory Navigator uses circles for its Relate records. The mark inside the circle and its label identify the record kind. Sessions use `S` in the observed harness color. Harness nodes use their initials, such as `CC` for Claude Code. Checks use a tick or cross as well as color. The Node legend covers the record kinds and the Relationship legend explains the direction and meaning of each supported link. Dashed arrows show succession. Displaced nodes return with a damped spring when motion is enabled.

Relationship names sit at the midpoint of each arrow. Letter size follows the zoom and fits the available length. The selected relationship and its nearby links have priority where labels compete for space. Select a name to inspect the recorded relationship. List and the detail card show the exact ledger type.

The graph shows shared knowledge in context. An observed check can link to the exact file version, the producing session, its issued packet, the revision in that packet and the recorded human words behind the revision. Packet issuance leaves acknowledgement and model use unreported.

![encoding key · node anatomy, 6 shapes, 5 rings, 6 line styles](../figures/graph-01-encoding-key.png)

*encoding key · node anatomy, 6 shapes, 5 rings, 6 line styles*

The example node is a method that one agent owns. It ranked first in a search, carries a warning, and has five properties, one of them just changed.

### Node

| Part | Encodes | Values |
| --- | --- | --- |
| Shape | Kind family | Circle: thing, such as a file or symbol. Square: event, such as a tool call or change. Diamond: judgment, such as a decision or claim. Hexagon: actor. Star: knowledge. Capsule: intent, such as a task |
| Radius | Importance, called mass | Square-root scale from 6 to 40 px, device-independent. Mass blends structural rank with recent reads. The touch area never drops below 44 px |
| Fill | Identity under the active lens | Identity hues; neutral grey where the lens does not apply |
| Brightness | Recency | 35% at rest, 100% when just touched |
| Ring | State | Solid: confirmed. Dashed: provisional. Double: pinned. Partial arc: completeness. Notched in warning colour: conflict or broken constraint |
| Satellites | Properties | One small dot per property on an orbit, up to eight, then a count. A satellite with a tail changed recently |
| Badges | Four fixed corners | Top right: search rank. Bottom right: owner monogram. Bottom left: claim lock. Top left: warning |
| Label | Name | Shown when radius times zoom passes a threshold; otherwise on peek |

### Relationship

| Part | Encodes | Values |
| --- | --- | --- |
| Line style | Family | Solid, thin: structure. Solid with arrowhead: provenance. Dashed: dependency. Dotted, no arrow: similarity. Chevrons: succession |
| Width | Weight or multiplicity | 1 to 4 px. Parallel relationships merge into one line with a count |
| Curve | Nothing; it only aids reading | Gentle arcs. Parallel lines fan out. Self-loops draw as petals |
| Colour | Who is acting | Neutral at rest; the acting identity's hue while lit |
| Particles | A traversal or write in progress | Run from source to target, only during an event |
| Label | Type | On hover, and at the two closest zoom levels |
| Basis | How the relationship is known | In the label and the inspector: observed, declared or derived, with the rule's name for a derived one. The Evidence lens gives each basis its own hue |

Basis is the one addition from the second proposal. Observed means a hook or the engine recorded it. Declared means an agent or a person said so. Derived means the viewer computed it, as it does for similarity, overlap and who waits on whom. It takes no new mark, because every line channel already has a job. Three values fit the three hues that stay distinct in every pairing.

### Lens file

The mapping from labels to shapes, line families and hues lives in a small lens file beside the store. The viewer drafts it from `db.schema.visualization()`, and you edit it. An unknown store opens with every node as a circle and every line solid. The lens is view state, so it stays out of the graph.

## Layout and physics

The layout is a small physical system in which mass is importance. Heavy nodes pull their neighbourhood and barely move, so the things that matter become stable landmarks.

| Force | Rule | Effect |
| --- | --- | --- |
| Springs along relationships | Rest length by family: structure short, dependency medium, similarity long | Related things sit together |
| Repulsion between all nodes | Proportional to the product of the two masses | Nothing overlaps, and hubs get room |
| Gravity toward community centres | One well per community, at its centroid | Clusters read as separate systems |
| Inertia | Proportional to mass | Heavy nodes hold still while light ones settle around them |
| Collision | Radius plus the label box | Labels stay readable |
| Weak pull to the centre | Constant | The graph stays on screen |

### Mass

Mass blends structure with use: 0.6 times the node's share of PageRank plus 0.4 times its share of reads in the recent window. A pinned node never drops below half the maximum. The weights are a starting point to tune by eye. Relate ships no graph algorithms, so PageRank and community detection run in .NET on the pulled topology.

### Stability

- A new node enters at the centroid of its neighbours, or at the agent that wrote it, with zero velocity.
- Only nodes within two hops of a change are reheated. The rest of the graph stays still.
- Positions persist beside the lens file, so a store reopens as you left it.
- The camera moves by itself only in follow mode, where it pans over 600 ms to keep the action in the middle third of the screen.
- A dragged node stays anchored where you drop it until you release the anchor.

### Layout modes

| Mode | Use | Rule |
| --- | --- | --- |
| Constellation | Default | The force system above |
| Orbit | Focus on one node | The focus sits at the centre, with neighbours on rings by hop distance |
| Strata | Provenance and dependency chains | Layers by type or by depth, left to right |
| Timeline | Sessions and episodes | Horizontal position is time |

A mode change is staged: lines fade to 20%, nodes travel for 500 ms, lines return.

### Zoom levels

| Level | Shows |
| --- | --- |
| Galaxy | Communities as single discs sized by member count |
| System | Nodes and lines, with labels on the heaviest tenth |
| Planet | All labels, rings and satellites |
| Surface | Property cards and relationship labels |

As a target to confirm on your render engine, every node is drawn individually up to about 5,000 nodes. Past that, communities collapse into Galaxy discs that open as you zoom in.

## Interaction

Every verb has one visible response and, where it touches data, one statement. That statement appears in a ticker at the foot of the view with its engine time. The first table says what each verb does. The second says how to perform it on each kind of input.

| Verb | Response | Statement behind it |
| --- | --- | --- |
| Peek | The node lifts 8%. Its one-hop neighbourhood stays lit and the rest dims to 25%. Satellites open into property chips | None; uses loaded data |
| Select | The inspector shows properties, provenance and the statement that reproduces the node | Fetch one node by element id |
| Expand | One more hop. New neighbours fly out from the node | `MATCH (n)-[r]-(m) … RETURN r, m LIMIT 50` |
| Move and anchor | The node follows and stays where you drop it. An anchor mark appears | None; view state |
| Pan and zoom | Semantic zoom through the four levels | Loads detail for the visible region |
| Tilt | The camera leans from the plan view to at most 60 degrees, and the three strata separate | None |
| Menu | A radial menu of six: Expand, Hide, Anchor, Trace to, Why, Act | Depends on the item |
| Trace | The shortest path between two picked nodes lights as a ribbon | `MATCH p = shortestPath((a)-[*..8]-(b)) RETURN p` |
| Lasso | Everything inside the loop is selected, and the inspector lists it as a table | Fetch the selected nodes |
| Search | Live search. Hits pulse and show rank badges, and confirming frames them | `SEARCH` on the full-text and vector indexes |
| Query | Runs any Cypher and lights the result. A toggle adds `PROFILE` and playback | The statement itself |
| Scrub time | Replays to any moment, and switches between live and paused | Replays the event log |
| Switch lens | Hue changes meaning: type, agent, community, age or heat | None |
| Step focus | Focus moves through neighbours one at a time | None |
| Act | A change to the graph, written with you as its author | See Acting on the graph |

### Rules

- Peek changes light, never layout.
- Selection persists until Esc or a tap on empty space. Peek is transient.
- The radial menu holds six items at most.
- Every menu action also lives in the inspector and on the keyboard, so nothing depends on a long press.
- Clicking or tapping the ticker copies the statement.
- A thin line is never the only way in. The inspector lists a selected node's relationships, and picking a row selects the line.
- Selecting never acts. Anything that reaches an agent passes through a named act and its confirmation.

### Inputs

Mouse, touch, pen and hands are four ways to say the same fifteen verbs. A tablet and a desktop run the same view, and nothing is lost where hover or a right button is missing.

| Verb | Mouse and keys | Touch | Pen | Headset: eyes and hands |
| --- | --- | --- | --- | --- |
| Peek | Hover for 150 ms | Touch and hold for 150 ms | Hover the tip | Look at it |
| Select | Click | Tap | Tap | Look and pinch, or poke it |
| Expand | Double-click | Double-tap | Double-tap | Pinch twice |
| Move and anchor | Drag the node | Drag the node | Drag the node | Pinch and move your hand |
| Pan and zoom | Drag empty space; scroll | One finger on empty space; two-finger pinch | Fingers, as for touch | Grab with both hands and pull apart, or step closer |
| Tilt | Right-drag up or down | Two fingers dragged up or down | Fingers, as for touch | Move your head |
| Menu | Right-click | Keep holding to 550 ms | Tap with the barrel button | Pinch and hold |
| Trace | Click one node, Shift-click another | Touch both nodes at once | Tap one node, then another with the barrel button | Pinch one node in each hand |
| Lasso | Shift-drag on empty space | Lasso button, then draw | Draw a loop on empty space | Draw a loop with a pinched hand |
| Search | `/`, then type; Enter frames | Search field, typed or dictated | Search field, handwritten | Dictate |
| Query | Query bar | Query bar | Query bar | Pick a saved query |
| Scrub time | Drag the scrubber; Space | Drag the scrubber; tap to pause | Drag the scrubber | Grab the scrubber rail |
| Switch lens | Keys 1 to 5 | Lens chips | Lens chips | Palette at the wrist |
| Step focus | Tab and arrow keys; Enter; Esc | Not needed | Not needed | Look, then pinch |
| Act | Menu, or drag onto a target | Menu, or drag onto a target | Menu, or draw the relationship | Menu, or carry it to a target |

Voice is a fourth input, for the composer only. Dictation writes text into it and never sends or approves. The Application tab has the rule.

Rules for touch and pen:

- **A target is at least 44 px across, whatever the drawn radius.** Apple asks for 44 points and Material for 48, and [the accessibility floor is 24](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum) ([comparison](https://smashingmagazine.com/2024/07/getting-bottom-minimum-wcag-conformant-interactive-element-size/)). Where two targets overlap, the heavier node wins, then the nearer centre.
- **One finger acts on what it touches; two fingers always move the camera.** A finger on a node moves the node, a finger on empty space pans, and two fingers zoom or tilt wherever they land.
- **One hold, three stages.** Touch down and at 150 ms the node peeks. Keep holding and at 550 ms the menu opens. Lift before either and it is a tap.
- **Selection happens on release**, so a drag that starts on a node does not select it. [Avalonia 12 behaves this way](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes) for touch and pen.
- **The finger hides what it touches.** While a finger rests on a node, its label and state move to a callout above the fingertip.
- **Pen writes, fingers move.** A pen stroke on empty space is a lasso, and a stroke from one node to another proposes a relationship. Fingers never draw.
- **Touching two nodes at once traces between them.** It is the one verb that touch does better than a mouse.
- **A tablet draws the smallest node at 9 px instead of 6**, and labels appear one zoom level later.
- **A haptic tick marks a result**: an anchor set, a path found, an act written. [Avalonia 12.1](https://avaloniaui.net/blog/release-12-1) added a feedback call for sound and haptics on Android and iOS.

The timings and sizes are starting values to tune on a real tablet.

## Acting on the graph

The observatory is a control surface as well as a view. Nine gestures change the graph, and each one is a write with you as its author.

| Act | Gesture | What is written | Reaches |
| --- | --- | --- | --- |
| Pin rule | Menu, Act, Pin rule | `pinned` on the selected revision for retention. A double ring appears | Your working store |
| Correct | Menu, Act, Correct, then type | A new item that `SUPERSEDES` the old one. The old one dims and takes a dashed ring | The shared mind, as a proposal |
| Retract | Menu, Act, Retract, with a reason | A proposal keeps the exact reason. After the approved change, future deliveries exclude the retracted item and the original revision and receipts stay in history | The shared mind, as a proposal |
| Link | Drag from a node's rim to another node, or draw the line with the pen, then pick the type | One relationship, of a type the graph type allows between those two labels | The shared mind, as a proposal |
| Merge | Drag one node onto its duplicate and hold | Relationships re-pointed to the survivor, with `MERGED_FROM` | The shared mind, as a proposal |
| Promote | Drag an item to the edge that names the wider scope | A copy in the wider mind, with `GENERALIZES` back to its source | The workspace mind or your personal mind |
| Hand off | Drag a task onto an agent | A `Handoff` holding the task and the context a query selected for it | That agent, at its next turn |
| Answer | Tap a gate, then type or accept the draft | The gate's answer and who gave it | The waiting agent, at once |
| Lock | Menu, Act, Lock, on a file or task | A claim held by you | Every agent, before its next edit |

Rules:

- **An act is a write like any other.** It shows in the ticker as Cypher, animates with the change vocabulary below, and carries your light: solid paper white.
- **Confirmation grows with reach.** An act on your own store needs none. An act on the shared mind becomes a proposal that a pull request accepts. An act that reaches an agent first shows the exact words the agent will receive.
- **Undo is another act.** Nothing is silently deleted. A retraction leaves a ghost that you can restore.
- **The graph type decides what is possible.** An act it forbids is refused before it is sent, and the refusal names the rule.
- **A person outranks an agent.** When your correction and an agent's decision concern the same thing, agents receive yours.
- **A lock is enforced where the harness allows it.** The hook that runs before an edit asks the mind whether the path is claimed, and refuses the edit if it is. [Claude Code](https://code.claude.com/docs/en/hooks) documents a deny decision for that hook, and [Copilot's](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-hooks-reference) can allow, deny or modify a call. Confirm it for Codex's edit tool before relying on it.
- **An act has stages, and the screen shows which.** Proposed, sent, accepted by the harness, seen to take effect. A reply that never comes is shown as unknown and is never re-sent on a guess.
- **Acts target the present.** A node selected in a replay can be inspected, not acted on.
- **No act the harness cannot honour.** Where a harness cannot interrupt or hold, the menu says so. It does not show a button that does nothing.

Correct, Pin rule, Retract and Answer are enough for the hackathon. The rest can wait. **Give to session** shows a [delivery preview](application.md#deliveries) for the selected recipient and revision in a dedicated confirmation dialog.

## Animating change

Each kind of change has one signature motion, 200 to 600 ms long. Additions expand and removals contract, so the eye tells them apart without colour.

![storyboard · 4 changes, 3 frames each](../figures/graph-02-storyboard.png)

*storyboard · 4 changes, 3 frames each*

Blue marks what is arriving or changing, and a dashed outline marks what is leaving. Everything else stays where it was.

| Change | Motion | Duration | Ends as |
| --- | --- | --- | --- |
| Node added | A particle travels from the source to the landing spot. The node blooms from 0 to 115% and settles at 100%. One ring expands outward | 250 ms travel, 350 ms bloom, 600 ms ring | Full brightness, then decay |
| Relationship added | The line draws from source to target, then one particle runs along it. Both ends pulse | 300 ms draw, 400 ms particle | A neutral line |
| Property changed | That property's satellite flashes and completes one orbit. The node's ring ripples once | 500 ms | The satellite keeps a tail for 30 s |
| Node read | A thin ring closes inward onto the node. Size does not change | 300 ms | Brightness up by a third |
| Node removed | Its lines retract into it. The node drains to a hollow ring and contracts | 200 ms retract, 300 ms drain | A ghost ring for 3 s, then nothing |
| Relationship removed | The line breaks at its midpoint and retracts to both ends | 250 ms | Nothing |
| Two nodes merged | The absorbed node slides into the survivor and its lines re-route. The survivor grows and shows a double ring | 400 ms slide, 300 ms grow | One heavier node |
| Node superseded | The new node blooms beside the old one and a chevron line joins them. The old node dims to 40% with a dashed ring | 600 ms | Both remain; the old one reads as retired |
| Bulk load | Past 50 changes in a frame, items stop animating one by one. The community disc grows and its count ticks up | 400 ms | Updated counts |

The durations are starting values to tune on screen.

### Rules

- Within a frame, play removals first, then updates, then additions.
- Batch events into 100 ms frames. Stagger the items of a batch by 30 ms, capped at 400 ms in total.
- Ease out on entrances, ease in on exits, ease in and out on moves. The bloom overshoots slightly.
- In replay, a ghost stays until the scrubber passes it, so a paused frame shows what was just lost.
- With reduced motion on, nothing travels and no particles run. The element appears in place with a one-second outline.

## Query playback

A query plays back in four stages: seeds land, the match spreads hop by hop, the result paths solidify, and a plan strip shows what it cost.

![playback stages · operator times from my PROFILE run on Relate 1.0.0](../figures/graph-03-playback-stages.png)

*playback stages · operator times from my PROFILE run on Relate 1.0.0*

Grey nodes are neighbours that the pattern did not match. They stay visible so the path reads in its context.

1. **Seeds.** Index and search hits drop onto their nodes as pins, each with a rank badge and a score arc. Hits by meaning and hits by keyword arrive as two streams with different pin shapes.
2. **Spread.** A wavefront travels along the matched relationships, one hop per 400 ms beat. Each node reached shows its hop number.
3. **Result.** The matched paths thicken into ribbons. Hovering a row in the result table lights its ribbon, and the reverse.
4. **Plan strip.** Under the canvas sits one box per `PROFILE` operator, as wide as its share of the time, with rows and db hits inside. Notifications appear as chips that carry their remedy.

### What the replay is

Relate's profile reports totals per operator, not the nodes each operator visited. Playback therefore replays the paths the query returned, in hop order, and labels itself a result replay. It is a faithful picture of what matched. It is not a recording of the engine's internal order.

`PROFILE` also runs the statement it measures. I checked on 1.0.0: `PROFILE CREATE` left a node behind, and `EXPLAIN CREATE` did not. So playback profiles reads only. A write is planned with `EXPLAIN` and is never run a second time for the picture.

### By query kind

| Query kind | What plays |
| --- | --- |
| Multi-hop pattern | Seeds at the anchored end, then one beat per hop |
| Variable-length pattern | Beats run to the longest match; shorter matches stop early and hold |
| Shortest path | Two fronts leave both ends and meet; the meeting hop flashes |
| Hybrid search | Two seed streams; a node found by both shows both pin shapes |
| Search, then traverse | Seeds from the index, then a spread from each seed |
| Write | The change animations, in statement order |

### Controls

- Step one hop forward or back.
- Change speed from a quarter to four times.
- Show pruned: light the relationships tried and rejected at each hop. This runs extra queries, so it is off by default.
- Loop, for presenting.

## Depth: plan view, tilt and headsets

The flat language above is the plan view of a three-layer model. Designing it that way costs nothing in 2D, and the same scene can then tilt on a screen or stand on a table in a headset.

### What depth means

| Stratum | Holds | Shapes |
| --- | --- | --- |
| Knowledge, on top | Decisions, facts, memories | Diamonds and stars |
| Work, in the middle | Sessions, turns, changes, tool calls, tasks, claims, agents | Squares, capsules, hexagons |
| Code, on the ground | Files, symbols, tests | Circles |

- Horizontal position comes from the layout and is the same in every view. Height comes only from the stratum.
- A relationship inside a stratum lies flat. A relationship between strata is a thread that rises or falls, so provenance reads as height.
- The headline trace runs from a test through two symbols and a change to a session and its decision. Tilted, it is visibly a climb from the ground to the top.
- Shape, mass, ring, satellites, line families and brightness keep their meanings.

![strata · 10 nodes, 3 layers, 1 traced path](../figures/graph-04-strata.png)

*strata · 10 nodes, 3 layers, 1 traced path*

Both halves show the same nodes at the same horizontal positions. The blue path is the trace from a failing test to the decision behind it.

### Does the third dimension help?

It helps with one job, following paths through a dense graph, and only when the display supplies real depth cues.

- [Ware and Franck](https://scholars.unh.edu/ccom/939) measured how large a graph people could trace paths in at a fixed error rate. Stereo with head tracking tripled that size against a flat view. Stereo alone gave 1.6 times and head-coupled motion alone 2.2 times, so motion mattered more than stereo.
- [A 2020 study](https://par.nsf.gov/servlets/purl/10388133) compared a headset with a desktop. Immersion reduced the confusion caused by edge crossings and overlapping nodes. The flat view gave the better overview and did better where spatial memory mattered.

These are laboratory tasks on abstract graphs with few labels, so read them as direction. The table is my reading of those results, plus what each display can physically show.

| Job | Flat plan | Tilt on a screen | Headset |
| --- | --- | --- | --- |
| Overview of the whole mind | Best | Good | Weaker |
| Reading labels and properties | Best | Good | Weakest |
| Following a multi-hop path through a dense area | Hardest | Better | Best |
| Seeing provenance across kinds | By line style only | By height | By height, from any side |
| Keeping several agents in the corner of your eye | Costs a monitor | Costs a monitor | A tabletop beside the keyboard |
| Typing Cypher and making precise edits | Best | Best | Poor |
| The two-minute video | Best | Strong as one camera move | Adds nothing a viewer can see |

So: design and ship in 2D. Add the tilt as a single camera move for the trace beat if time allows. Treat a headset as a second renderer after the hackathon.

### Rules for a headset

- **The model is world-locked and table-sized.** The orrery is a disc about 70 cm across at arm's length, in passthrough, so the keyboard and monitor stay visible. Only the sky is room-scale.
- **The scene moves only when your hand moves it.** Follow mode becomes a beacon at the edge of view that points at activity you are not facing.
- **Labels are billboards at a fixed apparent size**, shown for the heaviest tenth of nodes and for whatever you look at.
- **A gaze target needs about 60 points of area, counting the space around it.** That is [Apple's figure for visionOS](https://developer.apple.com/wwdc23/10073). Light nodes get an invisible volume larger than the mark.
- **Look to peek, pinch to select, pinch and pull to move, two hands to scale and turn.**
- **Mode changes fade.** Nothing flies past your head.
- **Strata sit about a sixth of the disc's width apart**, so the plan view still reads when you look straight down.

The sizes are starting values. I have not tested them in a headset.

### Routes to a headset

| Route | Language | Reaches | Note |
| --- | --- | --- | --- |
| [StereoKit](https://www.nuget.org/packages/StereoKit/) | C# | Headsets with an OpenXR runtime | A C# rendering library for mixed and virtual reality. Stable at 0.3.11, with 0.4 previews still shipping in August 2026. It would reuse the scene model and Relate.NET |
| A WebXR page | TypeScript | Meta Quest's browser, with passthrough and hand tracking; Safari on Vision Pro, for full immersion only | Consumes the event stream over a socket, with nothing to install. [Vision Pro's Safari does not offer passthrough sessions](https://www.testmuai.com/learning-hub/webxr-compatible-browsers/) |
| A native visionOS app | Swift | Vision Pro, with passthrough | Relate ships a Swift binding, so the store could be embedded. I have not tried it |

None of the three is in scope for 11 December.

## Building it in Avalonia and SkiaSharp

The viewer is three loops on three threads: data in, layout, and drawing. It reuses the AgentMind render engine and adds a graph model, a layout worker and an event clock.

| Part | Approach |
| --- | --- |
| Data in | Pull the topology from Relate at open, then consume events: in process from the mind host, or by polling an indexed sequence on a followed store |
| Graph model | Arrays of positions, velocities, mass and state, indexed by stable integers mapped from element ids |
| Layout worker | Fixed-timestep integration on its own thread, with one quadtree serving both repulsion and hit-testing, and local reheating |
| Drawing | A SkiaSharp custom draw on the render thread, batched by shape, with no allocation per frame |
| Glow and rings | A small shader, or pre-rendered sprites if the shader costs too much |
| Event clock | One clock drives live mode and replay, so the same code animates both |
| Replay | The event log, plus a keyframe of positions every few hundred events |
| Algorithms | PageRank by power iteration and communities by label propagation, in .NET, on a background task |
| Recording | Fixed-rate frame capture to an image sequence, for the demo video |
| Accessibility | A reduced-motion flag, keyboard traversal, and a table view of the current selection |
| Input | Avalonia pointer events carry mouse, touch and pen through one path. Map them to the fifteen verbs in one place, so the renderer never sees a device |
| Depth | Positions hold three numbers from the start, with height set by stratum. The layout worker projects them, sorts by depth and scales radius by distance. SkiaSharp still draws flat sprites, so the tilt needs no 3D API |
| Second renderer | The scene model and the event stream are the contract. A tablet, browser or headset renderer consumes them and shares no drawing code |

The measured numbers support this shape. An in-process query costs about 26 microseconds, so reading detail on hover is free. Pulling 20,000 nodes and 100,000 relationships took under a second through the CLI, so opening a store is quick. A change poll needs an index on its sequence property to stay under a millisecond.

Targets to confirm: 60 frames per second with 5,000 nodes and 20,000 lines drawn individually, on the machine you will record on.
