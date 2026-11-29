namespace SDSL;

public class Constant
{
	private readonly string _name;
	private readonly VariantClass _parentClass;
	private readonly Variant _value;
	
	public Constant(
		string name,
		VariantClass parentClass,
		Variant value)
	{
		_name = name;
		_parentClass = parentClass;
		_value = value;
	}

	public string Name => _name;
	public VariantClass ParentClass => _parentClass;
	public Variant Value => _value;

	public string FullName => $"{_parentClass}.{_name}";

	public override string ToString()
	{
		return $"const {_parentClass}.{_name} = {_value}";
	}
}