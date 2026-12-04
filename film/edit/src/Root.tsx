import { Composition } from "remotion";
import { Film } from "./Film";
import { Panel, panelFrames } from "./Panel";
import { fps, totalFrames } from "./timeline";

// The night scene as it is edited today, and each new screen on its own until the whole video is laid.
export const RemotionRoot: React.FC = () => {
  return (
    <>
      <Composition id="Nagwag" component={Film} durationInFrames={totalFrames} fps={fps} width={1920} height={1080} />
      <Composition id="Panel" component={Panel} durationInFrames={panelFrames} fps={fps} width={1920} height={1080} />
    </>
  );
};
