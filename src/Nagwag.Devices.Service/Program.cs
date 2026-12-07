using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Hosting;

// The camera's service as its composition puts it together, on the board's flow, built and run with nothing added.
await using var service = CameraComposition.Compose(args, new PretendEventFlow()).Build();
await service.RunAsync();
