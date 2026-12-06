using System.Collections;
using System.Text;

namespace SDSL.Native;

public class PackedNumberArray
	: VariantObject
	, IReadOnlyCollection<Variant>
{
	private readonly double[] _array;

	public PackedNumberArray(double[] array)
	{
		_array = array;
	}
	
	public static NativeClass Class { get; } = NativeClass.CreateCustom("PackedNumberArray", ObjectClass.Class);

	public override VariantClass TypeClass => Class;

	public int Count => _array.Length;

	[PropertyExport("PackedNumberArray")]
	public static Variant empty { get; } = new PackedNumberArray([]);
	
	[PropertyExport("Number")]
	public Variant size => _array.Length;

	[FunctionInfo("size")]
	[ConstructorExport("Number", ReturnType = "PackedNumberArray")]
	public static Variant __new(Variant[] args)
	{
		return new PackedNumberArray(new double[(int)args[0]]);
	}

	[FunctionExport("Number", MaxArgs = -1)]
	public static Variant create(Variant[] args)
	{
		var arr = new double[args.Length];

		for (int i = 0; i < arr.Length; i++)
		{
			arr[i] = (double)args[i];
		}

		return new PackedNumberArray(arr);
	}
	
	[FunctionExport("Number", ReturnType = "Number", Name = "get[]")]
	public Variant _get(Variant[] args) => _array[(int)args[0]];
	
	[FunctionExport("Number", "Number", Name = "set[]")]
	public Variant _set(Variant[] args) => _array[(int)args[0]] = (double)args[1];

	[FunctionExport(ReturnType = "Array")]
	public Variant to_array() => NativeArray.FromList(_array, static v => v);

	[FunctionExport]
	public Variant to_string() => ToStringVolatile();

	public override string ToStringVolatile() => $"[ {string.Join(", ", _array)} ]";

	public IEnumerator<Variant> GetEnumerator()
	{
		for (int i = 0; i < _array.Length; i++)
		{
			yield return _array[i];
		}
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}