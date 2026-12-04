import { AbsoluteFill, Easing, interpolate, useCurrentFrame } from "remotion";
import { amber, fontFamily, night, paper, violet } from "./brand";
import { credits, endCard, intro } from "./timeline";

// The opening: black, and the time on a clock.
export const IntroCard: React.FC = () => {
  const frame = useCurrentFrame();

  return (
    <AbsoluteFill style={{ backgroundColor: night, justifyContent: "center", alignItems: "center" }}>
      <div
        style={{
          fontFamily,
          fontSize: 260,
          fontWeight: 800,
          letterSpacing: -6,
          color: paper,
          opacity: interpolate(
            frame,
            [0, 10, intro.durationInFrames - 8, intro.durationInFrames],
            [0, 1, 1, 0],
            { extrapolateLeft: "clamp", extrapolateRight: "clamp" },
          ),
        }}
      >
        02:14
      </div>
    </AbsoluteFill>
  );
};

// The close: the name, the line, that it is a concept, and who made what.
export const EndCard: React.FC = () => {
  const frame = useCurrentFrame();

  return (
    <AbsoluteFill
      style={{
        backgroundColor: night,
        justifyContent: "center",
        alignItems: "center",
        fontFamily,
        color: paper,
        opacity: interpolate(frame, [0, 10, endCard.durationInFrames - 6, endCard.durationInFrames], [0, 1, 1, 0], {
          extrapolateLeft: "clamp",
          extrapolateRight: "clamp",
        }),
      }}
    >
      <div
        style={{
          width: 150,
          height: 150,
          borderRadius: "50%",
          border: `10px solid ${violet}`,
          boxShadow: `0 0 70px ${violet}`,
          marginBottom: 44,
          scale: interpolate(frame, [0, 18], [0.7, 1], {
            extrapolateLeft: "clamp",
            extrapolateRight: "clamp",
            easing: Easing.bezier(0.16, 1, 0.3, 1),
            output: "perceptual-scale",
          }),
        }}
      />
      <div style={{ fontSize: 150, fontWeight: 800, letterSpacing: -3 }}>Nagwag</div>
      <div style={{ fontSize: 60, fontWeight: 600, color: amber, marginTop: 8 }}>Wakker terwyl jy slaap.</div>
      <div style={{ fontSize: 34, marginTop: 40, opacity: 0.8 }}>'n Konsep. Nog nie gebou nie.</div>
      <div style={{ position: "absolute", bottom: 100, left: 160, right: 160, textAlign: "center", fontSize: 26, lineHeight: 1.5, opacity: 0.7 }}>
        {credits.map((credit) => (
          <div key={credit}>{credit}</div>
        ))}
      </div>
    </AbsoluteFill>
  );
};
