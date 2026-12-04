import { Composition } from "remotion";
import { Film } from "./Film";
import { Panel, panelFrames } from "./Panel";
import { Parts, partsFrames } from "./Parts";
import { alarmFrames, holidayFrames, HolidaySummary, NameCard, nameFrames, PhoneAlarm, Problem, problemFrames } from "./Screens";
import { fps, totalFrames } from "./timeline";

const size = { fps, width: 1920, height: 1080 };

// The night scene as it is edited today, and each new screen on its own until the whole video is laid.
export const RemotionRoot: React.FC = () => {
  return (
    <>
      <Composition id="Nagwag" component={Film} durationInFrames={totalFrames} {...size} />
      <Composition id="Problem" component={Problem} durationInFrames={problemFrames} {...size} />
      <Composition id="NameCard" component={NameCard} durationInFrames={nameFrames} {...size} />
      <Composition id="Panel" component={Panel} durationInFrames={panelFrames} {...size} />
      <Composition id="PhoneAlarm" component={PhoneAlarm} durationInFrames={alarmFrames} {...size} />
      <Composition id="HolidaySummary" component={HolidaySummary} durationInFrames={holidayFrames} {...size} />
      <Composition id="Parts" component={Parts} durationInFrames={partsFrames} {...size} />
    </>
  );
};
