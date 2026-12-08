namespace SDSL;

public sealed class IncompleteClass
	: VariantClass
{
	public const string ImplicitName = "<implicit>";
	
	private IncompleteClass(string name)
		: base(name, VariantType.Nil)
	{ }

	public static IncompleteClass Implicit { get; } = new IncompleteClass(ImplicitName);
	
	public override VariantAssembly Assembly => null;
	public override Function Constructor => null;

	public override IReadOnlyList<Function> LocalFunctions => null;
	public override IReadOnlyList<Property> LocalProperties => null;
	public override IReadOnlyList<Constant> LocalConstants => null;
	
	public override bool IsNative => true;
}