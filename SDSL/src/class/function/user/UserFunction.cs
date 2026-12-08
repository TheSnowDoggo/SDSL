using SDSL.Native;
using SDSL.Statements;

namespace SDSL;

public class UserFunction
	: Function
{
	private readonly Variant[] _defaultValueArray;
	
	private Statement[] _statementBlock;
	private int _variableLength;
	private ArraySegment<Token> _tokenBody;
	
	public UserFunction(
		string name,
		VariantClass parentClass,
		bool isStatic,
		FunctionSignature signature,
		Variant[] defaultValueArray,
		SourceLocation location,
		ArraySegment<Token> tokenBody)
	: base(
		name,
		parentClass,
		isStatic,
		signature,
		location
	)
	{
		_defaultValueArray = defaultValueArray;
		_tokenBody = tokenBody;
	}

	public ArraySegment<Token> TokenBody => _tokenBody;
	
	protected override Variant _Invoke(Variant self, Variant[] args)
	{
		return UnsafeInvoke(InitializeVariables(self, args));
	}
	
	public Variable[] InitializeVariables(Variant self, Variant[] callerArgs)
	{
		if (_variableLength == 0)
		{
			return [];
		}
		
		var variables = new Variable[_variableLength];
		
		int variableIndex = 0;
		
		if (!IsStatic)
		{
			variables[variableIndex++] = new Variable(ParentClass, self);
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
			variables[variableIndex++] = new Variable(arguments[i].ValueClass, _defaultValueArray[defaultValueIndex++]);
		}

		return variables;
	}

	public Variant UnsafeInvoke(Variable[] variables)
	{
		for (int i = 0; i < _statementBlock.Length; i++)
		{
			Statement statement = _statementBlock[i];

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
		
		if (Signature.ReturnType is null
		    || Signature.ReturnType == NilClass.Class)
		{
			return Variant.Nil;
		}
        
		throw new RuntimeException(Location,
			$"Function {FullName} expected return type {Signature.ReturnType}, but function ended before returning.");
	}

	public void SetupStatements(
		Statement[] statementBlock,
		int variableLength)
	{
		_statementBlock = statementBlock;
		_variableLength = variableLength;
		_tokenBody = ArraySegment<Token>.Empty;
	}
}