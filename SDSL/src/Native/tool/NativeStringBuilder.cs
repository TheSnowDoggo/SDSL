using System.Text;

namespace SDSL.Native;

public class NativeStringBuilder
	: VariantObject
{
	private readonly StringBuilder _sb = new StringBuilder();

	public NativeStringBuilder() { }

	public static NativeClass Class { get; } = NativeClass.CreateCustom("StringBuilder", ObjectClass.Class);

	public override VariantClass TypeClass => Class;

	[PropertyExport]
	public Variant size => _sb.Length;
	
	[ConstructorExport]
	public static Variant _new()
	{
		return new NativeStringBuilder();
	}
	
	[FunctionInfo("index")]
	[FunctionExport("Number", Name = "get[]")]
	public Variant _get(Variant[] args) => _sb[(int)args[0]].ToString();
	
	[FunctionInfo("value")]
	[FunctionExport("Any")]
	public Variant append(Variant[] args)
	{
		_sb.Append(args[0].ToStringVolatile());
		return this;
	}
	
	[FunctionInfo("value")]
	[FunctionExport("Any")]
	public Variant append_line(Variant[] args)
	{
		_sb.AppendLine(args[0].ToStringVolatile());
		return this;
	}

	[FunctionInfo("seperator", "args..")]
	[FunctionExport("String", MaxArgs = -1)]
	public Variant append_join(Variant[] args)
	{
		_sb.Append(StringClass.join(args));
		return this;
	}
	
	[FunctionInfo("format", "args..")]
	[FunctionExport("String", MaxArgs = -1)]
	public Variant append_format(Variant[] args)
	{
		_sb.Append(StringClass.format(args));
		return this;
	}

	[FunctionInfo("index", "s")]
	[FunctionExport("Number", "String")]
	public Variant insert(Variant[] args)
	{
		int index = (int)args[0];

		if (index < 0 || index >= _sb.Length)
		{
			return false;
		}

		_sb.Insert(index, args[1].ToStringVolatile());
		
		return true;
	}
	
	[FunctionInfo("start_index", "count")]
	[FunctionExport("Number", "Number", MinArgs = 1)]
	public Variant remove(Variant[] args)
	{
		return args.Length switch
		{
			1 => _remove1(_sb, (int)args[0]),
			2 => _remove2(_sb, (int)args[0], (int)args[1]),
			_ => throw new ArgumentException($"Expected 1 or 2 arguments, got {args.Length}."),
		};
		
		static bool _remove1(StringBuilder sb, int startIndex)
		{
			if (startIndex < 0
			    || startIndex >= sb.Length)
			{
				return false;
			}

			sb.Remove(startIndex, sb.Length - startIndex);

			return true;
		}
	
		static bool _remove2(StringBuilder sb, int startIndex, int count)
		{
			if (startIndex < 0
			    || count < 0
			    || startIndex + count > sb.Length)
			{
				return false;
			}
		
			sb.Remove(startIndex, count);

			return true;
		}
	}

	[FunctionInfo("old_str", "new_str")]
	[FunctionExport("String", "String")]
	public Variant replace(Variant[] args)
	{
		_sb.Replace(args[0].AsString(), args[1].AsString());
		return this;
	}
	
	[FunctionExport]
	public void clear()
	{
		_sb.Clear();
	}
	
	[FunctionInfo("start_index", "count")]
	[FunctionExport("Number", "Number", MinArgs = 0)]
	public Variant to_string(Variant[] args)
	{
		return args.Length switch
		{
			0 => _sb.ToString(),
			1 => _to_string1(args[0].AsInt32()),
			2 => _to_string2(args[0].AsInt32(), args[1].AsInt32()),
			_ => throw new ArgumentException($"Expected 0, 1 or 2 arguments, got {args.Length}."),
		};
		
		string _to_string1(int startIndex)
		{
			if (startIndex < 0 || startIndex >= _sb.Length)
			{
				return string.Empty;
			}
		
			return _sb.ToString(startIndex, _sb.Length - startIndex);
		}
		
		string _to_string2(int startIndex, int count)
		{
			if (startIndex < 0 || count < 0
			                   || startIndex + count > _sb.Length)
			{
				return string.Empty;
			}
		
			return _sb.ToString(startIndex, _sb.Length - startIndex);
		}
	}
	
	public override string ToString()
	{
		return _sb.ToString();
	}
}