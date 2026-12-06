namespace SDSL.Native;

public static class MathClass
{
    public static NativeClass Class { get; } = NativeClass.CreateStatic("Math");
   
    [ConstantExport] public const double pi  = Math.PI;
    [ConstantExport] public const double e   = Math.E;
    [ConstantExport] public const double tau = Math.Tau;

    [FunctionExport("Number")]
    public static Variant floor(Variant[] args) => Math.Floor((double)args[0]);

    [FunctionExport("Number")]
    public static Variant ceil(Variant[] args) => Math.Ceiling((double)args[0]);

    [FunctionExport("Number")]
    public static Variant truncate(Variant[] args) => Math.Truncate((double)args[0]);

    [FunctionExport("Number", 2, MinArgs = 1)]
    public static Variant round(Variant[] args) => args.Length switch
    {
        1 => Math.Round((double)args[0]),
        2 => Math.Round((double)args[0], (int)args[1]),
        _ => throw new ArgumentException($"Expected 1 or 2 arguments, got {args.Length}."),
    };

    [FunctionExport("Number")]
    public static Variant abs(Variant[] args) => Math.Abs((double)args[0]);

    [FunctionExport("Number")]
    public static Variant sign(Variant[] args) => Math.Sign((double)args[0]);
    
    [FunctionExport("Number", 2)]
    public static Variant fmod(Variant[] args)
    {
        return _fmod((int)args[0], (int)args[1]);
        
        static double _fmod(int x, int y)
        {
            int rem = x % y;
            return rem >= 0 ? rem : rem + y;
        }
    }
    
    [FunctionExport("Number")]
    public static Variant factorial(Variant[] args)
    {
        return _factorial((int)args[0]);
        
        static double _factorial(int n)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(n);
            
            double product = 1;
            for (int i = 2; i <= n; i++)
                product *= i;
            
            return product;
        }
    }
    
    [FunctionExport("Number")]
    public static Variant sin(Variant[] args) => Math.Sin((double)args[0]);
    
    [FunctionExport("Number")]
    public static Variant cos(Variant[] args) => Math.Cos((double)args[0]);

    [FunctionExport("Number")]
    public static Variant tan(Variant[] args) => Math.Tan((double)args[0]);

    [FunctionExport("Number")]
    public static Variant asin(Variant[] args) => Math.Asin((double)args[0]);

    [FunctionExport("Number")]
    public static Variant acos(Variant[] args) => Math.Acos((double)args[0]);

    [FunctionExport("Number")]
    public static Variant atan(Variant[] args) => Math.Atan((double)args[0]);
    
    [FunctionExport("Number", 2)]
    public static Variant atan2(Variant[] args) => Math.Atan2((double)args[0], (double)args[1]);
    
    [FunctionExport("Number")]
    public static Variant sinh(Variant[] args) => Math.Sinh((double)args[0]);

    [FunctionExport("Number")]
    public static Variant cosh(Variant[] args) => Math.Cosh((double)args[0]);

    [FunctionExport("Number")]
    public static Variant tanh(Variant[] args) => Math.Tanh((double)args[0]);

    [FunctionExport("Number")]
    public static Variant asinh(Variant[] args) =>  Math.Asinh((double)args[0]);

    [FunctionExport("Number")]
    public static Variant acosh(Variant[] args) => Math.Acosh((double)args[0]);

    [FunctionExport("Number")]
    public static Variant atanh(Variant[] args) => Math.Atanh((double)args[0]);
    
    [FunctionExport("Number")]
    public static Variant deg_to_rad(Variant[] args) => double.DegreesToRadians((double)args[0]);
    
    [FunctionExport("Number")]
    public static Variant rad_to_deg(Variant[] args) => double.RadiansToDegrees((double)args[0]);

    [FunctionExport("Number")]
    public static Variant sqrt(Variant[] args) => Math.Sqrt((double)args[0]);

    [FunctionExport("Number")]
    public static Variant cbrt(Variant[] args) => Math.Cbrt((double)args[0]);
    
    [FunctionInfo("x", "n")]
    [FunctionExport("Number", 2)]
    public static Variant root(Variant[] args) => double.RootN((double)args[0], (int)args[1]);

    [FunctionExport("Number", 2)]
    public static Variant pow(Variant[] args) => Math.Pow((double)args[0], (double)args[1]);

    [FunctionExport("Number")]
    public static Variant exp(Variant[] args) => Math.Exp((double)args[0]);
    
    [FunctionExport("Number", "Number", MinArgs = 1)]
    public static Variant log(Variant[] args) => args.Length switch
    {
        1 => Math.Log((double)args[0]),
        2 => Math.Log((double)args[0], (double)args[1]),
        _ => throw new ArgumentException($"Expected 1 or 2 arguments, got {args.Length}.")
    };

    [FunctionExport("Number")]
    public static Variant log2(Variant[] args) => Math.Log2((double)args[0]);

    [FunctionExport("Number")]
    public static Variant log10(Variant[] args) => Math.Log10((double)args[0]);

    [FunctionExport("Number", 2)]
    public static Variant min(Variant[] args) => Math.Min((double)args[0], (double)args[1]);

    [FunctionExport("Number", 2)]
    public static Variant max(Variant[] args) => Math.Max((double)args[0], (double)args[1]);

    [FunctionExport("Number", 3)]
    public static Variant clamp(Variant[] args) => Math.Clamp((double)args[0], (double)args[1], (double)args[2]);
    
    [FunctionExport("Number", 3)]
    public static Variant lerp(Variant[] args) => double.Lerp((double)args[0], (double)args[1], (double)args[2]);
    
    [FunctionExport("Number", 3)]
    public static Variant inverse_lerp(Variant[] args)
    {
        return _inverse_lerp((double)args[0], (double)args[1], (double)args[2]);

        static double _inverse_lerp(double min, double max, double x) => (x - min) / (max - min);
    }
}