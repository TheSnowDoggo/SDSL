using System.Text;

namespace SDSL;

public abstract class Property
	: ISourceLocated
{
	private readonly string _name;
	private readonly VariantClass _parentClass;
	private readonly bool _isStatic;
	private readonly string _prototypeValueClass;
	private readonly SourceLocation _location;
	
	private VariantClass _valueClass;

	protected Property(
		string name,
		VariantClass parentClass,
		bool isStatic,
		string prototypeValueClass,
		SourceLocation location)
	{
		_name = name;
		_parentClass = parentClass;
		_isStatic = isStatic;
		_prototypeValueClass = prototypeValueClass;
		_location = location;
	}

	public string Name => _name;
	
	public VariantClass ParentClass => _parentClass;
	
	public bool IsStatic => _isStatic;
	
	// The value class that the property stores
	public VariantClass ValueClass => _valueClass;
	
	// The name of the value class to be resolved later
	public string PrototypeValueClass => _prototypeValueClass;

	public SourceLocation Location => _location;
	
	public string FullName => $"{_parentClass.Name}.{Name}";
	
	public Variant MemberGet(Variant self)
	{
		if (_isStatic)
		{
			throw new RuntimeException($"Cannot get static property {FullName} in a non-static context.");
		}
		
		if (!self.IsAssignableTo(_parentClass))
		{
			throw new RuntimeException($"Member property {FullName} expected self parameter to be assignable to {_parentClass}, got {self.Class}.");
		}

		return _Get(self);
	}
	
	public Variant StaticGet()
	{
		if (!_isStatic)
		{
			throw new InvalidOperationException($"Cannot get member property {FullName} in a static context.");
		}
		
		return _Get(Variant.Nil);
	}

	public void MemberSet(Variant self, Variant value)
	{
		if (_isStatic)
		{
			throw new RuntimeException($"Cannot get static property {FullName} in a non-static context.");
		}
		
		if (!self.IsAssignableTo(_parentClass))
		{
			throw new RuntimeException($"Member property {FullName} expected self parameter to be assignable to {_parentClass}, got {self.Class}.");
		}
		
		if (!value.IsAssignableTo(_valueClass))
		{
			throw new RuntimeException($"Member property {FullName} expected value to be assignable to {_valueClass}, got {value.Class}.");
		}

		_Set(self, value);
	}

	public void StaticSet(Variant value)
	{
		if (!_isStatic)
		{
			throw new RuntimeException($"Cannot get member property {FullName} in a static context.");
		}
		
		if (!value.IsAssignableTo(_valueClass))
		{
			throw new RuntimeException($"Static property {FullName} expected value to be assignable to {_valueClass}, got {value.Class}.");
		}
		
		_Set(Variant.Nil, value);
	}

	public override string ToString()
	{
		var sb = new StringBuilder();

		if (_isStatic)
		{
			sb.Append("static ");
		}

		sb.Append("var ");

		sb.Append(_parentClass);
		sb.Append('.');
		sb.Append(_name);

		sb.Append(": ");

		sb.Append(_valueClass != null ? _valueClass.Name : VariantClass.Any);
		
		return sb.ToString();
	}

	// Not defined as a setter as the value class should only be changed during generation
	public void SetValueClass(VariantClass valueClass)
	{
		_valueClass = valueClass;
	}
	
	protected abstract Variant _Get(Variant self);
	
	protected abstract void _Set(Variant self, Variant value);
}