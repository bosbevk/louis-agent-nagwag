// One screw as it should be: what holds it, what it clamps, and the frame its place is given in.
using System.Numerics;
namespace PipeCheck;

/// <summary>What a screw turns into.</summary>
enum Hold { OwnThread, Insert, Nut }

/// <summary>A piece, and where it stands in the screw's own frame.</summary>
readonly record struct Placed(string Piece, Matrix4x4 At)
{
    public static implicit operator Placed(string piece) => new(piece, Matrix4x4.Identity);
}

/// <summary>One screw. Seat is the underside of its head, Along the way it goes in, Shut how much a clamp closes, Through the parts its shank must pass clear.</summary>
sealed record Screw(string Name, Vector3 Seat, Vector3 Along, float Length, float Size, Hold Hold, Placed Holder, Placed[] Clamped, Placed[] Through, float Shut = 0);
