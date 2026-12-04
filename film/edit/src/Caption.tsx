import { AbsoluteFill, Easing, interpolate, useCurrentFrame } from "remotion";
import { amber, fontFamily, paper } from "./brand";
import { Line } from "./timeline";

// One line at the foot of the picture, so the film reads with the sound off.
export const Caption: React.FC<{ line: Line }> = ({ line }) => {
  const frame = useCurrentFrame();
  const parts = line.caption.split("*");
  const spoken = line.speaker === "nagwag";

  return (
    <AbsoluteFill style={{ justifyContent: "flex-end", alignItems: "center", padding: "0 160px 110px" }}>
      <div
        style={{
          fontFamily,
          fontSize: 58,
          fontWeight: 600,
          lineHeight: 1.25,
          textAlign: "center",
          color: paper,
          padding: "22px 44px",
          borderRadius: 22,
          backgroundColor: spoken ? "rgba(107,77,255,0.82)" : "rgba(7,8,15,0.72)",
          border: spoken ? `3px solid ${paper}` : "none",
          opacity: interpolate(
            frame,
            [0, 6, line.durationInFrames - 6, line.durationInFrames],
            [0, 1, 1, 0],
            { extrapolateLeft: "clamp", extrapolateRight: "clamp" },
          ),
          translate: interpolate(frame, [0, 8], ["0px 18px", "0px 0px"], {
            extrapolateLeft: "clamp",
            extrapolateRight: "clamp",
            easing: Easing.bezier(0.16, 1, 0.3, 1),
          }),
        }}
      >
        {spoken ? <span style={{ fontWeight: 800, color: paper }}>Nagwag: </span> : null}
        {parts.map((part, index) => (
          <span key={index} style={index % 2 === 1 ? { fontWeight: 800, color: spoken ? paper : amber } : undefined}>
            {part}
          </span>
        ))}
      </div>
    </AbsoluteFill>
  );
};
