using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Onnx;

/// <summary>What the graphics card's engine asks of Microsoft's runtime, so that it is tested without a card.</summary>
internal interface ICardCalls
{
    /// <summary>Switches off what the runtime can be told not to send of its use.</summary>
    void StopUsageData();

    /// <summary>Loads the model from its bytes onto the computer's graphics card of this number, from 0.</summary>
    IRunningModel Open(byte[] bytes, int card);
}
