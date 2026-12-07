using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

var camera = new PretendCamera();
var presence = new PretendPresenceSensor();
var thermal = new PretendThermalSensor();
var speaker = new PretendSpeaker();
var flow = new PretendEventFlow();
await using var service = DeviceServiceBuilder.Create(DeviceProfile.Camera, args)
    .WithCamera(camera)
    .WithPresenceSensor(presence)
    .WithThermalSensor(thermal)
    .WithSpeaker(speaker)
    .WithEventFlow(flow)
    .Build();
await service.RunAsync();
