namespace SDSL;

public abstract class UserProperty
	: Property
{
	protected UserProperty(
		string name,
		VariantClass parentClass,
		bool isStatic,
		string protoypeValueClass)
		: base(name, parentClass, isStatic, protoypeValueClass)
	{ }
	
	public SourceLocation Location { get; protected init; }
	
	public ArraySegment<Token> Tokens { get; protected init; }
}