namespace SDSL;

public abstract class UserProperty
	: Property
{
	private ArraySegment<Token> _tokenBody;
	
	protected UserProperty(
		string name,
		VariantClass parentClass,
		bool isStatic,
		string valueClassName,
		SourceLocation location,
		ArraySegment<Token> tokenBody)
	: base(
		name,
		parentClass,
		isStatic,
		valueClassName,
		location
	)
	{
		_tokenBody = tokenBody;
	}

	public ArraySegment<Token> Tokens => _tokenBody;

	public static UserProperty Create(
		string name,
		VariantClass parentClass,
		bool isStatic,
		string valueClassName,
		SourceLocation location,
		ArraySegment<Token> tokenBody)
	{
		if (isStatic)
		{
			return new UserStaticProperty(name, parentClass, valueClassName, location, tokenBody);
		}
		else
		{
			return new UserInstanceProperty(name, parentClass, valueClassName, location, tokenBody);
		}
	}

	public void ClearTokenBody()
	{
		_tokenBody = ArraySegment<Token>.Empty;
	}
}