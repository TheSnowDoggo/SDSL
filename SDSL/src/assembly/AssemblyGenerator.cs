using SDSL.Expressions;

namespace SDSL;

public class AssemblyGenerator
{
	private readonly struct StaticFieldQueueItem
	{
		public readonly UserStaticProperty Property;
		public readonly Expression Expression;
		
		public StaticFieldQueueItem(
			UserStaticProperty property,
			Expression expression)
		{
			Property = property;
			Expression = expression;
		}
	}
	
	private readonly Queue<StaticFieldQueueItem> _staticInitializeQueue = [];
	
	private readonly ExpressionParser _expressionParser;
	private readonly FunctionParser _functionParser;
	
	private readonly VariantAssembly _assembly;

	public AssemblyGenerator(VariantAssembly assembly)
	{
		_assembly = assembly;
		
		_expressionParser = new ExpressionParser(_assembly);
		_functionParser = new FunctionParser(_assembly);
	}

	public void GenerateMembers()
	{
		foreach (UserClass variantClass in _assembly.UserClasses)
		{
			GenerateConstructor(variantClass);
			
			GenerateFunctions(variantClass);
			
			GenerateProperties(variantClass);
		}

		InitializeStaticProperties();
		
		_expressionParser.ClearContext();
	}

	private void GenerateFunctions(UserClass userClass)
	{
		foreach (UserFunction function in userClass.LocalUserFunctions)
		{
			_functionParser.Parse(function);
		}
	}

	private void GenerateConstructor(UserClass userClass)
	{
		UserConstructor constructor = userClass.UserConstructor;

		if (constructor == null)
		{
			return;
		}
		
		UserFunction function = constructor.UserFunction;
		
		if (function == null)
		{
			return;
		}

		_functionParser.SetFunction(function);
		
		_functionParser.DefineParameters();

		ArraySegment<Token> baseCallTokens = constructor.BaseCallTokens;

		if (baseCallTokens.Count != 0)
		{
			_expressionParser.SetClassContext(userClass, _functionParser);
			_expressionParser.SetStreamContext(new TokenStream(baseCallTokens));
			
			constructor.BaseCallArgumentList = _expressionParser.ParseFullArgumentList();

			constructor.BaseCallTokens = ArraySegment<Token>.Empty;
		}
		
		_functionParser.ParseStatements();

		_functionParser.ClearContext();
	}
	
	private void GenerateProperties(UserClass userClass)
	{
		_expressionParser.SetClassContext(userClass);
		
		foreach (UserProperty property in userClass.LocalUserProperties)
		{
			Expression expression = null;

			if (property.Tokens.Count > 0)
			{
				_expressionParser.SetStreamContext(new TokenStream(property.Tokens));
				
				expression = _expressionParser.Parse(ExpressionParsingMode.Statement);
			}
			
			if (property.IsStatic)
			{
				_staticInitializeQueue.Enqueue(new StaticFieldQueueItem((UserStaticProperty)property, expression));
			}
			else
			{
				((UserInstanceProperty)property).DefaultExpression = expression;
			}
			
			property.ClearTokenBody();
		}
	}

	private void InitializeStaticProperties()
	{
		while (_staticInitializeQueue.TryDequeue(out StaticFieldQueueItem item))
		{
			UserStaticProperty property = item.Property;
			Expression expression = item.Expression;

			Variant defaultValue;
			
			try
			{
				if (expression != null)
				{
					defaultValue = expression.Evaluate(null);
				}
				else
				{
					defaultValue = VariantClass.GetDefaultValue(property.ValueClass);
				}
			}
			catch (Exception ex)
			{
				throw new RuntimeException(property.Location, 
					$"Failed to initialize static field {property.Name}.\n  --> {ex.Message}", ex);
			}

			if (property.ValueClass == IncompleteClass.Implicit)
			{
				property.SetValueClass(defaultValue.Class);
			}

			property.Value = defaultValue;
		}
	}
}