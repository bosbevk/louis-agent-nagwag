using Nagwag.Packs.Watch.Photos.Showing.Pages;

namespace Nagwag.Packs.Watch.Photos.Showing.Marked;

/// <summary>
/// Opens a photo on the person's screen, with its marks when it has any. One that opened before its marks were known
/// is followed by the copy with them, once, as long as it is the last photo the person opened.
/// </summary>
/// <param name="screen">Where the person sees it.</param>
/// <param name="draw">What draws the marks on a copy, which a test may break or slow down.</param>
public sealed class PhotoOpener(IPhotoScreen screen, Func<OfferedPhoto, byte[]>? draw = null)
{
    private readonly Func<OfferedPhoto, byte[]> _draw = draw ?? PhotoMarker.Draw;

    /// <summary>The longest the person waits for the marks. After that the photo opens without them.</summary>
    private static readonly TimeSpan LongestDrawing = TimeSpan.FromSeconds(2);

    private readonly Lock _gate = new();
    private Task<byte[]>? _drawing;

    /// <summary>The photo the person opened last; none until they opened one.</summary>
    private Opening? _last;

    /// <summary>The newest photo of the chat, which every one that opens here is noted in.</summary>
    public NewestPhoto Newest { get; } = new();

    /// <summary>What the photo the person opened last is found by; none until they opened one.</summary>
    public Guid? LastId => Volatile.Read(ref _last)?.Id;

    /// <summary>Whether several photos opened last, together, so none of them is "the last one".</summary>
    internal bool HasSeveralOpen => Volatile.Read(ref _last) is { IsOfSeveral: true };

    /// <summary>The last opening and its original when the person's own still may be read again.</summary>
    internal (Guid? Id, EyePhoto? Original) LastOpened()
    {
        var opening = Volatile.Read(ref _last);
        return (opening?.Id, opening?.Original);
    }

    /// <summary>
    /// Opens this one, and says when it can't be. It opens with its marks when it has any, and whatever goes wrong
    /// with those, the photo opens without them.
    /// </summary>
    /// <param name="id">What the photo is found by.</param>
    /// <param name="findNow">
    /// Gives it as it is now. It is asked only once this opening is known here, so marks that come at the same moment
    /// are either on it already or find that it opened without them.
    /// </param>
    /// <param name="cancellationToken">A person's stop.</param>
    public Task<OpenedPhoto> OpenAsync(Guid id, Func<OfferedPhoto> findNow, CancellationToken cancellationToken) =>
        OpenAsync(id, findNow, cancellationToken, keepForQuestion: false);

    /// <summary>Also keeps the original of a successfully opened photo until the next opening.</summary>
    /// <param name="id">What the photo is found by.</param>
    /// <param name="findNow">Gives it as it is now.</param>
    /// <param name="cancellationToken">A person's stop.</param>
    /// <param name="keepForQuestion">Whether the person may ask about it next.</param>
    /// <param name="isOfThisChat">
    /// Whether the Eye took it in this chat. One of an earlier day is never the newest there is.
    /// </param>
    internal async Task<OpenedPhoto> OpenAsync(Guid id, Func<OfferedPhoto> findNow, CancellationToken cancellationToken,
        bool keepForQuestion, bool isOfThisChat = true)
    {
        var opening = new Opening(id);
        // Nothing opens over the photo they ask for now.
        Interlocked.Exchange(ref _last, opening)?.Pass();
        var isBare = false;
        try
        {
            var photo = findNow();
            if (isOfThisChat) Newest.Note(photo);
            var marked = await TryShowMarkedAsync(photo, cancellationToken);
            var whyNot = marked ? null : await screen.ShowAsync(photo.Photo, cancellationToken);
            if (whyNot is not null) return new OpenedPhoto(ShownPhoto.NotShown, WhyNot: whyNot);

            isBare = !marked;
            if (keepForQuestion && !cancellationToken.IsCancellationRequested) opening.Original = photo.Photo;
            return photo.TellShown(isMarked: marked);
        }
        finally
        {
            opening.End(isBare);
        }
    }

    /// <summary>
    /// Opens these together, each with its marks where it has any, or says no. Then the photo before them is still the
    /// last.
    /// </summary>
    /// <param name="photos">The photos, each with what stands above it.</param>
    /// <param name="stop">A person's stop.</param>
    internal async Task<bool> TryOpenSeveralAsync(IReadOnlyList<(OfferedPhoto Photo, string Title)> photos,
        CancellationToken stop)
    {
        // No marks follow over the photos they ask for now.
        Volatile.Read(ref _last)?.Pass();
        List<PagePhoto> page = [];
        foreach (var (photo, title) in photos)
        {
            var plain = new PagePhoto(photo.Photo, title);
            page.Add(await TryDrawAsync(photo with { IsOnPage = true }, stop) is { } marked
                ? plain with { Marked = marked } : plain);
        }

        if (!await screen.TryShowSeveralAsync(page, stop)) return false;

        var opening = new Opening(Guid.NewGuid()) { IsOfSeveral = true };
        opening.End(isBare: false);
        Interlocked.Exchange(ref _last, opening)?.Pass();
        return true;
    }

    /// <summary>
    /// Opens the copy with these marks, when this photo is the last one the person opened and it opened without them.
    /// It says how the copy opened. When none did, it says what has no mark, and nothing when the person was told of
    /// nobody and nothing.
    /// </summary>
    public async Task<OpenedPhoto?> FollowAsync(OfferedPhoto marked, CancellationToken stop)
    {
        if (marked.Marks is { } marks) Newest.Mark(marked.Photo, marks);
        if (Volatile.Read(ref _last) is not { } opening || opening.Id != marked.Id) return null;
        if (!await opening.IsBare.WaitAsync(stop) || !opening.TryTakeFollowing()) return null;

        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, opening.Passed);
        try
        {
            either.Token.ThrowIfCancellationRequested();
            var opened = marked.TellShown(await TryShowMarkedAsync(marked, either.Token));
            // With nobody counted and no box there is nothing to follow, and nothing new to say.
            return opened is { IsMarked: false, How: ShownPhoto.Shown or ShownPhoto.WithNoBox } ? null : opened;
        }
        catch (Exception) when (either.IsCancellationRequested)
        {
            // Quiet, the end of the chat or another photo came first.
            return null;
        }
    }

    /// <summary>Starts a drawing; none while one that took too long still runs, so they never pile up.</summary>
    private Task<byte[]>? TryDraw(OfferedPhoto photo)
    {
        lock (_gate)
        {
            if (_drawing is { IsCompleted: false }) return null;
            return _drawing = Task.Run(() => _draw(photo));
        }
    }

    /// <summary>The copy with the marks; none when there is nothing to mark, or it fails or takes too long.</summary>
    private async Task<byte[]?> TryDrawAsync(OfferedPhoto photo, CancellationToken stop)
    {
        if (photo.Marks is not { All.Count: > 0 } || TryDraw(photo) is not { } drawing) return null;

        try
        {
            return await drawing.WaitAsync(LongestDrawing, stop);
        }
        catch (Exception) when (!stop.IsCancellationRequested)
        {
            // Whatever went wrong, the photo itself is still there to open.
            return null;
        }
    }

    /// <summary>Opens a copy with the marks, and says no when there is nothing to mark or it can't be.</summary>
    private async Task<bool> TryShowMarkedAsync(OfferedPhoto photo, CancellationToken stop)
    {
        if (await TryDrawAsync(photo, stop) is not { } marked) return false;

        try
        {
            stop.ThrowIfCancellationRequested();
            return await screen.TryShowMarkedAsync(photo.Photo, marked, stop);
        }
        catch (Exception) when (!stop.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>One time the person opened a photo.</summary>
    /// <param name="id">What that photo is found by.</param>
    private sealed class Opening(Guid id)
    {
        private readonly CancellationTokenSource _passed = new();
        private readonly TaskCompletionSource<bool> _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile EyePhoto? _original;
        private int _isFollowed;

        /// <summary>What that photo is found by.</summary>
        public Guid Id => id;

        /// <summary>Whether it was of several photos together.</summary>
        public bool IsOfSeveral { get; init; }

        /// <summary>The original, held only by this opening and never taken from its marked copy.</summary>
        public EyePhoto? Original
        {
            get => _original;
            set => _original = value;
        }

        /// <summary>Done once it came to its end, with whether the photo opened without marks.</summary>
        public Task<bool> IsBare => _ended.Task;

        /// <summary>Cancelled once the person opens another.</summary>
        public CancellationToken Passed => _passed.Token;

        /// <summary>It came to its end.</summary>
        public void End(bool isBare) => _ended.TrySetResult(isBare);

        /// <summary>The person opens another photo.</summary>
        public void Pass() => _passed.Cancel();

        /// <summary>Whether its marks may still follow, which they do once.</summary>
        public bool TryTakeFollowing() => Interlocked.Exchange(ref _isFollowed, 1) == 0;
    }
}
