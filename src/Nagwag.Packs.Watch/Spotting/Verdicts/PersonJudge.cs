namespace Nagwag.Packs.Watch.Spotting.Verdicts;

/// <summary>
/// Weighs what the spotter found against what a model says. Only a model that sees nobody makes it nobody, also when
/// the spotter didn't look, and a person the spotter found makes that a maybe.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0051-flat-conditionals-and-named-endpoints.md">the framework's ADR 0051: flat conditionals and named endpoints</seealso>
public static class PersonJudge
{
    /// <summary>The verdict; none when neither of them can say anything.</summary>
    public static PersonVerdict? Judge(SpotterSaid spotter, ModelSaid model) => (model, spotter) switch
    {
        (ModelSaid.Mismatch, _) => PersonVerdict.Maybe,
        (ModelSaid.Person, SpotterSaid.Person or SpotterSaid.NotLooked) => PersonVerdict.Person,
        (ModelSaid.Person, _) => PersonVerdict.Maybe,
        (_, SpotterSaid.Person or SpotterSaid.PersonOrAnimal) => PersonVerdict.Maybe,
        (ModelSaid.Nobody, _) => PersonVerdict.Nobody,
        _ => null
    };

    /// <summary>The same once the finds came after all. They can raise a verdict and never lower one.</summary>
    public static PersonVerdict? JudgeLate(PersonVerdict? before, SpotterSaid spotter, ModelSaid model) =>
        Judge(spotter, model) is { } after && (before is null || after > before) ? after : before;
}
