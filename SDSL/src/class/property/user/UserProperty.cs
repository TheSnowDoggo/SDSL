namespace SDSL;

public abstract class UserProperty
	: Property
{
	protected UserProperty(
		string name,
		VariantClass parentClass,
		bool isStatic,
		string protoypeValueClass,
		SourceLocation location) 
	: base(
		name,
		parentClass,
		isStatic,
		protoypeValueClass,
		location
	)
	{ }
	
	public ArraySegment<Token> Tokens { get; protected init; }
}