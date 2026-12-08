namespace SDSL;

public class UserClass
	: VariantClass
	, ISourceLocated
{
	private readonly VariantAssembly _assembly;
	private readonly string _baseClassName;
	private readonly SourceLocation  _location;
	
	public UserClass(
		string name,
		VariantAssembly assembly,
		string baseClassName,
		SourceLocation location)
	: base(name, VariantType.Object)
	{
		_assembly = assembly;
		_baseClassName = baseClassName;
		_location = location;
	}

	public override VariantAssembly Assembly => _assembly;
	
	public string BaseClassName => _baseClassName;
	
	public SourceLocation Location => _location;
	
	public override Function Constructor => UserConstructor;
	
	public override IReadOnlyList<Function> LocalFunctions => LocalUserFunctions;
	public override IReadOnlyList<Property> LocalProperties => LocalUserProperties;
	public override IReadOnlyList<Constant> LocalConstants => LocalUserConstants;

	public override bool IsNative => false;

	public UserConstructor UserConstructor { get; set; }
	
	public List<UserFunction> LocalUserFunctions { get; } = [];
	public List<UserProperty> LocalUserProperties { get; } = [];
	public List<Constant> LocalUserConstants { get; } = [];

	public UserInstanceProperty[] InstanceFields { get; set; }
	
	public void CreateConstant(string name, Variant value)
	{
		LocalUserConstants.Add(new Constant(name, this, value));
	}
}