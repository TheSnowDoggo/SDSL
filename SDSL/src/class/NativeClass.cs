namespace SDSL;

public class NativeClass
	: VariantClass
{
	private VariantAssembly _assembly;
	
	public NativeClass(
		string name,
		VariantType variantType,
		VariantClass baseClass)
	: base(name, variantType)
	{
		BaseClass = baseClass;
	}

	public override VariantAssembly Assembly => _assembly;
	public override Function Constructor => NativeConstructor;

	public override IReadOnlyList<Function> LocalFunctions => LocalNativeFunctions;
	public override IReadOnlyList<Property> LocalProperties => LocalNativeProperties;
	public override IReadOnlyList<Constant> LocalConstants => LocalNativeConstants;

	public override bool IsNative => true;

	public NativeFunction NativeConstructor { get; set; }
	
	public List<NativeProperty> LocalNativeProperties { get; } = [];
	public List<NativeFunction> LocalNativeFunctions { get; } = [];
	public List<Constant> LocalNativeConstants { get; } = [];
	
	public static NativeClass CreateCustom(
		string name,
		NativeClass baseClass,
		SandboxFlags requiredFlags = SandboxFlags.None)
	{
		return new NativeClass(name, VariantType.Object, baseClass)
		{
			RequiredFlags = requiredFlags,
		};
	}

	public static NativeClass CreateStatic(
		string name,
		SandboxFlags requiredFlags = SandboxFlags.None)
	{
		return new NativeClass(name, VariantType.Nil, null)
		{
			RequiredFlags = requiredFlags,
		};
	}

	public void SetAssembly(VariantAssembly assembly)
	{
		_assembly = assembly;
	}
	
	public void CreateConstant(string name, Variant value)
	{
		LocalNativeConstants.Add(new Constant(name, this, value));
	}
}