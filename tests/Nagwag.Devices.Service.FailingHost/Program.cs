using Nagwag.Devices.Service.FailingHost;
using Nagwag.Devices.Service.Hosting;

// Built and run as the service's own program does, on the part the test asked to fail.
await DeviceRun.RunToItsEndAsync(() => FailingComposition.Compose(args).Build());
