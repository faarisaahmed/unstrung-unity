# Thirteen memories

When Bead beats a boss that holds a power, the screen goes to a painting: what that creature remembers of the
night the Moon's strand came apart. Then the power is Bead's. Read together they are a mystery: everyone says the strand was
**cut**. It was not. The **clasp**, the smallest bead, let go. Bead is the clasp and does not know it. The pictures should drop hints
and never say it outright before number 9.

Look: exactly the family of `art-99-story.js` (look at `devtools/work/storyall.png`), with a memory's own mark: colours a little drained except the bead-light and
the **red thread, which runs through every one of the thirteen, entering from the left edge and leaving by the right edge**, so the pictures string together.
Edges fall away into dark ink (a soft uneven vignette). The lower quarter must be calm and dark: words lie there. No words in the picture.
One clear idea per picture, readable in two seconds, strong silhouette, a dramatic scale contrast (something vast, something tiny).

Faces: two plain lit or dark ovals at most, closed eyes one curved stroke each. No pupils, lashes, brows, noses, lips, smiles, moustaches. Bead (rarely shown) is `STORY.hero`, a
lumpy ball of red yarn, never a circle, never a bandana. Bosses must look like themselves in the game: rebuild them from their own parts with `STORY.rigIn(c, 'boss/<id>', x, y, px, opts)`
and relight them (`relit`, `rim`), or draw them as big silhouettes from those shapes. Rigs are declared in `art-40-gnarlknot.js`, `art-41-<id>.js`.

How: helpers are in `window.STORY` (`page` there is for story pages; make your own sprites). For each memory two sheets, W 1600 H 900:
`sprite('ui/mem_<id>', 1600, 900, 200, .5, .5, back, 6)` opaque, whole scene except the front, and `sprite('ui/mem_<id>.near', 1600, 900, 200, .5, .5, near, 5)` see-through foreground framing
(grass, pins, folds, edges, dark) that slides over it. Note STORY.W/H are 1920x1080: helpers like `sky` paint that box, so scale the canvas by 1600/1920 at the start of each sheet and compose in 1920x1080.
Render: `node render.mjs --sheet /abs/out.png ui/mem_<id>` (always a prefix). LOOK at every picture with Read, composited (back + near), and redo what is weak; expect 2-3 passes each.

| id (file name) | picture |
|---|---|
| gnarlknot | The strand split across a night sky, two torn ends; the knot, vast, straining between them, holding both, thread cutting into it. Tiny beads sliding past it into the dark. |
| mossmother | A burr seed the size of a hill closed tight round one warm point of light that leaks between its hooks. The hem of a dark blue cloak (the Moon's) dragging away. |
| petalmaw | A glass greenhouse at night, one huge flower bending over and closing on a glowing bead, every pane lit from inside by it. |
| wickwidow | A black hillside of a thousand small candles, one for each fallen bead, and the widow, tall and stooped, lighting one more. |
| sporecap | Beads coming down through giant mushrooms slowly, like seeds, not like stones; the elder looking up. Peaceful. (Clue: they were let go, not dropped.) |
| gearwright | The Guild's iron colossus with a needle as tall as a tower, kneeling to sew a torn strand, the eye of the needle empty. |
| gullet | Deep under water a leviathan curled round a light, its mouth shut on it; far, far above, the Moon wobbling on the surface. |
| vitrius | A furnace hall, shelf over shelf of dull glass copies of one bead, and the glassblower with his back to us, the only real light shining out through his own chest. |
| prismwarden | A crystal hall of mirrors: in every facet, the same broken end of the strand, seen close. The end is round and clean: a small open loop, a clasp left open, not a cut. |
| carillon | A bell tower above clouds, the great bell swinging, light for a clapper, rings of sound going up to a small tired Moon who bows her head. |
| quill | The archivist bent over a page as wide as a floor; on the page, in ink and one red line, the Moon with her head bowed and one very small bead behind her neck, open. |
| gnash | Dark burrow, the brood-mother's swollen lit belly; through its skin the shadow of beads falling, and last of all a very small round one trailing a curl of thread. |
| rimehorn | A wall of blue ice, the stag before it, head lowered; frozen in the ice, huge and clear, the last instant: a small clasp-bead standing open, two ends of red thread drifting off it. It is exactly the shape of Bead. |
