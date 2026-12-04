import { Composition } from "remotion";
import { Film } from "./Film";
import { fps, totalFrames } from "./timeline";

export const RemotionRoot: React.FC = () => {
  return <Composition id="Nagwag" component={Film} durationInFrames={totalFrames} fps={fps} width={1920} height={1080} />;
};
