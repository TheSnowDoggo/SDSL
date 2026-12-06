namespace SDSL.Expressions;

public class FixedInstanceFunctionExpression : Expression,
	IMemberFunctionExpression
{
	private readonly Function _function;
	
	public FixedInstanceFunctionExpression(Function function)
	{
		_function = function;
	}
	
	public override Variant Evaluate(Variable[] variables)
	{
		return _function;
	}

	public FunctionInfo GetFunctionInfo(Variable[] variables)
	{
		return new FunctionInfo(variables[0].Value, _function);
	}

	public override string ToString()
	{
		return $"self.{_function.Name}";
	}
}