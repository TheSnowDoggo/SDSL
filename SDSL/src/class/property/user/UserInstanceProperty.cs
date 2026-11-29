using SDSL.Expressions;

namespace SDSL;

public class UserInstanceProperty
	: UserProperty
	, ISourceLocated
{
	private int _fieldLocation;
	
	public UserInstanceProperty(
		string name,
		VariantClass parentClass,
		string prototypeValueClass,
		SourceLocation location,
		ArraySegment<Token> tokens)
	: base(name, parentClass, false, prototypeValueClass)
	{
		Location = location;
		Tokens = tokens;
	}

	public int FieldLocation
	{
		get => _fieldLocation;
		set => _fieldLocation = value;
	}
	
	public Expression DefaultExpression { get; set; }
	
	protected override Variant _Get(Variant self)
	{
		return self.AsVariantObject<UserObject>().Fields[_fieldLocation];
	}

	protected override void _Set(Variant self, Variant value)
	{
		self.AsVariantObject<UserObject>().Fields[_fieldLocation] = value;
	}
}