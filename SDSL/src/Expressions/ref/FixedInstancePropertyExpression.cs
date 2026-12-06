namespace SDSL.Expressions;

public class FixedInstancePropertyExpression : AssignableExpression,
	IMemberFunctionExpression
{
	private readonly Property _property;
	
	public FixedInstancePropertyExpression(Property property)
	{
		_property = property;
	}

	public override Variant Evaluate(Variable[] variables)
	{
		return _property.MemberGet(variables[0].Value);
	}

	public override void SetValue(Variable[] variables, Variant value)
	{
		_property.MemberSet(variables[0].Value, value);
	}

	public FunctionInfo GetFunctionInfo(Variable[] variables)
	{
		Variant self = variables[0].Value;

		Variant value = _property.MemberGet(self);

		if (!value.TryAsVariantObject(out Function function))
		{
			throw new RuntimeException($"Cannot invoke non-invokable type {value.Class}.");
		}
		
		return new FunctionInfo(self, function);
	}

	public override string ToString()
	{
		return $"self.{_property.Name}";
	}
}