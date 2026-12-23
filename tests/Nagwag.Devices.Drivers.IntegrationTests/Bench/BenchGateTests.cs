namespace Nagwag.Devices.Drivers.IntegrationTests.Bench;

/// <summary>
/// A bench case reaches its real part only through an open gate. Anywhere else it is Ignored, with the reason, before
/// anything of the part is built.
/// </summary>
[Category("Integration")]
public sealed class BenchGateTests
{
    /// <summary>The variable that says a person started a bench run.</summary>
    private const string RunVariable = "NAGWAG_BENCH_RUN";

    /// <summary>The variable that holds the bench board's mark.</summary>
    private const string MarkVariable = "Composition__BenchBoard";

    /// <summary>The one mark the pretend board says yes to.</summary>
    private const string MadeUpMark = "not-a-board";

    /// <summary>A mark the pretend board says no to.</summary>
    private const string AnotherMark = "some-other-board";

    /// <summary>A part that isn't on the gate's list, as a new one is until a record lets it in.</summary>
    private const BenchPart UnlistedPart = (BenchPart)99;

    private readonly Dictionary<string, string?> _environment = [];
    private int _rigsBuilt;

    /// <summary>A bench run's environment, its word and its mark both right, and no rig built yet.</summary>
    [SetUp]
    public void SetTheEnvironmentRight()
    {
        _environment.Clear();
        _environment[RunVariable] = "eye";
        _environment[MarkVariable] = MadeUpMark;
        _rigsBuilt = 0;
    }

    /// <summary>With the word and the mark both right, a case of each listed part runs.</summary>
    [TestCase(BenchPart.Camera)]
    [TestCase(BenchPart.Presence)]
    public void TheRightWordAndMark_OpenTheGate_ForAListedPart(BenchPart part)
    {
        AssertACaseRuns(GateOverAPretendBoard(), part);

        Assert.That(_rigsBuilt, Is.EqualTo(1));
    }

    /// <summary>Without exactly the run's word the gate is shut, and the reason names its variable alone.</summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("Eye")]
    [TestCase("eye ")]
    public void AnyOtherWord_KeepsTheGateShut(string? word)
    {
        _environment[RunVariable] = word;

        string reason = ReasonACaseIsIgnored(GateOverAPretendBoard(), BenchPart.Camera);

        Assert.Multiple(() =>
        {
            Assert.That(reason, Does.Contain(RunVariable));
            Assert.That(reason, Does.Not.Contain(MarkVariable));
            Assert.That(reason, Does.Not.Contain(MadeUpMark));
        });
    }

    /// <summary>
    /// With a mark the board says no to the gate is shut, and the reason names the mark's variable and never the mark.
    /// </summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase(AnotherMark)]
    public void AMarkTheBoardSaysNoTo_KeepsTheGateShut(string? mark)
    {
        _environment[MarkVariable] = mark;

        string reason = ReasonACaseIsIgnored(GateOverAPretendBoard(), BenchPart.Camera);

        Assert.Multiple(() =>
        {
            Assert.That(reason, Does.Contain(MarkVariable));
            Assert.That(reason, Does.Not.Contain(RunVariable));
            Assert.That(reason, Does.Not.Contain(AnotherMark));
        });
    }

    /// <summary>With both wrong the reason names both, so a person mends them in one go.</summary>
    [Test]
    public void WithBothWrong_TheReasonNamesBoth()
    {
        _environment.Clear();

        string reason = ReasonACaseIsIgnored(GateOverAPretendBoard(), BenchPart.Camera);

        Assert.That(reason, Does.Contain(RunVariable).And.Contain(MarkVariable));
    }

    /// <summary>The right mark under any other name is no mark.</summary>
    [TestCase("Composition:BenchBoard")]
    [TestCase("COMPOSITION__BENCHBOARD")]
    [TestCase("NAGWAG_BENCH_BOARD")]
    public void TheMarkUnderAnotherName_IsNotRead(string name)
    {
        _environment.Remove(MarkVariable);
        _environment[name] = MadeUpMark;

        string reason = ReasonACaseIsIgnored(GateOverAPretendBoard(), BenchPart.Camera);

        Assert.That(reason, Does.Contain(MarkVariable));
    }

    /// <summary>The gate asks again for each case, so a mark or a word that changed counts at once.</summary>
    [TestCase(MarkVariable, AnotherMark)]
    [TestCase(RunVariable, "Eye")]
    public void AfterAChange_TheGateGivesTheNewAnswer(string variable, string wrong)
    {
        var gate = GateOverAPretendBoard();
        string? right = _environment[variable];
        AssertACaseRuns(gate, BenchPart.Camera);

        _environment[variable] = wrong;
        ReasonACaseIsIgnored(gate, BenchPart.Camera);

        _environment[variable] = right;
        AssertACaseRuns(gate, BenchPart.Camera);

        Assert.That(_rigsBuilt, Is.EqualTo(2));
    }

    /// <summary>The gate the runner builds knows no board, so even the right word and a mark leave it shut.</summary>
    [Test]
    public void TheRunnersGate_IsShut_ForTheRightWordAndAMadeUpMark()
    {
        var gate = new BenchGate(ReadVariable);

        string reason = ReasonACaseIsIgnored(gate, BenchPart.Camera);

        Assert.Multiple(() =>
        {
            Assert.That(reason, Does.Contain(MarkVariable));
            Assert.That(reason, Does.Not.Contain(RunVariable));
            Assert.That(reason, Does.Not.Contain(MadeUpMark));
        });
    }

    /// <summary>On an open gate a part that isn't there fails its case, and is never passed over as Ignored.</summary>
    [Test]
    public void WithTheGateOpen_AMissingPart_FailsTheCase()
    {
        var gate = GateOverAPretendBoard();

        Assert.Throws<FileNotFoundException>(() =>
            RunACase(gate, BenchPart.Camera, () => throw new FileNotFoundException("no camera on this board")));
    }

    /// <summary>On an open gate a part no exception covers is Ignored, and nothing of it is built.</summary>
    [Test]
    public void WithTheGateOpen_APartNoExceptionCovers_IsNeverBuilt()
    {
        string reason = ReasonACaseIsIgnored(GateOverAPretendBoard(), UnlistedPart);

        Assert.That(reason, Is.EqualTo("no record 0004 exception covers it"));
    }

    /// <summary>
    /// A bench run takes the run's word and a yes from the board, asked again each time, and no part is named for it.
    /// </summary>
    [Test]
    public void IsBenchRun_IsTheRunHalfOfTheGate()
    {
        var gate = GateOverAPretendBoard();

        Assert.Multiple(() =>
        {
            Assert.That(gate.IsBenchRun, Is.True, "the word and the mark both right");
            Assert.That(IsBenchRunWith(RunVariable, null), Is.False, "no word");
            Assert.That(IsBenchRunWith(RunVariable, "Eye"), Is.False, "another word");
            Assert.That(IsBenchRunWith(MarkVariable, AnotherMark), Is.False, "a no from the board");
            Assert.That(gate.IsBenchRun, Is.True, "both right again");
        });

        bool IsBenchRunWith(string variable, string? wrong)
        {
            string? right = _environment[variable];
            _environment[variable] = wrong;
            bool isBenchRun = gate.IsBenchRun;
            _environment[variable] = right;

            return isBenchRun;
        }
    }

    /// <summary>A gate over this test's environment, and a pretend board that knows the one made-up mark.</summary>
    private BenchGate GateOverAPretendBoard() => new(ReadVariable, mark => mark == MadeUpMark);

    /// <summary>A variable of this test's environment, found by its exact name alone.</summary>
    private string? ReadVariable(string name) => _environment.GetValueOrDefault(name);

    /// <summary>Runs a case that must not be Ignored.</summary>
    // An Ignore that got out would leave this test skipped, and a gate that never opens would look fine.
    private void AssertACaseRuns(BenchGate gate, BenchPart part) =>
        Assert.That(() => RunACase(gate, part), Throws.Nothing);

    /// <summary>Runs a case that must be Ignored with no rig built for it, and gives its reason.</summary>
    private string ReasonACaseIsIgnored(BenchGate gate, BenchPart part)
    {
        int builtBefore = _rigsBuilt;

        var ignored = Assert.Throws<IgnoreException>(() => RunACase(gate, part));

        Assert.That(_rigsBuilt, Is.EqualTo(builtBefore), "a shut gate builds no rig");
        return ignored.Message;
    }

    /// <summary>A bench case as the gate sees it: Ignored with the reason when shut, else its rig is built.</summary>
    private void RunACase(BenchGate gate, BenchPart part, Action? buildTheRig = null)
    {
        if (!gate.IsOpenFor(part, out string shutBecause)) Assert.Ignore(shutBecause);

        buildTheRig?.Invoke();
        _rigsBuilt++;
    }
}
