namespace Nagwag.Packs.Watch.Messages.EventTool.Holes;

/// <summary>Which page of an event this is, and that page inside its frame.</summary>
public sealed record WhatWasReadHoles(int Page, int Pages, string Framed);
