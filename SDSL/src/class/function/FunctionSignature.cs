namespace SDSL;

public class FunctionSignature
{
	private readonly FunctionArgument[] _arguments;
	private readonly int _minArgs;
	private readonly int _maxArgs;
	private readonly string _prototypeReturnType;

	private VariantClass _returnType;
	
	public FunctionSignature(
		FunctionArgument[] arguments,
		int minArgs,
		int maxArgs,
		string prototypeReturnType)
	{
		_arguments = arguments;
		_minArgs = minArgs;
		_maxArgs = maxArgs;
		_prototypeReturnType = prototypeReturnType;
	}

	public static FunctionSignature Empty { get; } = new FunctionSignature([], 0, 0, null);

	public FunctionArgument[] Arguments => _arguments;
	
	public int MinArgs => _minArgs;
	public int MaxArgs => _maxArgs;
	
	public string PrototypeReturnType => _prototypeReturnType;

	public VariantClass ReturnType => _returnType;

	public void SetReturnType(VariantClass returnType)
	{
		_returnType = returnType;
	}
}