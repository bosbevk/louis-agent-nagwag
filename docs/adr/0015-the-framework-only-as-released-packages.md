# 0015. The framework only as released packages

**Status:** Accepted · **Date:** 2026-12-06 · **Recorded:** 2026-12-06 (Louis, while reviewing N0.4's plan: "we must always ref framework packages, never source. If we need to fix somehting we fix it there and ref new package") · **Amended:** 2026-12-06, "no file is copied" narrowed to the framework's code, on the review of PR #20

![0015 at a glance: Nagwag takes the framework only as released packages, and a fault in the framework is fixed in louis-agent and released as a new version](diagrams/0015-the-framework-only-as-released-packages.svg)

## Context

Nagwag is built on the louis-agent framework, which lives in its own repository and publishes its parts as packages on its GitHub Packages feed, one tag for each package and version. The first time Nagwag needed framework code, for its own drawing tool, the drawing packages on the feed turned out to be far behind the framework's source: tagged `0.1.0` long before the card layout, the picture builder, the theme's colours and the target framework changed. Taking the newer code by copying its files, or by a project reference into a second clone, would have been quicker that day. It would also have let Nagwag's copy and the framework drift apart with nothing to show it, and let a fix made in Nagwag never reach the framework.

## Decision

- **Nagwag references the framework only through its released packages.** No source code of the framework's, its C#, its project files or its build files, is copied into this repository, and no project in it references a framework project by its path. The skills and docs Nagwag adapts from the framework's are its own writing, and aren't code.
- **A fault or a gap in the framework is fixed in louis-agent.** It is fixed there, on that repository's own way of working, released as a new version by a new tag, and that version is then referenced here. A tag that is already published is never moved.
- **Every framework package Nagwag uses is named at a version that is on the feed**, so a clean clone restores what the last review saw.

## What it costs

A fix to the framework waits for its own pull request, a tag and a publish run before Nagwag can use it, so a small change crosses two repositories. Packages that depend on each other are tagged and pushed together, which the publish workflow's batch check asks for anyway.

Each developer and each cloud thread needs read access to the feed, through a token of their own that is never in the repository.

## Links

- [The framework's ADR 0074](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0074-the-folders-say-what-ships.md), the folders say what ships
- [The framework's ADR 0130](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0130-the-framework-is-published-as-packages-one-tag-each.md), the framework ships as packages, one tag each
- [N0.4's write-up](../learning/N0.4-ship-and-write.md), where it first applied

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
