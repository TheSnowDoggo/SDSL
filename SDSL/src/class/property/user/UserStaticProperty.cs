namespace SDSL;

public class UserStaticProperty
	: UserProperty
	, ISourceLocated
{
	private Variant _value;
	
	public UserStaticProperty(
		string name,
		VariantClass parentClass,
		string prototypeValueClass,
		SourceLocation location,
		ArraySegment<Token> tokens)
	: base(name, parentClass, true, prototypeValueClass)
	{
		Location = location;
		Tokens = tokens;
	}

	public Variant Value
	{
		get => _value;
		set => _value = value;
	}
	
	protected override Variant _Get(Variant self)
	{
		return _value;
	}

	protected override void _Set(Variant self, Variant value)
	{
		_value = value;
	}
}