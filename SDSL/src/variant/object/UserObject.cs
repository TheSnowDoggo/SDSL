namespace SDSL;

/// <summary>
/// Represents a user defined <see cref="VariantType.Object"/> object.
/// </summary>
public class UserObject
	: VariantObject
{
	private const string ToStringName = "to_string";
	private const string ToBoolName   = "to_bool";
	private const string EqualsName   = "equals";
	
	private readonly VariantClass _objectClass;
	
	/// <summary>
	/// Initializes a new instance of the <see cref="UserObject"/> class from an associated <see cref="VariantClass"/>.
	/// </summary>
	/// <param name="objectClass">The class of the object.</param>
	public UserObject(VariantClass objectClass)
	{
		_objectClass = objectClass;
	}

	public override VariantClass ObjectClass => _objectClass;

	/// <summary>
	/// Gets or sets the user-defined fields stored in the current object.
	/// </summary>
	public Variant[] Fields { get; set; } = [];
	
	/// <summary>
	/// Gets or sets the composite base of the object.
	/// </summary>
	/// <remarks>
	/// Composite bases are used when user-defined classes inherit from a native constructable class.
	/// </remarks>
	public VariantObject NativeComponent { get; set; }

	public override string ToStringVolatile()
	{
		if (!_objectClass.FunctionMap.TryGetValue(ToStringName, out Function function))
		{
			return base.ToStringVolatile();
		}

		try
		{
			return function.MemberInvoke(this).AsString();
		}
		catch (Exception ex)
		{
			throw new RuntimeException(
				$"{ToString()}.{ToStringName}()\n  --> {ex.Message}", ex);
		}
	}

	public override bool ToBoolVolatile()
	{
		if (!_objectClass.FunctionMap.TryGetValue(ToBoolName, out Function function))
		{
			return base.ToBoolVolatile();
		}

		try
		{
			return function.MemberInvoke(this).ToBool(false);
		}
		catch (Exception ex)
		{
			throw new RuntimeException(
				$"{ToString()}.{ToBoolName}()\n  --> {ex.Message}", ex);
		}
	}

	public override bool EqualsVolatile(VariantObject other)
	{
		if (!_objectClass.FunctionMap.TryGetValue(EqualsName, out Function function))
		{
			return base.EqualsVolatile(other);
		}

		try
		{
			return function.MemberInvoke(this, other).ToBool(false);
		}
		catch (Exception ex)
		{
			throw new RuntimeException(
				$"{ToString()}.{EqualsName}()\n  --> {ex.Message}", ex);
		}
	}
}