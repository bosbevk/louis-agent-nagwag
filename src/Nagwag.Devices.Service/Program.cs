using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;

var camera = new PretendCamera();
await using var service = DeviceServiceBuilder.Create(args).WithCamera(camera).Build();
await service.RunAsync();
