using System.Diagnostics.CodeAnalysis;
using SDSL.Native;

namespace SDSL.Expressions;

public class ExpressionParser
{
	private readonly Stack<Token> _operatorStack = [];
	private readonly Stack<Expression> _expressionStack = [];
	
	private readonly VariantAssembly _assembly;
    
    private VariantClass _class;
    private FunctionParser _functionParser;
    private TokenStream _stream;

    private ExpressionParsingMode _parsingMode;
    
    private int _bracketDepth;
    private int _startPosition;
    
    public ExpressionParser(VariantAssembly assembly)
    {
	    _assembly = assembly;
    }

    public void SetClassContext(
	    VariantClass variantClass,
	    [AllowNull] FunctionParser functionParser = null)
    {
	    _class = variantClass;
	    _functionParser = functionParser;
    }

    public void SetStreamContext(
	    TokenStream stream)
    {
	    _stream = stream;
    }

    public void ClearContext()
    {
	    _class = null;
	    _functionParser = null;
	    _stream = null;
    }

    public Expression Parse(ExpressionParsingMode parsingMode)
    {
	    _parsingMode = parsingMode;

	    _startPosition = _stream.Position;

	    ParseExpressions();
	    
	    int count = _expressionStack.Count;

	    if (count == 0)
	    {
		    throw new ParserException(_stream, "Expression was empty.");
	    }

	    if (count > 1)
	    {
		    throw new ParserException(_stream,
			    $"Expression stack contained multiple items: [{string.Join(", ", _expressionStack)}]");
	    }
	    
	    _operatorStack.Clear();
	    
	    _bracketDepth = 0;

	    return _expressionStack.Pop();
    }

    public Expression[] ParseFullArgumentList()
    {
	    _stream.Consume(TokenType.OpenParen);

	    return GetParsedArgumentList(TokenType.CloseParen);
    }
    
    private static bool IsCallable(Token token)
    {
	    return token.TokenType
		    is TokenType.Identifier
		    or TokenType.Literal
		    or TokenType.CloseParen
		    or TokenType.CloseBrace
		    or TokenType.CloseSquare;
    }
    
    private static bool IsOperand(Token token)
    {
	    return token.TokenType
		    is TokenType.CloseParen
		    or TokenType.CloseBrace
		    or TokenType.CloseSquare
		    or TokenType.Identifier
		    or TokenType.Literal;
    }

    private static bool ShouldFlush(
	    Token token,
	    int precedence,
	    Token other)
    {
	    if (other.TokenType == TokenType.OpenParen)
	    {
		    return false;
	    }
        
	    int otherPrecedence = GlobalMaps.PrecedenceMap[other.TokenType];

	    if (precedence < otherPrecedence)
	    {
		    return true;
	    }

	    if (precedence > otherPrecedence)
	    {
		    return false;
	    }

	    // If both operators are right associative and the precedence is the same, do not flush.
	    if (GlobalMaps.RightAssociativeSet.Contains(token.TokenType)
	        && GlobalMaps.RightAssociativeSet.Contains(other.TokenType))
	    {
		    return false;
	    }

	    return true;
    }
    
    private void ParseExpressions()
    {
	    while (!_stream.EndOfStream)
	    {
		    Token token = _stream.Peek();

		    if (ShouldExit(token))
		    {
			    break;
		    }
		    
		    _stream.Advance();
            
		    switch (token.TokenType)
		    {
		    case TokenType.OpenParen:
			    ParseOpenParen(token);
			    break;
		    case TokenType.CloseParen:
			    ParseCloseParen(token);
			    break;
		    case TokenType.Identifier:
			    ParseIdentifer(token);
			    break;
		    case TokenType.Literal:
			    PushExpression(new ValueExpression(token.Value));
			    break;
		    case TokenType.Dot:
			    ParseMemberExpression(token);
			    break;
		    case TokenType.New:
			    ParseConstructor();
			    break;
		    case TokenType.OpenSquare:
			    ParseOpenSquare(token);
			    break;
		    case TokenType.OpenBrace:
			    ParseMapExpression();
			    break;
		    case TokenType.Base:
			    ParseBaseExpression();
			    break;
		    case TokenType.Typeof:
			    ParseTypeofExpression();
			    break;
		    default:
			    PushOperator(token);
			    break;
		    }
	    }
	    
	    FlushAll();
    }
    
    private bool ShouldExit(Token token)
    {
	    return _parsingMode switch
	    {
		    ExpressionParsingMode.Statement 
			    => token.TokenType is TokenType.Semicolon
				       or TokenType.CloseBrace,
		    ExpressionParsingMode.Argument 
			    => token.TokenType is TokenType.Comma
				       or TokenType.CloseSquare
				       or TokenType.CloseBrace
				       or TokenType.Colon
			       || (_bracketDepth == 0 && token.TokenType is TokenType.CloseParen),
		    ExpressionParsingMode.Condition
			    => token.TokenType is TokenType.OpenBrace,
		    _ => throw new InvalidOperationException(
			    $"Had invalid parsing mode: {_parsingMode}."),
	    };
    }
    
    private void ParseOpenParen(Token token)
    {
        // Check for function call
        if (_stream.Position > 1 && IsCallable(_stream[_stream.Position - 2]))
        {
            ParseInvokeExpression(token);
        }
        else
        {
            _operatorStack.Push(token);
            _bracketDepth++;
        }
    }

    private void ParseInvokeExpression(Token token)
    {
        FlushPrecedence(GlobalMaps.MaxPrecedence);
        
        PopUnary(token, out Expression expression);

        Expression[] argumentList = GetParsedArgumentList(TokenType.CloseParen);
        
        if (expression is IMemberFunctionExpression functionExpression)
        {
	        PushExpression(new MemberInvokeExpression(functionExpression, argumentList));
        }
        else
        {
	        PushExpression(new StaticInvokeExpression(expression, argumentList));
        }
    }

    private Expression[] GetParsedArgumentList(TokenType closeType, bool allowTrailingComma = false)
    {
        if (_stream.TryConsume(closeType))
        {
            return [];
        }

        var subParser = new ExpressionParser(_assembly);
        
		subParser.SetClassContext(_class, _functionParser);
		subParser.SetStreamContext(_stream);
        
        var arguments = new List<Expression>();
        
        while (!_stream.EndOfStream)
        {
            arguments.Add(subParser.Parse(ExpressionParsingMode.Argument));

            if (_stream.Peek().TokenType == closeType)
            {
                break;
            }

            _stream.Consume(TokenType.Comma);

            if (allowTrailingComma && _stream.Peek().TokenType == closeType)
            {
                break;
            }
        }

        _stream.Consume(closeType);

        return arguments.ToArray();
    }

    private void ParseCloseParen(Token token)
    {
        if (_bracketDepth == 0)
        {
            throw new ParserException(token, "No matching open parenthesis found for close parenthesis.");
        }

        while (_operatorStack.TryPeek(out Token peek)
               && peek.TokenType != TokenType.OpenParen)
        {
            TransferOperator();
        }

        // We should be able to safely pop from the bracket depth check
        _operatorStack.Pop();

        _bracketDepth--;
    }
    
    private void ParseIdentifer(Token token)
    {
        string identifer = token.Value.AsString();

        // Local ref OR Implicit Static or Instance Member ref
        if (!_stream.TryPeek(out Token next))
        {
            ParseLocalIdentifier(identifer);
            return;
        }

        switch (next.TokenType)
        {
        // Implicit Static Function/Field ref OR Local Variable
        case TokenType.Dot:
            ParseStaticClassMember(identifer);
            break;
        // Local Variable
        default:
            ParseLocalIdentifier(identifer);
            break;
        }
    }
    
    private void AddStaticMemberReference(VariantClass variantClass, string memberName)
    {
        if (variantClass.FunctionMap.TryGetValue(memberName, out Function function))
        {
            if (!function.IsStatic)
            {
                throw new ParserException(_stream,
                    $"Cannot reference member function '{function.FullName}' in a static context.");
            }
            
            PushExpression(new ValueExpression(function));

            return;
        }

        if (variantClass.PropertyMap.TryGetValue(memberName, out Property property))
        {
	        if (!property.IsStatic)
	        {
		        throw new ParserException(_stream,
			        $"Cannot reference member property '{property.FullName}' in a static context.");
	        }
	        
	        PushExpression(new StaticPropertyExpression(property));
	        
	        return;
        }

        if (variantClass.ConstantMap.TryGetValue(memberName, out Constant constant))
        {
            PushExpression(new ValueExpression(constant.Value));
            
            return;
        }

        throw new ParserException(_stream,
            $"Class {variantClass} does not contain member '{memberName}'.");
    }
    
    private void ParseStaticClassMember(string className)
    {
        if (!_assembly.Classes.ContainsKey(className))
        {
            ParseLocalIdentifier(className);
            return;
        }

        VariantClass variantClass = _assembly.UserGetClass(_stream.Location, className);
        
        // Consume dot
        _stream.Read();
        
        string memberName = _stream.ConsumeIdentifer();
        
        AddStaticMemberReference(variantClass, memberName);
    }
    
    private bool TryAddImplicitReference(
        VariantClass variantClass,
        string identifier,
        bool isStatic)
    {
        if (variantClass.FunctionMap.TryGetValue(identifier,
            out Function function))
        {
            if (function.IsStatic)
            {
                // Implicit Class.static_function
                PushExpression(new ValueExpression(function));
            }
            else
            {
                if (isStatic)
                {
                    throw new ParserException(_stream,
                        $"Cannot reference instance function '{identifier}' in a static context.");
                }
                
                // Implicit self.instance_function
                PushExpression(new FixedInstanceFunctionExpression(function));
            }
            
            return true;
        }

        if (variantClass.PropertyMap.TryGetValue(identifier,
            out Property property))
        {
            if (property.IsStatic)
            {
                // Implicit Class.static_field
                PushExpression(new StaticPropertyExpression(property));
            }
            else
            {
                if (isStatic)
                {
                    throw new ParserException(_stream,
                        $"Cannot reference member field '{identifier}' in a static context.");
                }
                
                // Implicit self.instance_field
                PushExpression(new FixedInstancePropertyExpression(property));
            }
            
            return true;
        }

        if (variantClass.ConstantMap.TryGetValue(identifier, out Constant constant))
        {
            PushExpression(new ValueExpression(constant.Value));
            
            return true;
        }

        return false;
    }

    private void ParseLocalIdentifier(string identifier)
    {
        // Checks are in order of shadowing priority

        bool isStatic = _functionParser == null || _functionParser.Function.IsStatic;
        
        // Is local variable?
        if (_functionParser != null
            && _functionParser.Allocator.TryGetVariableLocation(identifier, out int location))
        {
	        LocalRefExpression localRef = !isStatic && location == 0
		        ? LocalRefExpression.Self
		        : new LocalRefExpression(location, identifier);
	        
            PushExpression(localRef);
            
            return;
        }

        // Implicit references in containing class
        if (TryAddImplicitReference(_class, identifier, isStatic))
        {
            return;
        }

        // Implicit global references are always static
        if (TryAddImplicitReference(GlobalClass.Class, identifier, true))
        {
	        return;
        }

        throw new ParserException(_stream,
            $"No local/global variable, member or class with name '{identifier}' found.");
    }

    private void ParseMemberExpression(Token token)
    {
        FlushPrecedence(GlobalMaps.MaxPrecedence);
        
        PopUnary(token, out Expression selfExpression);

        string identifier = _stream.ConsumeIdentifer();

        if (selfExpression != LocalRefExpression.Self)
        {
	        PushExpression(new MemberExpression(selfExpression, identifier));
	        return;
        }

        // Create a faster fixed instance member expression when an explicit self is used
        if (!TryAddImplicitReference(_class, identifier, false))
        {
	        throw new ParserException(_stream,
		        $"No local member with name '{identifier}' found.");
        }
    }

    private void ParseConstructor()
    {
	    Token classNameToken = _stream.Consume(TokenType.Identifier);
        string className = classNameToken.Value.AsString();

        VariantClass variantClass = _assembly.UserGetClass(classNameToken.Location, className);

        if (variantClass.Constructor == null)
        {
	        throw new ParserException(classNameToken,
		        $"Failed to create constructor call : Class {className} is not a constructable type.");
        }

        _stream.Consume(TokenType.OpenParen);

        Expression[] argumentList = GetParsedArgumentList(TokenType.CloseParen);

        var expression = new ConstructorExpression(
	        variantClass,
	        argumentList
        );
        
        PushExpression(expression);
    }

    private void ParseOpenSquare(Token token)
    {
        // Check for function call
        if (_stream.Position > 1 && IsCallable(_stream[_stream.Position - 2]))
        {
            ParseIndexExpression(token);
        }
        else
        {
            ParseArrayExpression();
        }
    }

    private void ParseIndexExpression(Token token)
    {
        FlushPrecedence(GlobalMaps.MaxPrecedence);
        
        PopUnary(token, out Expression selfExpression);
        
        Expression[] argumentList = GetParsedArgumentList(TokenType.CloseSquare);

        var expression = new IndexerExpression(
	        argumentList,
	        selfExpression
        );
        
        PushExpression(expression);
    }

    private void ParseArrayExpression()
    {
        Expression[] itemExpressions = GetParsedArgumentList(TokenType.CloseSquare, allowTrailingComma: true);
        
        PushExpression(new ArrayExpression(itemExpressions));
    }

    private Dictionary<Expression, Expression> GetParsedExpressionMap()
    {
        if (_stream.TryConsume(TokenType.CloseBrace))
        {
            return [];
        }

        var subParser = new ExpressionParser(_assembly);
        
        subParser.SetClassContext(_class, _functionParser);
        subParser.SetStreamContext(_stream);

        var itemMap = new Dictionary<Expression, Expression>();
        
        while (!_stream.EndOfStream)
        {
            Expression key = subParser.Parse(ExpressionParsingMode.Argument);
            
            _stream.Consume(TokenType.Colon);
            
            Expression value = subParser.Parse(ExpressionParsingMode.Argument);
            
            // this should not fail as each expression is unique
            itemMap.Add(key, value);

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

        return itemMap;
    }

    private void ParseMapExpression()
    {
        Dictionary<Expression, Expression> itemExpressions = GetParsedExpressionMap();
        
        PushExpression(new MapExpression(itemExpressions));
    }

    private void ParseBaseExpression()
    {
	    if (_functionParser == null || _functionParser.Function.IsStatic)
	    {
		    throw new ParserException(_stream, "Cannot call base function in static context.");
	    }

	    VariantClass baseClass = _class.BaseClass;
	    
	    if (baseClass == null)
	    {
		    throw new ParserException(_stream, "Cannot call base function as class has no base class.");
	    }
	    
	    FlushPrecedence(GlobalMaps.MaxPrecedence);

	    _stream.Consume(TokenType.Dot);

	    Token nameToken = _stream.Consume(TokenType.Identifier);
	    string name = nameToken.Value.AsString();

	    if (!baseClass.FunctionMap.TryGetValue(name, out Function function))
	    {
		    throw new ParserException(nameToken,
			    $"Base class {baseClass} does not contain function '{name}'.");
	    }

	    if (function.IsStatic)
	    {
		    throw new ParserException(nameToken,
			    $"Cannot base call static function {function.FullName}.");
	    }

	    _stream.Consume(TokenType.OpenParen);

	    Expression[] argumentList = GetParsedArgumentList(TokenType.CloseParen);

	    var expression = new MemberInvokeExpression(
		    new FixedInstanceFunctionExpression(function),
		    argumentList
	    );
	    
	    PushExpression(expression);
    }

    private void ParseTypeofExpression()
    {
	    _stream.Consume(TokenType.OpenParen);

	    Token nameToken = _stream.Consume(TokenType.Identifier);

	    VariantClass variantClass = _assembly.UserGetClass(
		    nameToken.Location,
		    nameToken.Value.AsString()
		);

	    _stream.Consume(TokenType.CloseParen);

	    PushExpression(new ValueExpression(variantClass));
    }
    
    private void TransferOperator()
    {
        Token token = _operatorStack.Pop();

        switch (token.TokenType)
        {
            // Arithmetic
            case TokenType.Power:
            case TokenType.Multiply:
            case TokenType.Divide:
            case TokenType.IDivide:
            case TokenType.Modulo:
            case TokenType.Add:
            case TokenType.Subtract:
            case TokenType.ShiftLeft:
            case TokenType.ShiftRight:
            case TokenType.ShiftRightU:
            case TokenType.And:
            case TokenType.Xor:
            case TokenType.Or:
	            PopBinary(token, out Expression x, out Expression y);
	            
	            PushExpression(new ArithmeticExpression(token.TokenType, x, y));
                break;
            // Compound Arithmetic
            case TokenType.PowerAssign:
            case TokenType.MultiplyAssign:
            case TokenType.DivideAssign:
            case TokenType.IDivideAssign:
            case TokenType.ModuloAssign:
            case TokenType.AddAssign:
            case TokenType.SubtractAssign:
            case TokenType.ShiftLeftAssign:
            case TokenType.ShiftRightAssign:
            case TokenType.ShiftRightUAssign:
            case TokenType.AndAssign:
            case TokenType.XorAssign:
            case TokenType.OrAssign:
	            PopBinary(token, out x, out y);

	            if (!x.GetType().IsAssignableTo(typeof(AssignableExpression)))
	            {
		            throw new ParserException(token,
			            $"Compound operator {token.TokenType} expected left-hand side to be assignable, got {x}.");
	            }
        
	            PushExpression(new CompoundArithmeticExpression(token.TokenType, (AssignableExpression)x, y));
                break;
            // Comparison
            case TokenType.LessThan:
            case TokenType.GreaterThan:
            case TokenType.LessThanOrEqual:
            case TokenType.GreaterThanOrEqual:
            case TokenType.Equal:
            case TokenType.NotEqual:
	            PopBinary(token, out x, out y);
        
	            PushExpression(new ComparisonExpression(token.TokenType, x, y));
                break;
            // Unary
            case TokenType.Minus:
            case TokenType.Plus:
            case TokenType.Not:
	            PopUnary(token, out x);
        
	            PushExpression(new UnaryExpression(token.TokenType, x));
                break;
            // Other
            case TokenType.Assign:
	            PopBinary(token, out x, out y);

	            if (!x.GetType().IsAssignableTo(typeof(AssignableExpression)))
	            {
		            throw new ParserException(token,
			            $"Assignment expected left-hand side to be assignable, got {x}.");
	            }

	            PushExpression(new AssignExpression((AssignableExpression)x, y));
                break;
            case TokenType.ConditionalAnd:
	            PopBinary(token, out x, out y);

	            PushExpression(new ConditionalAndExpression(x, y));
                break;
            case TokenType.ConditionalOr:
	            PopBinary(token, out x, out y);

	            PushExpression(new ConditionalOrExpression(x, y));
                break;
            default:
                throw new ParserException(token,
                    $"Cannot create expression for operator {token.TokenType}.");
        }
    }
    
    private void PopUnary(
        Token token,
        out Expression operand)
    {
        if (_expressionStack.Count < 1)
        {
            throw new ParserException(token,
                $"{token.TokenType} expected 1 operand, got {_expressionStack.Count}.");
        }
        
        operand = _expressionStack.Pop();
    }
    
    private void PopBinary(
        Token token,
        out Expression left,
        out Expression right)
    {
        if (_expressionStack.Count < 2)
        {
            throw new ParserException(token,
                $"{token.TokenType} expected 2 operands, got {_expressionStack.Count}.");
        }
        
        right = _expressionStack.Pop();
        left  = _expressionStack.Pop();
    }

    private void PushExpression(Expression expression)
    {
	    // Constant evaluation optimisation
	    if (expression.IsConstantExpression() && expression is not ValueExpression)
	    {
		    expression = new ValueExpression(expression.Evaluate(null));
	    }
        
	    _expressionStack.Push(expression);
    }
    
    private void PushOperator(Token token)
    {
	    // Try convert to an associated unary operator (such as for subtract/minus)
	    if (GlobalMaps.UnaryMap.TryGetValue(token.TokenType, out TokenType unaryType)
	        && (_stream.Position - 1 == _startPosition || !IsOperand(_stream[_stream.Position - 2])))
	    {
		    token.TokenType = unaryType;
	    }
        
	    // Most likely occurs from reading past the expression when a semicolon is missed
	    if (!GlobalMaps.PrecedenceMap.TryGetValue(token.TokenType, out int precedence))
	    {
		    throw new ParserException(_stream, 
			    $"Expected operator, got {token.TokenType}. Did you miss a semicolon?");
	    }
        
	    while (_operatorStack.TryPeek(out Token other) 
	           && ShouldFlush(token, precedence, other))
	    {
		    TransferOperator();
	    }
        
	    _operatorStack.Push(token);
    }
    
    private void FlushPrecedence(int precedence)
    {
	    while (_operatorStack.TryPeek(out Token other)
	           && other.TokenType != TokenType.OpenParen
	           && GlobalMaps.PrecedenceMap[other.TokenType] >= precedence)
	    {
		    TransferOperator();
	    }
    }
    
    private void FlushAll()
    {
	    while (_operatorStack.TryPeek(out Token token))
	    {
		    if (token.TokenType is TokenType.OpenParen)
		    {
			    throw new ParserException(token,
				    "Tried to flush open parenthesis without matching close parenthesis.");
		    }
            
		    TransferOperator();
	    }
    }
}