using System.Collections;
using System.Text;

namespace SDSL.Native;

public class NativeArray
    : VariantObject
    , IReadOnlyCollection<Variant>
{
    private readonly List<Variant> _values;

    public NativeArray(List<Variant> values)
    {
        _values = values;
    }

    public static NativeClass Class { get; } = NativeClass.CreateCustom("Array", ObjectClass.Class);

    public override VariantClass TypeClass => Class;

    public int Count => _values.Count;
    
    public List<Variant> Values => _values;
    
    [PropertyExport]
    public Variant size => _values.Count;
    
    private static NativeArray Create(int size, Variant defaultValue)
    {
        var values = new List<Variant>(size);

        for (int i = 0; i < size; i++)
        {
            values.Add(defaultValue);
        }
        
        return new NativeArray(values);
    }

    public static NativeArray FromList<T>(IReadOnlyList<T> list, Func<T, Variant> convert)
    {
        int length = list.Count;
        
        var items = new List<Variant>(length);

        for (int i = 0; i < length; i++)
        {
            items.Add(convert(list[i]));
        }

        return new NativeArray(items);
    }

    public static T[] Convert<T>(Variant[] values, Func<Variant, T> convert)
    {
        int count = values.Length;
        
        T[] arr = new T[count];
        for (int i = 0; i < count; i++)
            arr[i] = convert(values[i]);
        
        return arr;
    }
    
    [FunctionInfo("size", "default_value")]
    [ConstructorExport("Number", "Any", MinArgs = 0)]
    public static Variant __new(Variant[] args) => args.Length switch
    {
        0 => new NativeArray([]),
        1 => Create((int)args[0], Variant.Nil),
        2 => Create((int)args[0], args[1]),
        _ => throw new ArgumentException($"Expected 0 or 1 arguments, got {args.Length}."),
    };

    [FunctionInfo("args")]
    [FunctionExport(MaxArgs = -1)]
    public static Variant create(Variant[] args)
    {
        List<Variant> values = [];
        
        for (int i = 0; i < args.Length; i++)
        {
            Variant value = args[i];

            if (value.TryAsCollection(out IEnumerable<Variant> collection))
            {
                values.AddRange(collection);
            }
            else
            {
                values.Add(value);
            }
        }

        return new NativeArray(values);
    }

    [FunctionInfo("index")]
    [FunctionExport("Number", Name = "get[]")]
    public Variant _get(Variant[] args) => _values[args[0].AsInt32()];
    
    [FunctionInfo("index", "value")]
    [FunctionExport("Number", "Any", Name = "set[]")]
    public Variant _set(Variant[] args) => _values[args[0].AsInt32()] = args[1];
    
    [FunctionInfo("value")]
    [FunctionExport("Any")]
    public void push_back(Variant[] args) => _values.Add(args[0]);

    [FunctionInfo("value")]
    [FunctionExport("Any")]
    public void push_front(Variant[] args) => _values.Insert(0, args[0]);

    [FunctionExport]
    public Variant pop_back()
    {
        if (_values.Count == 0)
        {
            throw new InvalidOperationException("Cannot pop, Array is empty.");
        }

        int lastIndex = _values.Count - 1;
        
        Variant item = _values[lastIndex];
        _values.RemoveAt(lastIndex);
        
        return item;
    }
    
    [FunctionExport]
    public Variant pop_front()
    {
        if (_values.Count == 0)
        {
            throw new InvalidOperationException("Cannot pop, Array is empty.");
        }

        Variant item = _values[0];
        _values.RemoveAt(0);
        
        return item;
    }

    [FunctionInfo("value")]
    [FunctionExport("Any")]
    public Variant erase(Variant[] args) => _values.Remove(args[0]);

    [FunctionInfo("index")]
    [FunctionExport("Number")]
    public Variant erase_at(Variant[] args)
    {
        int index = (int)args[0].AsDouble();

        if (index < 0 || index >= _values.Count)
        {
            return false;
        }
        
        _values.RemoveAt(index);
        
        return true;
    }

    [FunctionInfo("value")]
    [FunctionExport("Any")]
    public Variant index_of(Variant[] args) => _values.IndexOf(args[0]);

    [FunctionInfo("value")]
    [FunctionExport("Any")]
    public Variant has(Variant[] args) => _values.Contains(args[0]);

    [FunctionExport]
    public void empty()
    {
        for (int i = 0; i < _values.Count; i++)
        {
            _values[i] = default;
        }
    }
    
    [FunctionExport]
    public void clear() => _values.Clear();

    [FunctionExport]
    public void sort() => _values.Sort();
    
    [FunctionInfo("fill_value")]
    [FunctionExport("Any")]
    public void fill(Variant[] args)
    {
        for (int i = 0; i < _values.Count; i++)
        {
            _values[i] = args[0];
        }
    }

    [FunctionExport]
    public Variant to_array()
    {
        return new NativeArray([.._values]);
    }

    [FunctionExport]
    public Variant to_string() => ToStringVolatile();

    public override string ToStringVolatile()
    {
        if (_values.Count == 0)
        {
            return "[  ]";
        }
        
        var sb = new StringBuilder();

        sb.Append("[ ");

        sb.Append(_values[0].ToStringVolatile());

        for (int i = 1; i < _values.Count; i++)
        {
            sb.Append(", ");
            sb.Append(_values[i].ToStringVolatile());
        }

        sb.Append(" ]");

        return sb.ToString();
    }

    public IEnumerator<Variant> GetEnumerator() => _values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}