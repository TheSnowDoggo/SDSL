namespace SDSL;

public struct Variable
{
	public readonly VariantClass VariableClass;
	public Variant Value;
	
	public Variable(
		VariantClass variableClass,
		Variant defaultValue)
	{
		VariableClass = variableClass;
		Value = defaultValue;
	}
}