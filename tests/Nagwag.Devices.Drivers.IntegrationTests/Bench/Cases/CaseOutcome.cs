using System.Runtime.ExceptionServices;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using NUnit.Framework.Interfaces;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// Everything that was found out about a bench case on its way, which is one outcome at its end. A failure is never
/// taken back, whatever else is found out after it.
/// </summary>
internal sealed class CaseOutcome
{
    private readonly List<Exception> _failures = [];
    private readonly List<string> _doubts = [];
    private Exception? _ownWord;

    /// <summary>How long the check took, or none when it never began.</summary>
    public MeasurementRow? CheckTime { get; set; }

    /// <summary>What each failed assert of this test said, also one whose failure was caught.</summary>
    private static IEnumerable<string?> FailedAsserts =>
        TestContext.CurrentContext.Result.Assertions
            .Where(assertion => assertion.Status is AssertionStatus.Failed or AssertionStatus.Error)
            .Select(assertion => assertion.Message);

    /// <summary>What the case itself ended with and each doubt about it, once each.</summary>
    private IEnumerable<string> SaidAndDoubted =>
        _doubts.Prepend(_ownWord?.Message ?? "").Where(said => said.Length > 0).Distinct();

    /// <summary>Keeps what the case itself ended with, its check's own failure or a word of NUnit's.</summary>
    public void EndWith(Exception ownWord) => _ownWord = ownWord;

    /// <summary>Fails the case for this, and nothing takes that back.</summary>
    public void Fail(string what, Exception? cause) => _failures.Add(new InvalidOperationException(what, cause));

    /// <summary>Keeps the case from passing, though it may still fail.</summary>
    public void Doubt(string because) => _doubts.Add(because);

    /// <summary>Throws what gives the test this outcome. A case with nothing against it only comes back.</summary>
    public void Settle()
    {
        // NUnit goes by what is thrown last, so a failure it only recorded has to be thrown as well.
        if (!IsFailure(_ownWord) && FailedAsserts.ToArray() is { Length: > 0 } failed)
            _ownWord = new AssertionException(string.Join("; ", failed), _ownWord);

        bool hasFailed = _failures.Count > 0 || IsFailure(_ownWord);
        if (!hasFailed && _doubts.Count > 0)
            throw new InconclusiveException(string.Join("; ", SaidAndDoubted), _ownWord);

        Exception[] all = _ownWord is null ? [.. _failures] : [_ownWord, .. _failures];
        if (all.Length > 1) throw new AggregateException("more than one thing went wrong", all);
        if (all.Length == 1) ExceptionDispatchInfo.Throw(all[0]);
    }

    /// <summary>Whether NUnit would fail a test for this. Its own words for other outcomes are thrown too.</summary>
    private static bool IsFailure(Exception? ending) =>
        ending is not (null or ResultStateException { ResultState.Status: not TestStatus.Failed });
}
