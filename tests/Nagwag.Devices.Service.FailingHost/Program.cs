using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.FailingHost;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

// The device service's own program, line for line, but for the board's flow, which fails.
var camera = new PretendCamera();
var presence = new PretendPresenceSensor();
var thermal = new PretendThermalSensor();
var speaker = new PretendSpeaker();
var flow = new FailingEventFlow();
await using var service = DeviceServiceBuilder.Create(DeviceProfile.Camera, args)
    .WithCamera(camera)
    .WithPresenceSensor(presence)
    .WithThermalSensor(thermal)
    .WithSpeaker(speaker)
    .WithEventFlow(flow)
    .Build();
await service.RunAsync();
