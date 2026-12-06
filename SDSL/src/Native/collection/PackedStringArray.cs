using System.Collections;
using System.Text;

namespace SDSL.Native;

public class PackedStringArray
	: VariantObject
	, IReadOnlyCollection<Variant>
{
	private readonly string[] _array;

	public PackedStringArray(string[] array)
	{
		_array = array;
	}
	
	public static NativeClass Class { get; } = NativeClass.CreateCustom("PackedStringArray", ObjectClass.Class);

	public static PackedStringArray Empty { get; } = new PackedStringArray([]);

	public override VariantClass TypeClass => Class;
	
	public int Count => _array.Length;
	
	[PropertyExport("PackedStringArray")]
	public static Variant empty { get; } = new PackedStringArray([]);
	
	[PropertyExport("Number")]
	public Variant size => _array.Length;

	[FunctionInfo("size")]
	[ConstructorExport("Number", ReturnType = "PackedStringArray")]
	public static Variant _new(Variant[] args)
	{
		return new PackedStringArray(new string[(int)args[0]]);
	}
	
	[FunctionExport("String", MaxArgs = -1)]
	public static Variant create(Variant[] args)
	{
		var arr = new string[args.Length];

		for (int i = 0; i < arr.Length; i++)
		{
			arr[i] = args[i].ToStringVolatile();
		}

		return new PackedStringArray(arr);
	}

	[FunctionExport("Number", ReturnType = "String", Name = "get[]")]
	public Variant _get(Variant[] args) => _array[args[0].AsInt32()];
	
	[FunctionExport("Number", "String", Name = "set[]")]
	public Variant _set(Variant[] args) => _array[args[0].AsInt32()] = args[1].AsString();

	[FunctionExport(ReturnType = "Array")]
	public Variant to_array() => NativeArray.FromList(_array, static v => v);
	
	[FunctionExport]
	public Variant to_string() => ToStringVolatile();

	public override string ToStringVolatile()
	{
		if (_array.Length == 0)
		{
			return "[  ]";
		}

		var sb = new StringBuilder();

		sb.Append("[ ");

		sb.Append($"\"{_array[0]}\"");
		
		for (int i = 1; i < _array.Length; i++)
		{
			sb.Append($", \"{_array[i]}\"");
		}

		sb.Append(" ]");
		
		return sb.ToString();
	}

	public IEnumerator<Variant> GetEnumerator()
	{
		for (int i = 0; i < _array.Length; i++)
		{
			yield return _array[i];
		}
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}