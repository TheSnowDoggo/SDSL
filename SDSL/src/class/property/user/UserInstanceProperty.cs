using SDSL.Expressions;

namespace SDSL;

public class UserInstanceProperty
	: UserProperty
{
	private int _fieldIndex;
	
	public UserInstanceProperty(
		string name,
		VariantClass parentClass,
		string valueClassName,
		SourceLocation location,
		ArraySegment<Token> tokenBody)
	: base(
		name,
		parentClass,
		false,
		valueClassName,
		location,
		tokenBody
	) { }

	public int FieldIndex
	{
		get => _fieldIndex;
		set => _fieldIndex = value;
	}
	
	public Expression DefaultExpression { get; set; }
	
	protected override Variant _Get(Variant self)
	{
		return self.AsVariantObject<UserObject>().Fields[_fieldIndex];
	}

	protected override void _Set(Variant self, Variant value)
	{
		self.AsVariantObject<UserObject>().Fields[_fieldIndex] = value;
	}
}