using Nagwag.Devices.Service.FailingHost;
using Nagwag.Devices.Service.Hosting;

// The service's own composition, built and run as its program does, on a board's flow that fails.
await using var service = CameraComposition.Compose(args, new FailingEventFlow()).Build();
await service.RunAsync();
