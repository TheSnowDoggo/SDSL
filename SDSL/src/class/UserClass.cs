namespace SDSL;

public class UserClass
	: VariantClass
{
	public UserClass(
		string name,
		VariantAssembly assembly)
	{
		Name = name;
		VariantType = VariantType.Object;
		Assembly = assembly;
	}

	public string PrototypeBaseClass { get; set; }

	public override VariantAssembly Assembly { get; }

	public override Function Constructor => UserConstructor;
	
	public override IReadOnlyList<Function> LocalFunctions => LocalUserFunctions;
	public override IReadOnlyList<Property> LocalProperties => LocalUserProperties;
	public override IReadOnlyList<Constant> LocalConstants => LocalUserConstants;
	
	public UserConstructor UserConstructor { get; set; }
	
	public List<UserFunction> LocalUserFunctions { get; set; } = [];
	public List<UserProperty> LocalUserProperties { get; set; } = [];
	public List<Constant> LocalUserConstants { get; set; } = [];

	public UserInstanceProperty[] InstanceFields { get; set; }
	
	public void CreateConstant(string name, Variant value)
	{
		LocalUserConstants.Add(new Constant(name, this, value));
	}
}