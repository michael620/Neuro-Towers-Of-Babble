using System;
using System.Collections.Generic;

namespace NeuroTowersOfBabble.Core.Model;

/// <summary>A grid cell; a building's anchor is the lower-left cell of its 2×2 footprint.</summary>
public readonly record struct Cell(int X, int Y);

public record PlacedBuilding(string Id, string Word, string Kind, Cell Anchor, string Sector);

public record PlacementCandidate(string Id, Cell Anchor, string Label);

public record PlacementOption(string Id, Cell Anchor, string Label);

/// <summary>A run of buildings in a row or column. A null member id is a one-slot gap, shown as '_' in <see cref="Letters"/>.</summary>
public record BuildLine(bool Vertical, IReadOnlyList<string?> MemberIds, string Letters);

/// <summary>Inclusive range of valid building anchors on the map.</summary>
public record GridBounds(int MinX, int MinY, int MaxX, int MaxY);

public record GridContext(char HeldLetter, GridBounds Bounds, Func<string, bool> IsMetaWord, bool Mirrored, Func<Cell, string> SectorOf);

public record SlotNote(string SlotId, string Text);

public record GroupGrid(string Id, string Header, IReadOnlyList<string> Lines, string Key, IReadOnlyList<SlotNote> Notes, IReadOnlyList<PlacementOption> Slots);

/// <summary>Grid slots of every group first, then beside-node candidates, then sector candidates on anchors not already offered.</summary>
public record PlacementPlan(IReadOnlyList<GroupGrid> Groups, IReadOnlyList<PlacementOption> Options);
