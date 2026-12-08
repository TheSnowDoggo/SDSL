using System.Collections.Frozen;
using SDSL.Expressions;
using SDSL.Statements;

namespace SDSL;

public class FunctionParser
{
	public const string SelfParameter = "self";
	
	private readonly VariableAllocator _allocator = new VariableAllocator();
	
	private readonly VariantAssembly _assembly;
	private readonly ExpressionParser _expressionParser;
	
	private UserFunction _function;
	private TokenStream _stream;
	
	public FunctionParser(VariantAssembly assembly)
	{
		_assembly = assembly;
		_expressionParser = new ExpressionParser(assembly);
	}

	public VariableAllocator Allocator => _allocator;

	public UserFunction Function => _function;
	
	public void Parse(UserFunction function)
	{
		SetFunction(function);
		
		DefineParameters();

		ParseStatements();

		ClearContext();
	}
	
	public void SetFunction(UserFunction function)
	{
		_function = function;
		
		_stream = new TokenStream(function.TokenBody);
		
		_expressionParser.SetClassContext(function.ParentClass, this);
		_expressionParser.SetStreamContext(_stream);
		
		_allocator.SetStreamContext(_stream);
	}
	
	public void DefineParameters()
	{
		_allocator.OpenScope();
		
		if (!_function.IsStatic)
		{
			_allocator.DefineVariable(SelfParameter);
		}
		
		FunctionArgument[] arguments = _function.Signature.Arguments;

		for (int i = 0; i < arguments.Length; i++)
		{
			_allocator.DefineVariable(arguments[i].Name);
		}
	}

	public void ParseStatements()
	{
		List<Statement> statementList = [];
        
		while (!_stream.EndOfStream)
		{
			statementList.Add(ParseStatement());
		}

		Statement[] statmentBlock = statementList.ToArray();

		_function.SetupStatements(statmentBlock, _allocator.VariableLength);
	}

	public void ClearContext()
	{
		_expressionParser.ClearContext();
		_allocator.ClearContext();

		_function = null;
		_stream   = null;
	}

	private Statement ParseStatement()
	{
		Token head = _stream.Peek();

		return head.TokenType switch
		{
			TokenType.Var
				=> ParseDefineStatement(),
			TokenType.Identifier or TokenType.New or TokenType.Base
				=> ParseExpressionStatement(),
			TokenType.Return
				=> ParseReturnStatement(),
			TokenType.OpenBrace
				=> ParseBlockStatement(),
			TokenType.If
				=> ParseIfStatement(),
			TokenType.While
				=> ParseWhileStatement(),
			TokenType.Break
				=> ParseControlStatement(ReturnValue.Break),
			TokenType.Continue
				=> ParseControlStatement(ReturnValue.Continue),
			TokenType.For
				=> ParseForStatement(),
			TokenType.Switch
				=> ParseSwitchStatement(),
			_ => throw new ParserException(head.Location, $"Got unexpected token {head.TokenType} parsing statement."),
		};
	}

	private DefineStatement ParseDefineStatement()
	{
		// Consume var
		Token varToken = _stream.Read();

		string variableName = _stream.ConsumeIdentifer();
		
		VariantClass variantClass;
		Expression expression;
		
		if (_stream.TryConsume(TokenType.TypeAssign))
		{
			variantClass = IncompleteClass.Implicit;
			expression = _expressionParser.Parse(ExpressionParsingMode.Statement);
		}
		else
		{
			variantClass = ParseTypeAnnotation();

			if (_stream.TryConsume(TokenType.Assign))
			{
				expression = _expressionParser.Parse(ExpressionParsingMode.Statement);
			}
			else
			{
				expression = new ValueExpression(VariantClass.GetDefaultValue(variantClass));
			}
		}

		// define variable after parsing expression to avoid self reference
		
		int variableIndex = _allocator.DefineVariable(variableName);
		
		ConsumeTerminator();

		return new DefineStatement(
			varToken.Location,
			new VariableInfo(
				variableName,
				variantClass,
				variableIndex
			),
			expression
		);
	}
	
	private ExpressionStatement ParseExpressionStatement()
	{
		// Do not consume, part of expression
		Token firstToken = _stream.Peek();

		Expression expression = _expressionParser.Parse(ExpressionParsingMode.Statement);
		
		ConsumeTerminator();

		return new ExpressionStatement(
			firstToken.Location,
			expression
		);
	}

	private ReturnStatement ParseReturnStatement()
	{
		// Consume return
		Token returnToken = _stream.Read();

		if (_stream.TryConsume(TokenType.Semicolon))
		{
			return new ReturnStatement(returnToken.Location, ValueExpression.Nil);
		}

		Expression expression = _expressionParser.Parse(ExpressionParsingMode.Statement);

		ConsumeTerminator();

		return new ReturnStatement(
			returnToken.Location,
			expression
		);
	}

	private BlockStatement ParseBlockStatement()
	{
		// Do not consume {
		Token openBraceToken = _stream.Peek();

		Statement[] statementBlock = ParseStatementBlock();

		return new BlockStatement(
			openBraceToken.Location,
			statementBlock
		);
	}

	private IfStatement ParseIfStatement()
    {
        // Consume if
        Token ifToken = _stream.Read();

        Expression condition = _expressionParser.Parse(ExpressionParsingMode.Condition);

        Statement[] statementBlock = ParseStatementBlock();

        BlockStatement elseBlock = null;

        if (_stream.TryConsume(TokenType.Else))
        {
	        if (_stream.Peek().TokenType == TokenType.If)
	        {
		        elseBlock = ParseIfStatement();
	        }
	        else
	        {
		        elseBlock = ParseBlockStatement();
	        }
        }

        return new IfStatement(
            ifToken.Location,
            statementBlock,
            condition,
            elseBlock
        );
    }

    private WhileStatement ParseWhileStatement()
    {
        // Consume while
        Token whileToken = _stream.Read();
        
        Expression condition = _expressionParser.Parse(ExpressionParsingMode.Condition);
        
        Statement[] statementBlock = ParseStatementBlock();

        return new WhileStatement(
            whileToken.Location,
            statementBlock,
            condition
        );
    }

    private ControlStatement ParseControlStatement(
	    ReturnValue returnValue)
    {
        Token controlToken = _stream.Read();

        ConsumeTerminator();

        return new ControlStatement(
            controlToken.Location,
            returnValue
        );
    }

    private ForStatement ParseForStatement()
    {
        // Consume for
        Token forToken = _stream.Read();

        string variableName = _stream.ConsumeIdentifer();
        
        // The identifier exists inside the loop scope
        _allocator.OpenScope();
        
        VariantClass variableClass = ParseTypeAnnotation();
        
        int variableIndex = _allocator.DefineVariable(variableName);

        _stream.Consume(TokenType.In);

        Expression expression = _expressionParser.Parse(ExpressionParsingMode.Condition);

        Statement[] statementBlock = ParseStatementBlock(openScope: false);

        return new ForStatement(
            forToken.Location,
            statementBlock,
            new VariableInfo(
	            variableName,
	            variableClass,
	            variableIndex
	        ),
            expression
        );
    }

    private SwitchStatement ParseSwitchStatement()
    {
        // consume switch
        Token switchToken = _stream.Read();

        Expression expression = _expressionParser.Parse(ExpressionParsingMode.Condition);

        ParseSwitchBlocks(
	        out FrozenDictionary<Variant, BlockStatement> blocks,
	        out BlockStatement defaultBlock
	    );

        return new SwitchStatement(
            switchToken.Location,
            expression,
            blocks,
            defaultBlock
        );
    }
    
     private List<Variant> ParseSwitchCaseValues()
    {
        if (_stream.TryConsume(TokenType.Default))
        {
            _stream.Consume(TokenType.Colon);
            return null;
        }

        if (_stream.TryConsume(TokenType.CloseBrace))
        {
            throw new ParserException(_stream,
                "Switch case must have at least one value.");
        }

        List<Variant> valueList = [];

        while (!_stream.EndOfStream)
        {
	        Token startToken = _stream.Peek();

	        Expression expression = _expressionParser.Parse(ExpressionParsingMode.Argument);

            if (!expression.IsConstantExpression())
            {
                throw new ParserException(startToken,
                    "Switch case expression was not evaluatable in a constant context.");
            }

            Variant value = expression.Evaluate(null);
            
            valueList.Add(value);
            
            // Always end in colon
            _stream.Consume(TokenType.Colon);

            if (_stream.Peek().TokenType == TokenType.OpenBrace)
            {
                break;
            }
        }
        
        return valueList;
    }

    private void ParseSwitchBlocks(
	    out FrozenDictionary<Variant, BlockStatement> statementMap,
	    out BlockStatement defaultBlock)
    {
	    defaultBlock = null;
	    
        _stream.Consume(TokenType.OpenBrace);
        
        if (_stream.TryConsume(TokenType.CloseBrace))
        {
	        statementMap = FrozenDictionary<Variant, BlockStatement>.Empty;
	        
            return;
        }

        var blocks = new Dictionary<Variant, BlockStatement>();

        while (!_stream.EndOfStream)
        {
            List<Variant> valueList = ParseSwitchCaseValues();

            BlockStatement blockStatement = ParseBlockStatement();

            if (valueList == null)
            {
                if (defaultBlock != null)
                {
                    throw new ParserException(blockStatement.Location, "Switch statment contained multiple default blocks.");
                }

                defaultBlock = blockStatement;
            }
            else
            {
                foreach (Variant value in valueList)
                {
                    if (!blocks.TryAdd(value, blockStatement))
                    {
                        throw new ParserException(_stream, $"Switch case had duplicate value {value}.");
                    }
                }
            }

            if (_stream.Peek().TokenType == TokenType.CloseBrace)
            {
                break;
            }
        }

        _stream.Consume(TokenType.CloseBrace);

        statementMap = blocks.ToFrozenDictionary();
    }
    
	private VariantClass ParseTypeAnnotation()
	{
		if (!_stream.TryConsume(TokenType.Colon))
		{
			return null;
		}

		Token classToken = _stream.Consume(TokenType.Identifier);
		string className = classToken.Value.AsString();

		return className is VariantClass.Any
			? null
			: _assembly.UserGetClass(classToken.Location, className);
	}

	private Statement[] ParseStatementBlock(bool openScope = true)
	{
		_stream.Consume(TokenType.OpenBrace);

		if (_stream.TryConsume(TokenType.CloseBrace))
		{
			return [];
		}

		if (openScope)
		{
			_allocator.OpenScope();
		}

		var statements = new List<Statement>();

		while (!_stream.EndOfStream)
		{
			statements.Add(ParseStatement());

			if (_stream.Peek().TokenType == TokenType.CloseBrace)
			{
				break;
			}
		}

		_stream.Consume(TokenType.CloseBrace);
		
		_allocator.CloseScope();

		return statements.ToArray();
	}

	private void ConsumeTerminator()
	{
		_stream.Consume(TokenType.Semicolon);
	}
}