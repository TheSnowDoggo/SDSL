using SDSL.Expressions;

namespace SDSL;

public class UserConstructor
	: Function
{
	private readonly UserClass _userClass;
	private readonly UserFunction _userFunction;
	
	public UserConstructor(
		UserClass userClass,
		UserFunction userFunction)
	: base(
		"new",
		userClass,
		true,
		userFunction?.Signature ?? FunctionSignature.Empty,
		userFunction?.Location ?? SourceLocation.Invalid
	)
	{
		_userClass = userClass;
		_userFunction = userFunction;
	}

	public UserFunction UserFunction => _userFunction;

	public ArraySegment<Token> BaseCallTokens { get; set; }
	public Expression[] BaseCallArgumentList { get; set; } = [];
	
	public NativeClass NativeBase { get; set; }
	
	protected override Variant _Invoke(Variant self, Variant[] args)
	{
		var instance = new UserObject(_userClass);
		
		CreateFields(instance);

		Construct(instance, args);
		
		return instance;
	}

	private VariantObject CreateCompositeBase(Variant[] args)
	{
		if (NativeBase == null)
		{
			return null;
		}

		Variant value;
		
		try
		{
			value = NativeBase.Constructor.StaticInvoke(args);
		}
		catch (Exception ex)
		{
			throw new RuntimeException(
				$"Failed to instantiate composite class {NativeBase}.\n  --> {ex.Message}", ex);
		}

		if (!value.IsAssignableTo(NativeBase))
		{
			throw new RuntimeException(_userFunction,
				$"Expected composite class object to be of type {NativeBase}, got {value.Class}.");
		}

		return value.AsVariantObject();
	}

	private void CreateFields(UserObject userObject)
	{
		UserInstanceProperty[] instanceProperties = _userClass.InstanceFields;
		
		int length = instanceProperties.Length;

		if (length == 0)
		{
			return;
		}
		
		Variant[] fields = new Variant[length];

		for (int i = 0; i < length; i++)
		{
			UserInstanceProperty property = instanceProperties[i];

			try
			{
				fields[i] = property.DefaultExpression?.Evaluate(null)
				    ?? VariantClass.GetDefaultValue(property.ValueClass);
			}
			catch (Exception ex)
			{
				throw new RuntimeException(_userFunction, 
					$"Failed to initialize field {property.FullName}.\n  --> {ex.Message}", ex);
			}
		}

		userObject.Fields = fields;
	}

	private void Construct(Variant self, Variant[] args)
	{
		// No user defined constructor
		if (_userFunction == null)
		{
			VariantClass baseClass = _userClass.BaseClass;
			
			// No base class, nothing to do
			if (baseClass == null)
			{
				return;
			}

			if (baseClass.Constructor != null)
			{
				throw new RuntimeException("Cannot invoke implicit constructor as base class has defined a constructor.");
			}
			
			if (baseClass is UserClass userBaseClass)
			{
				userBaseClass.UserConstructor.Construct(self, args);
			}
			
			return;
		}

		_userFunction.ValidateArguments(args);
		
		Variable[] variables = _userFunction.InitializeVariables(self, args);

		Variant[] nextArgs = EvaluateArgs(variables);

		if (NativeBase != null)
		{
			VariantObject nativeComponent = CreateCompositeBase(nextArgs);
			UserObject userComponent = self.AsVariantObject<UserObject>();

			userComponent.NativeComponent = nativeComponent;
			nativeComponent.UserComponent = userComponent;
		}
		else if (_userClass.BaseClass is UserClass nextBaseClass)
		{
			nextBaseClass.UserConstructor.Construct(self, nextArgs);
		}

		_userFunction.UnsafeInvoke(variables);
	}

	private Variant[] EvaluateArgs(Variable[] variables)
	{
		int length = BaseCallArgumentList.Length;
		
		if (length == 0)
		{
			return [];
		}

		var args = new Variant[length];

		for (int i = 0; i < length; i++)
		{
			args[i] = BaseCallArgumentList[i].Evaluate(variables);
		}

		return args;
	}
}