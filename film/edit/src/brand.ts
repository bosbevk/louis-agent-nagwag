import { loadFont } from "@remotion/fonts";
import { staticFile } from "remotion";

// Inter, kept in public/fonts so a render needs no network (SIL Open Font License).
export const fontFamily = "Inter";

loadFont({ family: fontFamily, url: staticFile("fonts/inter-latin-wght-normal.woff2"), weight: "100 900" });

// The Nagwag's colours: night, the thinking violet and the amber of someone there.
export const night = "#07080f";
export const violet = "#6b4dff";
export const amber = "#ffb454";
export const paper = "#f4f2ff";
