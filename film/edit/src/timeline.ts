// The whole edit as data: which shot plays when, what is said and what is read.
// Every time is a frame at 24 frames a second.
export const fps = 24;

export const intro = { from: 0, durationInFrames: 72 };

export type Shot = { file: string; from: number; durationInFrames: number };

export const shots: Shot[] = [
  { file: "shots/shot1.mp4", from: 72, durationInFrames: 96 },
  { file: "shots/shot2.mp4", from: 168, durationInFrames: 96 },
  { file: "shots/shot3.mp4", from: 264, durationInFrames: 72 },
  { file: "shots/shot4.mp4", from: 336, durationInFrames: 96 },
  { file: "shots/shot5.mp4", from: 432, durationInFrames: 96 },
  { file: "shots/shot6.mp4", from: 528, durationInFrames: 96 },
];

export const endCard = { from: 624, durationInFrames: 108 };

export const totalFrames = endCard.from + endCard.durationInFrames;

// Who speaks a line: the narrator, or the Nagwag itself through its speaker.
export type Speaker = "narrator" | "nagwag";

export type Line = {
  file: string;
  from: number;
  durationInFrames: number;
  speaker: Speaker;
  // The caption, with the words between stars shown bold.
  caption: string;
};

export const lines: Line[] = [
  { file: "voice/n1.wav", from: 6, durationInFrames: 96, speaker: "narrator", caption: "02:14. Iets het in jou erf *beweeg.*" },
  { file: "voice/n4.wav", from: 106, durationInFrames: 60, speaker: "narrator", caption: "Sê nou iets was *wakker,* en kon dink?" },
  { file: "voice/n7.wav", from: 174, durationInFrames: 114, speaker: "narrator", caption: "'n Man by jou hek is anders. Hy skakel *sy lig* aan, en praat met hom." },
  { file: "voice/u1.wav", from: 350, durationInFrames: 66, speaker: "nagwag", caption: "Jy is op kamera. Kan ek jou help?" },
  { file: "voice/n8.wav", from: 440, durationInFrames: 64, speaker: "narrator", caption: "Dan maak hy *jou wakker,* en vra wat om te doen." },
  { file: "voice/n12.wav", from: 545, durationInFrames: 60, speaker: "narrator", caption: "Nagwag. *Wakker terwyl jy slaap.*" },
];

export const credits = [
  "Knitted Sweater 02 deur Mindfront, CC BY 4.0",
  "Running Shoes 01 deur punkduck, CC BY 3.0",
  "Liggaam, hare en broek: MakeHuman, CC0. Erf en bome: Poly Haven, CC0.",
];
