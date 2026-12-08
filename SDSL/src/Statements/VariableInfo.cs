using System.Text;

namespace SDSL.Statements;

public readonly struct VariableInfo
{
	private readonly string       _name;
	private readonly VariantClass _class;
	private readonly int          _index;

	public VariableInfo(
		string name,
		VariantClass variantClass,
		int index)
	{
		_name = name;
		_class = variantClass;
		_index = index;
	}

	public string Name => _name;
	public VariantClass Class => _class;
	public int Index => _index;

	public override string ToString()
	{
		var sb = new StringBuilder();

		sb.Append(_name).Append('[').Append(_index).Append(']');

		if (_class != null)
		{
			sb.Append(": ").Append(_class.Name);
		}

		return sb.ToString();
	}
}