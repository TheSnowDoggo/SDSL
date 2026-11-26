using System.Diagnostics;

namespace SDSL.Native;

public class NativeStopwatch
    : VariantObject
{
    private readonly Stopwatch _sw;

    public NativeStopwatch()
    {
        _sw = new Stopwatch();
    }
    
    public NativeStopwatch(Stopwatch sw)
    {
        _sw = sw;
    }

    public static NativeClass Class { get; } = NativeClass.InheritObject("Stopwatch");

    public override VariantClass ObjectClass => Class;

    [PropertyExport]
    public Variant elapsed => _sw.Elapsed;
    
    [ConstructorExport]
    public static Variant _new()
    {
        return new NativeStopwatch();
    }

    [FunctionExport]
    public static Variant start_new()
    {
        return new NativeStopwatch(Stopwatch.StartNew());
    }

    [FunctionExport]
    public void start() => _sw.Start();

    [FunctionExport]
    public void stop() =>  _sw.Stop();

    [FunctionExport]
    public void restart() => _sw.Restart();

    [FunctionExport]
    public void reset() => _sw.Reset();
}