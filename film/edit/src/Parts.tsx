import { Audio, Video } from "@remotion/media";
import { AbsoluteFill, interpolate, Sequence, staticFile, useCurrentFrame } from "remotion";
import { amber, fontFamily, paper } from "./brand";
import { Caption } from "./Caption";
import { Line } from "./timeline";

export const partsFrames = 150;

// The shot is 120 frames and the line is longer, so it plays a little slower to fill the scene.
const speed = 120 / partsFrames;
const apartAt = Math.round(72 / speed);

const built: Line = {
  file: "voice/n15.wav",
  from: 8,
  durationInFrames: 131,
  speaker: "narrator",
  caption: "Ons bou hom self. *Vervaardig en geprogrammeer* hier in Suid-Afrika.",
};

// Each part's name, the side its label stands on, and where its centre sits in the shot's last, held pose.
const parts = [
  { name: "Donker voorkant", left: true, x: 1000, y: 87 },
  { name: "Ligring", left: false, x: 989, y: 207 },
  { name: "Luidspreker", left: true, x: 924, y: 364 },
  { name: "Ses infrarooi ligte", left: false, x: 987, y: 452 },
  { name: "Radar", left: false, x: 1071, y: 594 },
  { name: "Kamera", left: true, x: 973, y: 652 },
  { name: "Raspberry Pi", left: true, x: 986, y: 767 },
  { name: "Agterkant", left: false, x: 970, y: 900 },
];

// How it is put together: the disc comes apart, and each part gets its name.
export const Parts: React.FC = () => {
  const frame = useCurrentFrame();

  return (
    <AbsoluteFill style={{ backgroundColor: "#000", fontFamily, color: paper }}>
      <Video src={staticFile("shots/shot8.mp4")} muted playbackRate={speed} />
      {parts.map((part, index) => {
        const left = part.left;
        const start = apartAt + index * 4;
        const lineEnd = left ? 700 : 1240;
        return (
          <div key={part.name} style={{ opacity: interpolate(frame, [start, start + 8], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
            <div
              style={{
                position: "absolute",
                top: part.y - 1,
                left: left ? lineEnd : part.x + 130,
                width: left ? part.x - 130 - lineEnd : lineEnd - part.x - 130,
                height: 3,
                backgroundColor: amber,
                opacity: 0.8,
              }}
            />
            <div
              style={{
                position: "absolute",
                top: part.y - 30,
                fontSize: 44,
                fontWeight: 600,
                ...(left ? { right: 1920 - lineEnd + 20, textAlign: "right" as const } : { left: lineEnd + 20 }),
              }}
            >
              {part.name}
            </div>
          </div>
        );
      })}
      <Sequence name={built.caption} from={built.from} durationInFrames={built.durationInFrames}>
        <Audio src={staticFile(built.file)} />
        <Caption line={built} />
      </Sequence>
    </AbsoluteFill>
  );
};
