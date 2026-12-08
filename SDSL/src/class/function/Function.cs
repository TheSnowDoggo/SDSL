using System.Text;

namespace SDSL;

public abstract partial class Function
	: VariantObject
	, ISourceLocated
{
	public const int AnyArgs = -1;

	private readonly string _name;
	private readonly VariantClass _parentClass;
	private readonly bool _isStatic;
	private readonly FunctionSignature _signature;
	private readonly SourceLocation _location;

	protected Function(
		string name,
		VariantClass parentClass,
		bool isStatic,
		FunctionSignature signature,
		SourceLocation location)
	{
		_name = name;
		_parentClass = parentClass;
		_isStatic = isStatic;
		_signature = signature;
		_location = location;
	}

	public string Name => _name;
	
	public VariantClass ParentClass => _parentClass;
	
	public bool IsStatic => _isStatic;
	
	public FunctionSignature Signature => _signature;

	public SourceLocation Location => _location;

	public string FullName => $"{ParentClass.Name}.{_name}";
	
	public Variant MemberInvoke(
		Variant self,
		params Variant[] args)
	{
		if (_isStatic)
		{
			throw new RuntimeException("Cannot call static function as a member function.");
		}

		if (!self.IsAssignableTo(_parentClass))
		{
			throw new RuntimeException($"Self parameter {self} is not assignable to class {_parentClass}.");
		}
		
		ValidateArguments(args);
		
		return _Invoke(self, args);
	}
	
	public Variant StaticInvoke(
		params Variant[] args)
	{
		if (!_isStatic)
		{
			throw new RuntimeException("Cannot call member function in a non-static context.");
		}

		ValidateArguments(args);
		
		return _Invoke(Variant.Nil, args);
	}
	
	protected abstract Variant _Invoke(Variant self, Variant[] args);

	public override string ToString()
	{
		return $"Function<{FullName}>";
	}

	public override string ToStringVolatile()
	{
		var sb = new StringBuilder();

		if (_isStatic)
		{
			sb.Append("static ");
		}

		sb.Append("func ");
		
		sb.Append(_parentClass.Name);
		sb.Append('.');
		sb.Append(_name);

		sb.Append('(');

		sb.AppendJoin<FunctionArgument>(", ", _signature.Arguments);

		sb.Append(") -> ");

		sb.Append(_signature.ReturnType != null ? _signature.ReturnType.Name : VariantClass.Any);

		return sb.ToString();
	}

	public void ValidateArguments(Variant[] args)
	{
		if (args.Length < _signature.MinArgs)
		{
			throw new RuntimeException(
				$"Function {FullName} : Expected minimum of {_signature.MinArgs} arguments, got {args.Length}.");
		}

		if (_signature.MaxArgs >= 0 && args.Length > _signature.MaxArgs)
		{
			throw new RuntimeException(
				$"Function {FullName} : Expected maximum of {_signature.MaxArgs} arguments, got {args.Length}.");
		}

		int last = _signature.Arguments.Length - 1;
		
		if (last < 0)
		{
			return;
		}

		for (int i = 0; i < args.Length; i++)
		{
			FunctionArgument fArgument = _signature.Arguments[Math.Min(i, last)];

			if (!args[i].IsAssignableTo(fArgument.ValueClass))
			{
				// Function Test.foo : Argument 0 [ x: Number ] expected value of type Number, got String.
				throw new RuntimeException(
					$"Function {FullName} Argument {i + 1} [ {fArgument} ] expected value of type {fArgument.ValueClass}, got {args[i].Class}.");
			}
		}
	}
}