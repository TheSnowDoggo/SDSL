using System.Collections;
using System.Text;

namespace SDSL.Native;

public class NativeMap
    : VariantObject
    ,IReadOnlyCollection<Variant>
{
    private readonly Dictionary<Variant, Variant> _values;

    public NativeMap(Dictionary<Variant, Variant> values)
    {
        _values = values;
    }
    
    public static NativeClass Class { get; } = NativeClass.CreateCustom("Map", ObjectClass.Class);

    public override VariantClass TypeClass => Class;

    public int Count => _values.Count;
    
    [PropertyExport]
    public Variant size => _values.Count;

    public void Add(Variant key, Variant value)
    {
        _values.Add(key, value);
    }

    [ConstructorExport]
    public static Variant __new() => new NativeMap([]);

    [FunctionInfo("key")]
    [FunctionExport("Any", Name = "get[]")]
    public Variant _get(Variant[] args) => _values[args[0]];

    [FunctionInfo("key", "value")]
    [FunctionExport("Any", "Any", Name = "set[]")]
    public void _set(Variant[] args) => _values[args[0]] = args[1];

    [FunctionInfo("key", "value")]
    [FunctionExport("Any", "Any")]
    public Variant insert(Variant[] args) => _values.TryAdd(args[0], args[1]);

    [FunctionInfo("key", "default_value")]
    [FunctionExport("Any", "Any")]
    public Variant get(Variant[] args) => _values.GetValueOrDefault(args[0], args[1]);

    [FunctionInfo("key")]
    [FunctionExport("Any")]
    public Variant erase(Variant[] args) => _values.Remove(args[0]);

    [FunctionInfo("key")]
    [FunctionExport("Any")]
    public Variant has(Variant[] args) => _values.ContainsKey(args[0]);

    [FunctionExport]
    public void clear() => _values.Clear();
    
    [FunctionExport]
    public Variant to_string() => ToStringVolatile();
    
    public override string ToStringVolatile()
    {
        if (_values.Count == 0)
        {
            return "{  }";
        }
        
        var sb = new StringBuilder();

        sb.Append("{ ");

        foreach (var kvp in _values)
        {
            sb.Append(kvp.Key.ToStringVolatile());
            sb.Append(": ");
            sb.Append(kvp.Value.ToStringVolatile());
            sb.Append(", ");
        }

        sb[^2] = ' ';
        sb[^1] = '}';
            
        return sb.ToString();
    }

    public IEnumerator<Variant> GetEnumerator() => _values.Keys.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}