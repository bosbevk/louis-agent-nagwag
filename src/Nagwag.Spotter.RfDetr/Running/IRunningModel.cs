namespace Nagwag.Spotter.RfDetr.Running;

/// <summary>
/// The model, loaded on whatever it runs on. One thread at a time may run it, and it is let go only when no run is on.
/// </summary>
internal interface IRunningModel : IDisposable
{
    /// <summary>
    /// Runs the model on the input's numbers, red for every pixel, then green, then blue, and gives its two outputs.
    /// Their numbers are in two arrays the model keeps, so they hold only until the next run.
    /// </summary>
    (TensorValues Dets, TensorValues Labels) Run(float[] input);
}
