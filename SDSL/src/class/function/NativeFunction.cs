namespace SDSL;

public delegate Variant NativeFunctionInvoke(Variant self, Variant[] args);

public class NativeFunction
	: Function
{
	private readonly NativeFunctionInvoke _invoke;
	
	public NativeFunction(
		string name,
		VariantClass parentClass,
		bool isStatic,
		FunctionSignature signature,
		NativeFunctionInvoke invoke)
	: base(name, parentClass, isStatic, signature, SourceLocation.Native)
	{
		_invoke = invoke;
	}

	protected override Variant _Invoke(Variant self, Variant[] args)
	{
		return _invoke(self, args);
	}
}