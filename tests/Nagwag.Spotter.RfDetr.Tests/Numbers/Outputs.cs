using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Numbers;

/// <summary>The model's two outputs as a test writes them: 300 rows, all finding nothing but those it sets.</summary>
internal sealed class Outputs
{
    private const int Rows = 300;
    private const int Classes = 91;

    public float[] Dets { get; } = new float[Rows * 4];

    /// <summary>A score of -20 is near nothing at all.</summary>
    public float[] Labels { get; } = [.. Enumerable.Repeat(-20f, Rows * Classes)];

    public TensorValues DetsValues => new([1, Rows, 4], Dets);

    public TensorValues LabelsValues => new([1, Rows, Classes], Labels);

    /// <summary>Puts a box in a row, as the model says one: its middle, its width and its height.</summary>
    public Outputs Box(int row, double middleX, double middleY, double width, double height)
    {
        Dets[row * 4] = (float)middleX;
        Dets[(row * 4) + 1] = (float)middleY;
        Dets[(row * 4) + 2] = (float)width;
        Dets[(row * 4) + 3] = (float)height;
        return this;
    }

    /// <summary>Gives a class of a row the number whose sigmoid is this score.</summary>
    public Outputs Score(int row, int number, double score)
    {
        Labels[(row * Classes) + number] = (float)Math.Log(score / (1 - score));
        return this;
    }
}
