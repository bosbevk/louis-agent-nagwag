using System.Collections.Concurrent;
using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Approvals;

/// <summary>
/// Whose name a turn runs under, which is what the rule for a yes goes by: the chat's own turns have the chat's, and
/// nothing that runs beside the chat takes it along.
/// </summary>
public sealed class ChatsTurnsTests
{
    /// <summary>
    /// The program runs its chat under the chat's own name, and has none again once the chat has ended.
    /// </summary>
    [Test]
    public void TheProgramsChat_RunsUnderItsOwnName()
    {
        var opening = ChatLook.Of(HealthRead.Unread(new TimeoutException()));
        using var host = new HostThatStops();

        Assert.ThrowsAsync<HostStoppedException>(() => BenchComposition.RunChatAsync(host, [], "", opening));

        Assert.Multiple(() =>
        {
            Assert.That(host.RanAs, Is.EqualTo(TurnIdentity.Of(new BenchIdentity())));
            Assert.That(TurnIdentity.Current, Is.Null);
        });
    }

    /// <summary>
    /// What starts beside the chat, while the chat waits for a line, has nobody's name. So an agent started there that
    /// forgets to say who it is gets no tool, and never the chat's.
    /// </summary>
    [Test]
    public async Task WhatRunsBesideTheChat_HasNobodysName()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"));
        var limits = ChatLimits.ReadFrom(builder.Configuration);
        using var photos = PhotoFolder.Open(null, leavesItsPhotos: false, TimeProvider.System);
        var pack = BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(), () => TextWriter.Null,
            picturesGoToTheAi: false, limits);
        var ranAs = new ConcurrentQueue<TurnIdentity?>();

        using (BenchComposition.SpeakAsTheChat())
        {
            await using var listening = new ChatListening(pack, HealthRead.Unread(new TimeoutException()),
                opensPhotos: false, limits, NoticingSensors.None, Show, []);
            listening.Start();
            // It answers from the loop it started, and is waited for until the answer stands.
            listening.Quiet();
            Assert.That(TurnIdentity.Current?.Name, Is.EqualTo(BenchIdentity.IdentityName));
        }

        Assert.That(ranAs, Is.Not.Empty.And.All.Null);
        return;

        Func<string, bool>? Show(string text)
        {
            ranAs.Enqueue(TurnIdentity.Current);
            return null;
        }
    }

    /// <summary>A host that keeps whose name it was first asked under, and stops the start there.</summary>
    private sealed class HostThatStops : IHost
    {
        /// <summary>Whose name that was.</summary>
        public TurnIdentity? RanAs { get; private set; }

        /// <inheritdoc />
        public IServiceProvider Services
        {
            get
            {
                RanAs = TurnIdentity.Current;
                throw new HostStoppedException();
            }
        }

        /// <inheritdoc />
        public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    /// <summary>What that host stops with.</summary>
    private sealed class HostStoppedException : Exception;
}
