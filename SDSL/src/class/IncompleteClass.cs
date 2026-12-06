namespace SDSL;

public sealed class IncompleteClass
	: VariantClass
{
	public const string ImplicitName = "<implicit>";
	
	private IncompleteClass()
		: base(ImplicitName, VariantType.Nil)
	{ }

	public static IncompleteClass Implicit { get; } = new IncompleteClass();

	public override VariantAssembly Assembly => null;
	public override Function Constructor => null;

	public override IReadOnlyList<Function> LocalFunctions => null;
	public override IReadOnlyList<Property> LocalProperties => null;
	public override IReadOnlyList<Constant> LocalConstants => null;
	
	public override bool IsNative => true;
}