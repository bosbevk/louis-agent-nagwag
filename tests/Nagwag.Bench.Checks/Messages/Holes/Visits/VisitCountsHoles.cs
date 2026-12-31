namespace Nagwag.Bench.Checks.Messages.Holes.Visits;

/// <summary>What a folder's photos came to, with the numbers of those that went wrong.</summary>
public sealed record VisitCountsHoles(string Way, int Played, int Asked, int Sure, int Maybe, int Nobody,
    int CannotTell, string SureWrong, string MaybeWrong, string ToldWrong, string ManagerWrong, string Missed,
    string AnswerMedian, string AnswerLongest, string DoneMedian, string DoneLongest);
