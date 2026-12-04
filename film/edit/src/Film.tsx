import { Audio, Video } from "@remotion/media";
import { AbsoluteFill, Sequence, staticFile } from "remotion";
import { night } from "./brand";
import { Caption } from "./Caption";
import { EndCard, IntroCard } from "./Cards";
import { endCard, intro, lines, shots } from "./timeline";

// The film: the clock, the six rendered shots, the voice and captions over them, and the close.
export const Film: React.FC = () => {
  return (
    <AbsoluteFill style={{ backgroundColor: night }}>
      <Sequence name="Clock" from={intro.from} durationInFrames={intro.durationInFrames}>
        <IntroCard />
      </Sequence>
      {shots.map((shot) => (
        <Sequence key={shot.file} name={shot.file} from={shot.from} durationInFrames={shot.durationInFrames}>
          <Video src={staticFile(shot.file)} muted />
        </Sequence>
      ))}
      <Sequence name="Close" from={endCard.from} durationInFrames={endCard.durationInFrames}>
        <EndCard />
      </Sequence>
      {lines.map((line) => (
        <Sequence key={line.file} name={line.caption} from={line.from} durationInFrames={line.durationInFrames}>
          <Audio src={staticFile(line.file)} />
          <Caption line={line} />
        </Sequence>
      ))}
    </AbsoluteFill>
  );
};
