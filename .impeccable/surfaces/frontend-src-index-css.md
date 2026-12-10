---
version: 1
slug: "frontend-src-index-css"
primary_target: "frontend/src/index.css"
related_targets: []
---

# Surface brief: Quizzard uygulama kabuğu ve tasarım sistemi (#26)

Scope: whole frontend (frontend/src/index.css and components). Mode: Experience (game surfaces) with Operate sub-surfaces (pack editor) inheriting the world at restraint.
Audience: friend groups, evening, living room; host on TV 2-4 m away, players on phones in hand.
Constraints: Turkish UI, no Kahoot look (no 2x2 colored answer boxes with shapes), no corporate SaaS, not childish. Existing tests stay green.

## Direction contract

THESIS: The TV is a lit Karagöz shadow-play screen in a dark room; phones are the rods that press puppets against it. Refuses the category default of a purple night sky with four colored answer tiles.

OWN-WORLD: Dark room ground (aubergine-black #170d12), a saturated saffron-ochre lit screen (perde) inside a dark wood frame, text set in shadow ink on the screen. Answer plates are cut-leather silhouettes with arched tops; each carries one punched colored eye (madder, indigo, leaf, saffron). Depth = distance from the screen: a plate far from the screen casts a wide soft shadow, a plate pressed on it casts almost none.

STORY: Visitor sees one bright screen, reads the question at monumental size, picks a plate; the plate presses onto the screen; right answers hold in leaf green, wrong ones tip over ("ters tepen büyü").

FIRST VIEWPORT: Host: frame fills the viewport, screen 85% of it, question at top center in display face, four plates in a row along the bottom of the screen, room code medallion in the frame's top-right, player rods along the frame's bottom edge. Player (phone): small screen strip on top with question number and timer, four plates stacked full-width in the thumb zone.

FORM: Karagöz Perdesi, position 1 on my ordered list (IMPECCABLE'S PICK, chosen over the roll). seed:6465146f9037b0ac. Signature interaction: press-to-screen (shadow collapses as the chosen plate meets the screen; wrong plate tips and drops). Motion grammar: one light-up of the screen on reveal, then only plate physics; all disabled under prefers-reduced-motion.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
