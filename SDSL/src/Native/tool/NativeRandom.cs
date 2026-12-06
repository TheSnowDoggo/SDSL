namespace SDSL.Native;

public class NativeRandom
    : VariantObject
{
    private readonly Random _random;
    
    public NativeRandom(Random random)
    {
        _random = random;
    }

    public static NativeClass Class { get; } = NativeClass.CreateCustom("Random", ObjectClass.Class);
    
    [PropertyExport]
    public static Variant Shared { get; } = new NativeRandom(Random.Shared);

    public override VariantClass TypeClass => Class;

    [ConstructorExport("Number", MinArgs = 0)]
    public static Variant _new(Variant[] args) => args.Length switch
    {
        0 => new NativeRandom(new Random()),
        1 => new NativeRandom(new Random((int)args[0].AsDouble())),
        _ => throw new ArgumentException($"Expected 0 or 1 args, got {args.Length}.")
    };

    [FunctionExport("Number", "Number", MinArgs = 0)]
    public Variant nexti(Variant[] args) => args.Length switch
    {
        0 => _random.Next(),
        1 => _random.Next((int)args[0]),
        2 => _random.Next((int)args[0], (int)args[1]),
        _ => throw new ArgumentException($"Expected 0, 1 or 2 args, got {args.Length}.")
    };
    
    [FunctionExport("Number", "Number", MinArgs = 0)]
    public Variant nextf(Variant[] args) => args.Length switch
    {
        0 => _random.NextDouble(),
        1 => _random.NextDouble() * (double)args[0],
        2 => double.Lerp((double)args[0], (double)args[1], _random.NextDouble()),
        _ => throw new ArgumentException($"Expected 0, 1 or 2 args, got {args.Length}.")
    };
}