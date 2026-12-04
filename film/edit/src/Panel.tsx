import { Audio, Video } from "@remotion/media";
import { AbsoluteFill, Easing, interpolate, Sequence, staticFile, useCurrentFrame } from "remotion";
import { amber, fontFamily, night, paper, violet } from "./brand";
import { Caption } from "./Caption";
import { Line } from "./timeline";

export const panelFrames = 216;

const asks: Line = {
  file: "voice/n8.wav",
  from: 40,
  durationInFrames: 82,
  speaker: "narrator",
  caption: "Dan maak hy *jou wakker,* en vra wat om te doen.",
};

const tapAt = 150;

// The wall panel waking: the app around a camera feed that looks like a feed, and the tap that answers it.
export const Panel: React.FC = () => {
  const frame = useCurrentFrame();
  const tapped = frame >= tapAt + 6;

  return (
    <AbsoluteFill style={{ backgroundColor: "#15161d", justifyContent: "center", alignItems: "center", fontFamily }}>
      <div
        style={{
          width: 1500,
          height: 780,
          borderRadius: 44,
          padding: 26,
          backgroundColor: "#000",
          boxShadow: "0 40px 120px rgba(0,0,0,0.7)",
          marginBottom: 190,
          scale: interpolate(frame, [0, 24], [0.94, 1], {
            extrapolateLeft: "clamp",
            extrapolateRight: "clamp",
            easing: Easing.bezier(0.16, 1, 0.3, 1),
            output: "perceptual-scale",
          }),
        }}
      >
        <div
          style={{
            width: "100%",
            height: "100%",
            borderRadius: 22,
            backgroundColor: night,
            color: paper,
            display: "flex",
            overflow: "hidden",
            opacity: interpolate(frame, [4, 20], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }),
          }}
        >
          <div style={{ flex: "0 0 62%", padding: 30, display: "flex", flexDirection: "column" }}>
            <div style={{ fontSize: 26, opacity: 0.7, marginBottom: 14 }}>Regstreekse beeld, hek</div>
            <div style={{ position: "relative", flex: 1, borderRadius: 6, overflow: "hidden", border: "3px solid #8a8d99" }}>
              <Video
                src={staticFile("shots/shot3.mp4")}
                muted
                loop
                style={{ width: "100%", height: "100%", objectFit: "cover", filter: "grayscale(1) contrast(1.25) brightness(0.85)" }}
              />
              <div style={{ position: "absolute", top: 14, left: 18, fontSize: 26, fontWeight: 600, fontFamily: "monospace", color: "#fff" }}>
                <span style={{ color: "#ff3b3b", opacity: Math.floor(frame / 12) % 2 === 0 ? 1 : 0.2 }}>●</span> REC  KAM 1
              </div>
              <div style={{ position: "absolute", bottom: 14, right: 18, fontSize: 26, fontFamily: "monospace", color: "#fff" }}>
                2026-12-04 02:14:{String(7 + Math.floor(frame / 24)).padStart(2, "0")}
              </div>
            </div>
          </div>
          <div style={{ flex: 1, padding: "30px 34px", display: "flex", flexDirection: "column", gap: 22 }}>
            <div style={{ display: "flex", alignItems: "center", gap: 16 }}>
              <div style={{ width: 44, height: 44, borderRadius: "50%", border: `6px solid ${amber}`, boxShadow: `0 0 24px ${amber}` }} />
              <div style={{ fontSize: 40, fontWeight: 800 }}>Nagwag</div>
            </div>
            <div style={{ fontSize: 46, fontWeight: 800, lineHeight: 1.15, marginTop: 10 }}>'n Man staan by jou hek.</div>
            <div style={{ fontSize: 30, lineHeight: 1.35, opacity: 0.8 }}>
              Ek het die lig aangeskakel en met hom gepraat. Hy antwoord nie. Wat moet ek doen?
            </div>
            <div style={{ flex: 1 }} />
            <div
              style={{
                position: "relative",
                fontSize: 36,
                fontWeight: 800,
                textAlign: "center",
                padding: "26px 0",
                borderRadius: 18,
                color: night,
                backgroundColor: tapped ? paper : amber,
              }}
            >
              {tapped ? "Sirene gaan af" : "Jaag hom weg"}
              <div
                style={{
                  position: "absolute",
                  left: "50%",
                  top: "50%",
                  width: 120,
                  height: 120,
                  marginLeft: -60,
                  marginTop: -60,
                  borderRadius: "50%",
                  border: `6px solid ${paper}`,
                  opacity: interpolate(frame, [tapAt, tapAt + 4, tapAt + 18], [0, 0.9, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }),
                  scale: interpolate(frame, [tapAt, tapAt + 18], [0.4, 1.6], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }),
                }}
              />
            </div>
            <div style={{ fontSize: 34, fontWeight: 600, textAlign: "center", padding: "22px 0", borderRadius: 18, border: `3px solid ${violet}` }}>
              Dis reg, ek ken hom
            </div>
          </div>
        </div>
      </div>
      <Sequence name={asks.caption} from={asks.from} durationInFrames={asks.durationInFrames}>
        <Audio src={staticFile(asks.file)} />
        <Caption line={asks} />
      </Sequence>
    </AbsoluteFill>
  );
};
