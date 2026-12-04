# The Nagwag film's edit

This folder turns the six shots Blender rendered into the film a person watches. It is a
[Remotion](https://www.remotion.dev/) project, which means the film is written as code: a list of what plays
when, and a few small React components that draw the words. Change a caption or move a line, render again,
and the film follows.

The shots themselves are not made here. They come from the Blender scene in `../scene`, and this project only
lays them end to end and adds what a render cannot: the clock at the start, the Afrikaans voice, a caption
under every spoken line so the film reads with the sound off, and the closing card with the credits that two
of the man's clothes ask for.

## Where to change things

Almost everything you would want to change is in `src/timeline.ts`. It holds which shot starts on which
frame, which voice file plays when with its caption, and the credit lines. The words between two stars in a
caption are shown bold. `src/Cards.tsx` draws the clock and the closing card, `src/Caption.tsx` draws a
caption, and `src/brand.ts` holds the colours and the font.

## Making the film

You need Node.js 22. Then, in this folder:

```
npm install
npm run film
```

`npm run film` first copies the shots from `../scene/shots` into `public/shots`, then renders
`../scene/nagwag-film.mp4`. To watch and scrub the film while you change it, run `npm run dev`.

## What is whose

Remotion is free for one person and for a company of up to three people, by
[its own licence](https://github.com/remotion-dev/remotion/blob/main/LICENSE.md), read on 2026-12-04. A larger
company needs a paid licence. The font is Inter, under the SIL Open Font License, and its licence sits beside
it in `public/fonts`. The voice is Azure Speech's Afrikaans voice af-ZA-WillemNeural, a man's, made from the lines in the script.
The lines Nagwag speaks itself are the same voice, a little lower and slower.
