namespace SDSL;

public class NativeClass
	: VariantClass
{
	private VariantAssembly _assembly;
	
	public NativeClass(
		string name,
		VariantType variantType,
		VariantClass baseClass)
	{
		Name = name;
		VariantType = variantType;
		BaseClass = baseClass;
	}

	public override VariantAssembly Assembly => _assembly;
	public override Function Constructor => NativeConstructor;

	public override IReadOnlyList<Function> LocalFunctions => LocalNativeFunctions;
	public override IReadOnlyList<Property> LocalProperties => LocalNativeProperties;
	public override IReadOnlyList<Constant> LocalConstants => LocalNativeConstants;
	
	public NativeFunction NativeConstructor { get; set; }
	
	public List<NativeProperty> LocalNativeProperties { get; set; } = [];
	public List<NativeFunction> LocalNativeFunctions { get; set; } = [];
	public List<Constant> LocalNativeConstants { get; set; } = [];
	
	public static NativeClass CreatePrimitive(string name, VariantType variantType)
	{
		return new NativeClass(name, variantType, Native.ObjectClass.Class);
	}
	
	public static NativeClass InheritObject(string name)
	{
		return new NativeClass(name, VariantType.Object, Native.ObjectClass.Class);
	}
	
	public static NativeClass InheritCustom(string name, NativeClass baseClass)
	{
		return new NativeClass(name, VariantType.Object, baseClass);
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