using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;
using static TorchSharp.torch.nn;

namespace AITicTacToe.AiEngine;

/// <summary>
/// The convolutional Q-network. Input: encoded boards, shape [N, <see cref="BoardEncoder.Planes"/>, 8, 8] (see
/// <see cref="BoardEncoder"/>). Output: shape [N, 64], the estimated value of playing each cell for the player to move,
/// from -1 (a sure loss) to +1 (a sure win). Values of occupied cells are meaningless and must be ignored.
/// <para>
/// The architecture is fixed, so any saved model can be loaded into a new instance: a stack of 3×3 convolutions (each
/// keeps the 8×8 size) finds lines and threats anywhere on the board, and a fully connected head turns those features
/// into one value per cell.
/// </para>
/// </summary>
public sealed class QNetwork : Module<Tensor, Tensor>
{
    private const int Channels = 32;
    private const int ConvolutionLayers = 5;
    private const int HeadChannels = 4;

    private readonly Sequential _layers;

    public QNetwork() : base(nameof(QNetwork))
    {
        var modules = new List<(string, Module<Tensor, Tensor>)>();
        for (var i = 0; i < ConvolutionLayers; i++)
        {
            modules.Add(($"conv{i}", Conv2d(i == 0 ? BoardEncoder.Planes : Channels, Channels, 3, padding: 1)));
            modules.Add(($"relu{i}", ReLU()));
        }

        modules.Add(("head_conv", Conv2d(Channels, HeadChannels, 1)));
        modules.Add(("head_relu", ReLU()));
        modules.Add(("flatten", Flatten()));
        modules.Add(("head_linear", Linear(HeadChannels * BoardEncoder.CellCount, BoardEncoder.CellCount)));
        modules.Add(("tanh", Tanh()));

        _layers = Sequential(modules);
        RegisterComponents();
    }

    public override Tensor forward(Tensor input) => _layers.forward(input);

    /// <summary>
    /// Picks the empty cell with the highest Q-value on a relative board (see <see cref="BoardEncoder"/>); occupied
    /// cells are never chosen. Returns <c>null</c> when the board is full.
    /// </summary>
    public int? SelectBestAction(ReadOnlySpan<sbyte> relativeBoard)
    {
        var qValues = PredictQValues(relativeBoard);

        int? best = null;
        for (var action = 0; action < qValues.Length; action++)
        {
            if (relativeBoard[action] == 0 && (best is null || qValues[action] > qValues[best.Value]))
                best = action;
        }

        return best;
    }

    /// <summary>The Q-values of all cells of one relative board, without tracking gradients.</summary>
    public float[] PredictQValues(ReadOnlySpan<sbyte> relativeBoard)
    {
        var input = new float[BoardEncoder.InputLength];
        BoardEncoder.Encode(relativeBoard, input);

        using var scope = NewDisposeScope();
        using var noGrad = no_grad();
        var output = forward(tensor(input, [1, BoardEncoder.Planes, Domain.GameRules.BoardSize, Domain.GameRules.BoardSize]));
        return output.data<float>().ToArray();
    }

    /// <summary>
    /// Saves the weights in TorchSharp's format. The file is written next to its destination first and then moved,
    /// so a reader never sees half a model.
    /// </summary>
    public void Save(string path)
    {
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        var temporaryPath = fullPath + ".tmp";
        save(temporaryPath);
        File.Move(temporaryPath, fullPath, overwrite: true);
    }

    /// <summary>Loads a model saved by <see cref="Save"/>.</summary>
    /// <exception cref="FileNotFoundException">There is no file at <paramref name="path"/>.</exception>
    /// <exception cref="InvalidDataException">The file is not a model of this network.</exception>
    public static QNetwork Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("The model file does not exist.", path);

        var network = new QNetwork();
        try
        {
            network.load(path);
            return network;
        }
        catch (Exception ex)
        {
            network.Dispose();
            throw new InvalidDataException($"'{path}' is not a model of {nameof(QNetwork)}.", ex);
        }
    }
}
