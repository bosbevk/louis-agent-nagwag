# 0019. One package list, its sources mapped

**Status:** Accepted · **Date:** 2026-12-14 · **Recorded:** 2026-12-14 (Louis, on NCL3.2.1's plan: "Central package management", "Map the sources", then "Record 0019, decided with the plan"); 2026-12-22 (Louis, by card, on N7.5.2: "Add the sentence", about the SDK's runtime packs, and, the same day, "Name both packs", the runtime packs and the apphost pack)

![0019 at a glance: every package Nagwag uses is one line of Directory.Packages.props, and each comes from one named feed](diagrams/0019-one-package-list-its-sources-mapped.svg)

## Context

The rule that no package goes into Nagwag without Louis's yes was held only by a review that read the diff. The 13
packages Nagwag uses were pinned, each with its own version, in 11 project files, so any project could add one, or
move one to another version, in a line a reviewer had to notice.

Nagwag restores from two feeds: nuget.org, and the framework's own feed on GitHub Packages, which `nuget.config`
names `nuget` and `framework`. With two feeds and no mapping, a restore may take a package of a given name from
either. Nothing named `LouisAgent` is on nuget.org, so anyone could publish a package by that name there. That is the
dependency-confusion attack Microsoft's supply-chain advice names, and NuGet warns of it as NU1507 when a restore has
more than one source and no mapping.

The framework keeps no such list, because it publishes packages, while Nagwag only consumes them, from both feeds.

## Decision

- **Every package a project of Nagwag's names, at its version, is one line of `Directory.Packages.props`** at the
  root, with central package management on and version overrides off. A project names a package without a version.
  NuGet's restore then refuses a package that isn't on the list (NU1010), a version set in a project (NU1008) and a
  version override. The packages those bring in with them are not lines of the list: they come with the package that
  needs them, and from a feed the mapping allows.
- **A new line is a new package, and waits for Louis's yes.** A new line restores cleanly, so the build can't see his
  yes: a review that sees the list gain a line looks for it in the plan.
- **Each package comes from one feed.** `nuget.config`'s `packageSourceMapping`, cleared first, sends `LouisAgent.*`
  only to the framework's feed and every other package only to nuget.org. A new feed comes with its mapping.
- **It binds every project and every part that adds a package.** `PackagesTests`, in `tests/Nagwag.Rules.Tests`,
  holds the ways around the list that a file in the repository could open.

## What it costs

A version changes in the list, never in a project, and a package that needs another feed changes `nuget.config` too.
When the framework moves to nuget.org at its first stable 1.0 (the framework's ADR 0130), the mapping changes with
it.

The packs the .NET SDK downloads itself to build or publish for a runtime identifier, such as the Pi's, its runtime
packs and its apphost pack, are no line of the list and need no yes of their own: they come at the SDK's own version,
only from nuget.org, through the source mapping already there.

The mapping guards only a package being downloaded. A package already in a machine's global packages folder is used
without looking at any feed, so the mappings are ignored for it, as Microsoft's page says. CI starts with an empty
folder and caches nothing, so it is guarded on every run; a developer's machine, whose folder is shared with other
clones, is guarded only for a package it hasn't cached yet. What stays outside the repository is also outside the
test: the command line, environment variables and settings above the repository.

The test also runs after the restore. On CI, a change to `nuget.config` or a build file reaches the restore, with the
run's token, before `PackagesTests` can refuse it. That token only reads the repository's contents and its packages,
and it expires when the job ends. Who can run code on CI at all is decided by GitHub's settings, outside the
repository. One check does run before the restore: CI's *No tracked build output* step fails when git tracks any
file under a folder named `bin` or `obj`, since MSBuild imports build files from `obj` and the test's walk skips both
folders as build output.

## Links

- [Decision record 0015](0015-the-framework-only-as-released-packages.md), the framework only as released packages
- [The framework's ADR 0030](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md),
  use what exists, here NuGet's own list and mapping
- [The framework's ADR 0130](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0130-the-framework-is-published-as-packages-one-tag-each.md),
  the framework ships as packages, one tag each
- Microsoft Learn, [Central Package Management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management),
  [Package Source Mapping](https://learn.microsoft.com/en-us/nuget/consume-packages/package-source-mapping) and
  [Best practices for a secure software supply chain](https://learn.microsoft.com/en-us/nuget/concepts/security-best-practices)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
