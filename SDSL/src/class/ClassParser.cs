using SDSL.Expressions;
using SDSL.Native;

namespace SDSL;

public class ClassParser
{
	private enum OperatorOverload
	{
		Unary,
		Binary,
		Get,
		Set,
	}
	
	private readonly VariantAssembly _assembly;
	
	private TokenStream _stream;
	private UserClass _class;
	
	public ClassParser(VariantAssembly assembly)
	{
		_assembly = assembly;
	}

	public static void ParseDirectory(
		VariantAssembly assembly,
		string directory)
	{
		var parser = new ClassParser(assembly);
		
		foreach (string file in Directory.EnumerateFiles(
			directory, "*.sdsl", SearchOption.AllDirectories))
		{
			Token[] tokens;

			string sourceName = Path.GetRelativePath(directory, file);

			using (Tokenizer tokenizer = new Tokenizer(File.OpenText(file), sourceName))
			{
				tokens = tokenizer.Tokenize();
			}

			TokenStream stream = new TokenStream(tokens);
			
			parser.Parse(stream);
		}
	}

	public void Parse(TokenStream stream)
	{
		_stream = stream;
		
		while (!_stream.EndOfStream)
		{
			Token head = _stream.Read();

			switch (head.TokenType)
			{
			case TokenType.Class:
				ParseClass();
				break;
			case TokenType.Enum:
				ParseEnum();
				break;
			default:
				throw new ParserException(head,
					$"Got unexpected token {head.TokenType} in class definition.");
			}
		}

		_stream = null;
		_class = null;
	}

	private void ParseClass()
	{
		_class = CreateClass();

		ParseClassMembers();

		_class.UserConstructor ??= new UserConstructor(_class, null);
	}
	
	private UserClass CreateClass()
	{
		Token nameToken = _stream.Consume(TokenType.Identifier);
		string className = nameToken.Value.AsString();

		// Parse base class
		string prototypeBaseClass = _stream.TryConsume(TokenType.Colon)
			? _stream.ConsumeIdentifer()
			: null;
		
		var newClass = new UserClass(
			className,
			_assembly,
			prototypeBaseClass,
			nameToken.Location
		);

		if (!_assembly.Classes.TryAdd(className, newClass))
		{
			throw new ParserException(nameToken,
				$"Class with name {className} has already been defined.");
		}

		_assembly.UserClasses.Add(newClass);

		return newClass;
	}
	
	private void ParseClassMembers()
	{
		_stream.Consume(TokenType.OpenBrace);

		while (!_stream.EndOfStream)
		{
			Token head = _stream.Peek();
			
			if (head.TokenType == TokenType.CloseBrace)
			{
				break;
			}
			
			bool isStatic = false;
			
			if (head.TokenType == TokenType.Static)
			{
				_stream.Advance();
				head = _stream.Peek();
				
				isStatic = true;
			}
			
			switch (head.TokenType)
			{
			// Field definition
			case TokenType.Var:
				ParseField(isStatic);
				break;
			// Function declaration
			case TokenType.Func:
				ParseFunction(isStatic, false);
				break;
			case TokenType.Operator:
				if (isStatic)
				{
					throw new ParserException(head, $"Class {_class} : Operator overload cannot be static.");
				}
				
				ParseFunction(false, true);
				
				break;
			// Constant definition
			case TokenType.Const:
				if (isStatic)
				{
					throw new ParserException(_stream,
						$"Class {_class} : Static qualifier is disallowed for constant definition.");
				}
				
				ParseConstant();
				
				break;
			// Constructor definition
			case TokenType.New:
				if (isStatic)
				{
					throw new ParserException(_stream,
						$"Class {_class} : Static qualifier is disallowed for constructor definition.");
				}
				
				ParseConstructor();
				
				break;
			default:
				throw new ParserException(head,
					$"Class {_class} : Got unexpected token {head} in class definition.");
			}
		}

		_stream.Consume(TokenType.CloseBrace);
	}

	private void RegisterMemberName(string name)
	{
		if (!_class.MemberNames.Add(name))
		{
			throw new ParserException(_stream,
				$"Class {_class} : A duplicate member with name '{name}' has already been defined.");
		}
	}
	
	private void ParseField(bool isStatic)
	{
		// Consume var
		Token head = _stream.Read();

		var names = new List<string>();

		while (true)
		{
			string name = _stream.ConsumeIdentifer();

			RegisterMemberName(name);
			
			names.Add(name);

			Token next = _stream.Peek();

			// End at field type, expression or delimiter
			if (next.TokenType is TokenType.Colon or TokenType.Assign or TokenType.Semicolon)
			{
				break;
			}
			
			if (next.TokenType != TokenType.Comma)
			{
				throw new ParserException(_stream, $"Expected comma seperating names, got {next}.");
			}
			
			// Consume comma
			_stream.Advance();
		}

		string pValueClass = _stream.TryConsume(TokenType.Colon)
			? _stream.ConsumeIdentifer()
			: null;

		ArraySegment<Token> tokens = _stream.TryConsume(TokenType.Assign)
			? GetStatementTokens(TokenType.Semicolon)
			: ArraySegment<Token>.Empty;

		ConsumeTerminator();

		foreach (string name in names)
		{
			UserProperty property = isStatic
				? new UserStaticProperty(name, _class, pValueClass, head.Location, tokens)
				: new UserInstanceProperty(name, _class, pValueClass, head.Location, tokens);
		
			_class.LocalUserProperties.Add(property);
		}
	}
	
	private void ParseFunction(bool isStatic, bool isOperator)
	{
		Token head = _stream.Read();

		OperatorOverload overload = default;
		
		string name = isOperator
			? ParseOperatorName(out overload)
			: _stream.ConsumeIdentifer();

		RegisterMemberName(name);

		(FunctionSignature signature, Variant[] defaultValues) = ParseFunctionSignature(true);

		if (isOperator)
		{
			ValidateOperatorSignature(signature, overload);
		}

		ArraySegment<Token> tokens = GetFunctionBodyTokens();

		UserFunction function = new UserFunction(
			name,
			_class,
			isStatic,
			signature,
			defaultValues,
			head.Location,
			tokens
		);
		
		_class.LocalUserFunctions.Add(function);
	}

	private void ParseConstant()
	{
		// Consume const
		Token head = _stream.Read();

		var names = new List<string>();

		while (true)
		{
			string name = _stream.ConsumeIdentifer();

			RegisterMemberName(name);
			
			names.Add(name);

			// Consume always
			Token next = _stream.Read();

			if (next.TokenType == TokenType.Assign)
			{
				break;
			}

			if (next.TokenType != TokenType.Comma)
			{
				throw new ParserException(_stream, $"Expected comma seperating names, got {next}.");
			}
		}

		Expression expression = new ExpressionParser(_assembly, _class, null, 
			ExpressionParsingMode.Statement, _stream).Parse();
		
		ConsumeTerminator();

		if (!expression.IsConstantExpression())
		{
			throw new ParserException(head,
				$"Class {_class} : Constant(s) {string.Join(", ", names)} had non-constant expression {expression}.");
		}

		Variant value;
		
		try
		{
			value = expression.Evaluate(null);
		}
		catch (Exception ex)
		{
			throw new RuntimeException(head, 
				$"Class {_class} : Failed to initialize Constant(s) {string.Join(", ", names)}.\n  --> {ex.Message}", ex);
		}

		foreach (string name in names)
		{
			var constant = new Constant(
				name,
				_class,
				value
			);
		
			_class.LocalUserConstants.Add(constant);
		}
	}
	
	private void ParseConstructor()
	{
		if (_class.Constructor != null)
		{
			throw new ParserException(_stream,
				$"Class {_class} : A constructor has already been defined.");
		}

		Token head = _stream.Read();
		
		(FunctionSignature signature, Variant[] defaultValues) = ParseFunctionSignature(false);

		ArraySegment<Token> baseCallTokens = GetBaseCallTokens();

		ArraySegment<Token> bodyTokens = GetFunctionBodyTokens();

		UserFunction function = new UserFunction(
			"new",
			_class,
			false,
			signature,
			defaultValues,
			head.Location,
			bodyTokens
		);

		_class.UserConstructor = new UserConstructor(_class, function)
		{
			BaseCallTokens = baseCallTokens,
		};
	}

	private ArraySegment<Token> GetStatementTokens(TokenType endToken)
	{
		int position = _stream.Position;

		_stream.SkipStatement(endToken);

		int count = _stream.Position - position;
        
		return _stream.Tokens.Slice(position, count);
	}
	
	private (FunctionSignature, Variant[]) ParseFunctionSignature(bool allowReturnType)
	{
		_stream.Consume(TokenType.OpenParen);

		var argumentNames = new HashSet<string>();

		var argumentList = new List<FunctionArgument>();

		var defaultValueList = new List<Variant>();

		if (!_stream.TryConsume(TokenType.CloseParen))
		{
			while (!_stream.EndOfStream)
			{
				Token nameToken = _stream.Consume(TokenType.Identifier);
				string name = nameToken.Value.AsString();

				if (!argumentNames.Add(name))
				{
					throw new ParserException(nameToken,
						$"Class {_class} : Function argument '{name}' has already been defined.");
				}
			
				string pValueClass = _stream.TryConsume(TokenType.Colon) ? _stream.ConsumeIdentifer() : null;

				if (_stream.TryConsume(TokenType.Assign))
				{
					defaultValueList.Add(ParseDefaultValue());
				}
				else if (defaultValueList.Count != 0)
				{
					throw new ParserException(nameToken,
						$"Class {_class} : Default arguments must all come at the end of a function.");
				}
			
				var argument = new FunctionArgument(
					name,
					pValueClass,
					nameToken.Location
				);
				
				argumentList.Add(argument);
				
				if (_stream.Peek().TokenType == TokenType.CloseParen)
				{
					break;
				}

				_stream.Consume(TokenType.Comma);
			}
			
			_stream.Consume(TokenType.CloseParen);
		}

		string pReturnType = allowReturnType && _stream.TryConsume(TokenType.Arrow)
			? _stream.ConsumeIdentifer()
			: null;

		FunctionArgument[] arguments = argumentList.ToArray();

		Variant[] defaultValues = defaultValueList.ToArray();
		
		var signature = new FunctionSignature(
			arguments,
			arguments.Length - defaultValues.Length,
			arguments.Length,
			pReturnType
		);
		
		return (signature, defaultValues);
	}

	private Variant ParseDefaultValue()
	{
		Token head = _stream.Peek();
		
		Expression expression =
			new ExpressionParser(_assembly, _class, null, ExpressionParsingMode.Argument, _stream).Parse();

		if (!expression.IsConstantExpression())
		{
			throw new ParserException(head,
				"Default value expression must be constant evaluatable.");
		}

		try
		{
			return expression.Evaluate(null);
		}
		catch (Exception ex)
		{
			throw new ParserException(head,
				$"Failed to evaluate default value expression.\n --> {ex.Message}");
		}
	}
	
	private ArraySegment<Token> GetFunctionBodyTokens()
	{
		_stream.Consume(TokenType.OpenBrace);

		if (_stream.TryConsume(TokenType.CloseBrace))
		{
			return ArraySegment<Token>.Empty;
		}
        
		int position = _stream.Position;
        
		_stream.SkipBlock();
        
		int count = _stream.Position - position;

		_stream.Consume(TokenType.CloseBrace);
        
		return _stream.Tokens.Slice(position, count);
	}

	private ArraySegment<Token> GetBaseCallTokens()
	{
		if (!_stream.TryConsume(TokenType.Colon))
		{
			return ArraySegment<Token>.Empty;
		}

		_stream.Consume(TokenType.Base);

		return GetStatementTokens(TokenType.OpenBrace);
	}

	private string ParseOperatorName(out OperatorOverload overload)
	{
		Token head = _stream.Read();

		overload = OperatorOverload.Binary;

		switch (head.TokenType)
		{
		case TokenType.Power:
			return "**";
		case TokenType.Multiply:
			return "*";
		case TokenType.Divide:
			return "/";
		case TokenType.Modulo:
			return "%";
		case TokenType.Add:
			return "+";
		case TokenType.Subtract:
			return "-";
		case TokenType.ShiftLeft:
			return "<<";
		case TokenType.ShiftRight:
			return ">>";
		case TokenType.ShiftRightU:
			return ">>>";
		case TokenType.And:
			return "&";
		case TokenType.Xor:
			return "^";
		case TokenType.Or:
			return "|";
		case TokenType.Identifier:
			string name = head.Value.AsString();

			switch (name)
			{
			// Do not limit args for get or set function as they can take a variable number of arguments
			case "get":
				overload = OperatorOverload.Get;
				return IndexerExpression.GetOverloadName;
			case "set":
				// Must take at least 1 argument
				overload = OperatorOverload.Set;
				return IndexerExpression.SetOverloadName;
			}

			if (name != "u")
			{
				throw new ParserException(head,
					$"Class {_class} : Expected operator name get, set, u+ or u-, got {name}.");
			}

			head = _stream.Read();

			// Unary operator takes no arguments (self is operand)
			overload = OperatorOverload.Unary;

			return head.TokenType switch
			{
				TokenType.Add      => "u+",
				TokenType.Subtract => "u-",
				_ => throw new ParserException(head,
					$"Class {_class} : Expected operator name u+ or u-, got {name}{head}."),
			};
		default:
			throw new ParserException(head,
				$"Class {_class} : Cannot overload {head.TokenType}.");
		}
	}

	private void ValidateOperatorSignature(FunctionSignature signature, OperatorOverload overload)
	{
		int args = signature.Arguments.Length;

		switch (overload)
		{
		case OperatorOverload.Unary:
			if (args != 0)
			{
				throw new ParserException(_stream,
					$"Class {_class} : Unary operator overload must take exactly 0 arguments, got {args}.");
			}
			break;
		case OperatorOverload.Binary:
			if (args != 1)
			{
				throw new ParserException(_stream,
					$"Class {_class} : Binary operator overload must take exactly 1 argument, got {args}.");
			}
			break;
		// Any number of arguments is fine
		case OperatorOverload.Get:
			break;
		// Minimum of 1 (for value)
		case OperatorOverload.Set:
			if (args < 1)
			{
				throw new ParserException(_stream,
					$"Class {_class} : Set operator overload must take 1 or more arguments, got {args}.");
			}
			break;
		default:
			throw new InvalidOperationException($"Unrecognised overload type {overload}.");
		}
	}

	private void ParseEnum()
	{
		_class = CreateClass();

		ParseEnumMembers();
	}

	private void ParseEnumMembers()
	{
		const string NamesName = "Names";
		const string ValuesName = "Values";
		const string EnumSizeName = "EnumSize";
		
		_stream.Consume(TokenType.OpenBrace);
		
		var nameList = new List<string>();
		var valueList = new List<double>();

		RegisterMemberName(NamesName);
		RegisterMemberName(ValuesName);
		RegisterMemberName(EnumSizeName);

		if (!_stream.TryConsume(TokenType.CloseBrace))
		{
			double lastValue = -1;
		
			while (!_stream.EndOfStream)
			{
				Token nameToken = _stream.Consume(TokenType.Identifier);
				string name = nameToken.Value.AsString();

				if (name is NamesName or ValuesName or EnumSizeName)
				{
					throw new ParserException(nameToken,
						$"Enum value name '{name}' is invalid as it is a reserved name.");
				}

				RegisterMemberName(name);
			
				double value;
			
				if (_stream.TryConsume(TokenType.Assign))
				{
					value = lastValue = GetEnumValue();
				}
				else
				{
					value = ++lastValue;
				}
				
				var constant = new Constant(name, _class, value);
			
				_class.LocalUserConstants.Add(constant);
				
				nameList.Add(name);
				valueList.Add(value);
			
				if (_stream.Peek().TokenType == TokenType.CloseBrace)
				{
					break;
				}

				_stream.Consume(TokenType.Comma);
			
				// Allow trailing comma
				if (_stream.Peek().TokenType == TokenType.CloseBrace)
				{
					break;
				}
			}
		
			_stream.Consume(TokenType.CloseBrace);
		}

		_class.CreateConstant(NamesName, new PackedStringArray([..nameList]));
		_class.CreateConstant(ValuesName, new PackedNumberArray([..valueList]));
		_class.CreateConstant(EnumSizeName, nameList.Count);
	}

	private double GetEnumValue()
	{
		Token head = _stream.Peek();
				
		Expression expression = new ExpressionParser(_assembly, _class, null,
			ExpressionParsingMode.Argument, _stream).Parse();

		if (!expression.IsConstantExpression())
		{
			throw new ParserException(head,
				"Enum value had a non-constant expression.");
		}

		Variant result;
		
		try
		{
			result = expression.Evaluate(null);
		}
		catch (Exception ex)
		{
			throw new ParserException(head,
				$"Failed to evaluate enum expression.\n --> {ex.Message}");
		}

		if (result.VariantType != VariantType.Number)
		{
			throw new ParserException(head,
				$"Enum value must be a Number, got {result.Class}.");
		}

		return result.AsDouble();
	}
	
	private void ConsumeTerminator()
	{
		_stream.Consume(TokenType.Semicolon);
	}
}