using System.Diagnostics.CodeAnalysis;

namespace SDSL;

public class NativeProperty
	: Property
{
	public delegate Variant Getter(Variant self);
	public delegate void Setter(Variant self, Variant value);
	
	private readonly Getter _getter;
	private readonly Setter _setter;

	public NativeProperty(
		string name,
		VariantClass parentClass,
		string prototypeValueClass,
		bool isStatic,
		Getter getter,
		[AllowNull] Setter setter)
	: base(
		name,
		parentClass,
		isStatic,
		prototypeValueClass,
		SourceLocation.Native
	)
	{
		_getter = getter;
		_setter = setter;
	}

	protected override Variant _Get(Variant self)
	{
		return _getter(self);
	}

	protected override void _Set(Variant self, Variant value)
	{
		if (_setter == null)
		{
			throw new InvalidOperationException($"Native Property {Name} is readonly.");
		}

		_setter(self, value);
	}
}