namespace SDSL;

public class UserStaticProperty
	: UserProperty
{
	private Variant _value;
	
	public UserStaticProperty(
		string name,
		VariantClass parentClass,
		string valueClassName,
		SourceLocation location,
		ArraySegment<Token> tokenBody)
	: base(
		name,
		parentClass,
		true,
		valueClassName,
		location,
		tokenBody
	) { }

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