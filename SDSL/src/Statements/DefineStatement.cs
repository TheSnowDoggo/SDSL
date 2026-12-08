using System.Text;
using SDSL.Expressions;

namespace SDSL.Statements;

public class DefineStatement
    : Statement
{
    private readonly VariableInfo _variableInfo;
    private readonly Expression _expression;

    public DefineStatement(
        SourceLocation location,
        VariableInfo variableInfo,
        Expression expression)
    : base(location)
    {
        _variableInfo = variableInfo;
        _expression = expression;
    }
    
    public override ReturnValue Invoke(Variable[] variables)
    {
        Variant defaultValue;

        try
        {
            defaultValue = _expression.Evaluate(variables);
        }
        catch (Exception ex)
        {
            throw new RuntimeException(Location, 
                $"Failed to initialize local variable '{_variableInfo.Name}'.\n  --> {ex.Message}", ex);
        }

        VariantClass variableClass = _variableInfo.Class;

        if (variableClass == IncompleteClass.Implicit)
        {
            variableClass = defaultValue.Class;
        }
        else if (!defaultValue.IsAssignableTo(variableClass))
        {
            throw new RuntimeException(Location,
                $"Value of type {defaultValue.Class} is not assignable to variable '{_variableInfo.Name}' of type {variableClass}.");
        }
        
        variables[_variableInfo.Index] = new Variable(variableClass, defaultValue);
        
        return ReturnValue.None;
    }
    
    public override string ToString()
    {
        var sb = new StringBuilder();
        
        sb.Append("var ");

        sb.Append(_variableInfo.Name);

        if (_variableInfo.Class != null)
        {
            sb.Append(": ");
            sb.Append(_variableInfo.Class);
        }

        if (_expression != null)
        {
            sb.Append(" = ");
            sb.Append(_expression);
        }

        sb.Append(';');
        
        return sb.ToString();
    }
}