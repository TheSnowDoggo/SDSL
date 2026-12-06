using System.Text;

namespace SDSL;

public class FunctionArgument
{
	private readonly string _name;
	private readonly string _prototypeClass;

	private readonly SourceLocation _sourceLocation;
	
	private VariantClass _valueClass;
	
	public FunctionArgument(
		string name,
		string prototypeClass,
		SourceLocation sourceLocation)
	{
		_name = name;
		_prototypeClass = prototypeClass;
		_sourceLocation = sourceLocation;
	}

	public string Name => _name;
	public string PrototypeClass => _prototypeClass;
	public SourceLocation SourceLocation => _sourceLocation;

	public VariantClass ValueClass => _valueClass;

	public override string ToString()
	{
		var sb = new StringBuilder();

		sb.Append(_name);
		sb.Append(": ");

		sb.Append(_valueClass == null ? $"proto<{_prototypeClass}>" : _valueClass);
		
		return sb.ToString();
	}

	public void SetValueClass(VariantClass valueClass)
	{
		_valueClass = valueClass;
	}
}