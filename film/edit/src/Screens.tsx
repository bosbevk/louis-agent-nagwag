import { Audio } from "@remotion/media";
import { AbsoluteFill, Easing, interpolate, Sequence, staticFile, useCurrentFrame } from "remotion";
import { amber, fontFamily, night, paper, violet } from "./brand";
import { Caption } from "./Caption";
import { Line } from "./timeline";

const clamp = { extrapolateLeft: "clamp", extrapolateRight: "clamp" } as const;
const danger = "#ff4d4d";

// A spoken line with its caption, on a screen's own clock.
const Spoken: React.FC<{ line: Line }> = ({ line }) => (
  <Sequence name={line.caption} from={line.from} durationInFrames={line.durationInFrames}>
    <Audio src={staticFile(line.file)} />
    <Caption line={line} />
  </Sequence>
);

// A phone standing upright, holding whatever a screen shows on it.
const Phone: React.FC<{ children: React.ReactNode; shake?: number }> = ({ children, shake = 0 }) => (
  <div
    style={{
      width: 430,
      height: 800,
      borderRadius: 56,
      padding: 16,
      backgroundColor: "#000",
      boxShadow: "0 30px 90px rgba(0,0,0,0.7)",
      scale: 0.86,
      rotate: `${shake}deg`,
    }}
  >
    <div style={{ width: "100%", height: "100%", borderRadius: 42, overflow: "hidden", backgroundColor: night, color: paper, fontFamily, display: "flex", flexDirection: "column", padding: 28 }}>
      {children}
    </div>
  </div>
);

export const problemFrames = 264;
const alarmLine: Line = { file: "voice/n2.wav", from: 6, durationInFrames: 133, speaker: "narrator", caption: "Jou alarm ken nie *'n kat van 'n man* nie. So dit maak jou wakker vir albei." };
const cameraLine: Line = { file: "voice/n3.wav", from: 146, durationInFrames: 107, speaker: "narrator", caption: "Jou kamera kan. Maar dit wys jou eers *in die oggend.*" };

// The problem: an alarm that shouts at a cat, and a camera whose clip waits for the morning.
export const Problem: React.FC = () => {
  const frame = useCurrentFrame();
  const flash = Math.floor(frame / 6) % 2 === 0;

  return (
    <AbsoluteFill style={{ backgroundColor: "#101117", fontFamily, color: paper, flexDirection: "row", justifyContent: "center", alignItems: "center", gap: 200, paddingBottom: 250 }}>
      <div style={{ textAlign: "center", opacity: interpolate(frame, [0, 10, 140, 150], [0, 1, 1, 0.25], clamp) }}>
        <div style={{ width: 360, height: 360, borderRadius: 40, backgroundColor: "#e9e9ee", display: "flex", justifyContent: "center", alignItems: "center", boxShadow: flash && frame < 140 ? `0 0 140px ${danger}` : "none" }}>
          <div style={{ width: 150, height: 150, borderRadius: "50%", backgroundColor: flash && frame < 140 ? danger : "#7a1f1f" }} />
        </div>
        <div style={{ fontSize: 44, fontWeight: 800, marginTop: 34 }}>02:14, alarm</div>
        <div style={{ fontSize: 34, opacity: 0.75, marginTop: 6 }}>Dit was die kat.</div>
      </div>
      <div style={{ opacity: interpolate(frame, [140, 152], [0.25, 1], clamp) }}>
        <Phone>
          <div style={{ fontSize: 96, fontWeight: 800, textAlign: "center", marginTop: 30 }}>07:00</div>
          <div style={{ fontSize: 26, textAlign: "center", opacity: 0.7 }}>Saterdag 5 Desember</div>
          <div style={{ marginTop: 60, padding: 22, borderRadius: 24, backgroundColor: "rgba(255,255,255,0.12)" }}>
            <div style={{ fontSize: 24, opacity: 0.7 }}>Kamera, 02:14</div>
            <div style={{ fontSize: 30, fontWeight: 600, marginTop: 6 }}>Beweging by die hek. 1 nuwe opname.</div>
          </div>
          <div style={{ marginTop: 18, fontSize: 24, opacity: 0.6, textAlign: "center" }}>Vyf uur gelede</div>
        </Phone>
      </div>
      <Spoken line={alarmLine} />
      <Spoken line={cameraLine} />
    </AbsoluteFill>
  );
};

export const nameFrames = 144;
const nameLine: Line = { file: "voice/n5.wav", from: 10, durationInFrames: 117, speaker: "narrator", caption: "Nagwag. 'n Nagwag *wat dink,* voor hy jou wakker maak." };

// The answer: the halo as the mark, and the name.
export const NameCard: React.FC = () => {
  const frame = useCurrentFrame();

  return (
    <AbsoluteFill style={{ backgroundColor: night, fontFamily, color: paper, justifyContent: "center", alignItems: "center", paddingBottom: 150 }}>
      <div
        style={{
          width: 300,
          height: 300,
          borderRadius: "50%",
          border: `16px solid ${violet}`,
          boxShadow: `0 0 ${interpolate(frame, [0, 40], [20, 130], clamp)}px ${violet}`,
          scale: interpolate(frame, [0, 30], [0.6, 1], { ...clamp, easing: Easing.bezier(0.16, 1, 0.3, 1), output: "perceptual-scale" }),
        }}
      />
      <div style={{ fontSize: 190, fontWeight: 800, letterSpacing: -4, marginTop: 30, opacity: interpolate(frame, [18, 34], [0, 1], clamp) }}>Nagwag</div>
      <Spoken line={nameLine} />
    </AbsoluteFill>
  );
};

export const alarmFrames = 168;
const sirenLine: Line = { file: "voice/n13.wav", from: 8, durationInFrames: 141, speaker: "narrator", caption: "Klim hy oor, vra Nagwag nie meer nie. *Sy sirene gaan af,* en jou foon ook." };

// The phone ringing when a man is over the gate.
export const PhoneAlarm: React.FC = () => {
  const frame = useCurrentFrame();
  const pulse = Math.floor(frame / 5) % 2 === 0;

  return (
    <AbsoluteFill style={{ backgroundColor: pulse ? "#2a0a0d" : "#14080a", justifyContent: "center", alignItems: "center", paddingBottom: 290 }}>
      <Phone shake={Math.sin(frame * 1.7) * 2.2}>
        <div style={{ display: "flex", alignItems: "center", gap: 14 }}>
          <div style={{ width: 40, height: 40, borderRadius: "50%", border: `6px solid ${danger}`, boxShadow: `0 0 26px ${danger}` }} />
          <div style={{ fontSize: 34, fontWeight: 800 }}>Nagwag</div>
        </div>
        <div style={{ fontSize: 64, fontWeight: 800, lineHeight: 1.1, marginTop: 60, color: pulse ? danger : paper }}>Iemand is oor jou hek.</div>
        <div style={{ fontSize: 30, lineHeight: 1.35, marginTop: 24, opacity: 0.85 }}>02:16. Die sirene is aan en die lig is op hom.</div>
        <div style={{ flex: 1 }} />
        <div style={{ fontSize: 34, fontWeight: 800, textAlign: "center", padding: "24px 0", borderRadius: 20, color: night, backgroundColor: paper }}>Wys my</div>
        <div style={{ fontSize: 30, fontWeight: 600, textAlign: "center", padding: "20px 0", borderRadius: 20, marginTop: 14, border: `3px solid ${paper}` }}>Stil die alarm</div>
      </Phone>
      <Spoken line={sirenLine} />
    </AbsoluteFill>
  );
};

export const holidayFrames = 192;
const holidayLine: Line = { file: "voice/n14.wav", from: 8, durationInFrames: 172, speaker: "narrator", caption: "Op vakansie kry jy *een boodskap per dag:* alles is reg. By 'n besigheid groet hy ná ure, en neem 'n boodskap." };

const day = ["'n Koerier het 'n pakkie by die hek gelos, 10:42.", "Die tuindiens was hier van 13:00 tot 15:10.", "Twee katte in die nag. Niemand by die hek nie."];

// The friendly side: one calm message a day while the owner is away.
export const HolidaySummary: React.FC = () => {
  const frame = useCurrentFrame();

  return (
    <AbsoluteFill style={{ background: "linear-gradient(#f6c98a, #e58f6a)", justifyContent: "center", alignItems: "center", paddingBottom: 330 }}>
      <Phone>
        <div style={{ display: "flex", alignItems: "center", gap: 14 }}>
          <div style={{ width: 40, height: 40, borderRadius: "50%", border: `6px solid ${violet}`, boxShadow: `0 0 20px ${violet}` }} />
          <div style={{ fontSize: 34, fontWeight: 800 }}>Nagwag</div>
        </div>
        <div style={{ fontSize: 26, opacity: 0.7, marginTop: 40 }}>Vandag by die huis, 18:00</div>
        <div style={{ fontSize: 58, fontWeight: 800, marginTop: 6, color: amber }}>Alles is reg.</div>
        {day.map((item, index) => (
          <div
            key={item}
            style={{
              fontSize: 27,
              lineHeight: 1.3,
              marginTop: 22,
              padding: 18,
              borderRadius: 18,
              backgroundColor: "rgba(255,255,255,0.1)",
              opacity: interpolate(frame, [24 + index * 16, 36 + index * 16], [0, 1], clamp),
              translate: interpolate(frame, [24 + index * 16, 36 + index * 16], ["0px 14px", "0px 0px"], clamp),
            }}
          >
            {item}
          </div>
        ))}
      </Phone>
      <Spoken line={holidayLine} />
    </AbsoluteFill>
  );
};
