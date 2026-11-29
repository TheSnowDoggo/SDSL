using SDSL.Native;
using SDSL.Statements;

namespace SDSL;

public class UserFunction
	: Function
	, ISourceLocated
{
	private readonly Variant[] _defaultValues;
	private readonly SourceLocation _location;
	
	private Statement[] _statements;
	private int _variableCount;
	private ArraySegment<Token> _tokens;
	
	public UserFunction(
		string name,
		VariantClass parentClass,
		bool isStatic,
		FunctionSignature signature,
		Variant[] defaultValues,
		SourceLocation location,
		ArraySegment<Token> tokens)
	: base(name, parentClass, isStatic, signature)
	{
		_defaultValues = defaultValues;
		_location = location;
		_tokens = tokens;
	}

	public SourceLocation Location => _location;

	public ArraySegment<Token> Tokens => _tokens;
	
	protected override Variant _Invoke(Variant self, Variant[] args)
	{
		return UnsafeInvoke(InitializeVariables(self, args));
	}
	
	public Variable[] InitializeVariables(Variant self, Variant[] callerArgs)
	{
		if (_variableCount == 0)
		{
			return [];
		}
		
		var variables = new Variable[_variableCount];
		
		int variableIndex = 0;
		
		if (!IsStatic)
		{
			variables[variableIndex++] = new Variable(LocalClass, self);
		}

		FunctionArgument[] arguments = Signature.Arguments;

		int i = 0;
		
		for (; i < callerArgs.Length; i++)
		{
			variables[variableIndex++] = new Variable(arguments[i].ValueClass, callerArgs[i]);
		}

		int defaultValueIndex = 0;

		for (; i < arguments.Length; i++)
		{
			variables[variableIndex++] = new Variable(arguments[i].ValueClass, _defaultValues[defaultValueIndex++]);
		}

		return variables;
	}

	public Variant UnsafeInvoke(Variable[] variables)
	{
		for (int i = 0; i < _statements.Length; i++)
		{
			Statement statement = _statements[i];

			ReturnValue returnValue = statement.Invoke(variables);

			switch (returnValue.ReturnValueType)
			{
			case ReturnValueType.None:
				break;
			case ReturnValueType.Return:
				if (!returnValue.Value.IsAssignableTo(Signature.ReturnType))
				{
					throw new RuntimeException(statement,
						$"Function {FullName} expected return type {Signature.ReturnType}, but tried to return {returnValue.Value.Class}.");
				}
                
				return returnValue.Value;
			default:
				throw new RuntimeException(statement,
					$"Function {FullName} got invalid return value type: {returnValue.ReturnValueType}.");
			}
		}
		
		if (Signature.ReturnType == null || Signature.ReturnType == NilClass.Class)
		{
			return Variant.Nil;
		}
        
		throw new RuntimeException(Location,
			$"Function {FullName} expected return type {Signature.ReturnType}, but function ended before returning.");
	}

	public void SetupStatements(
		Statement[] statements,
		int variableCount)
	{
		_statements = statements;
		_variableCount = variableCount;
		_tokens = ArraySegment<Token>.Empty;
	}
}