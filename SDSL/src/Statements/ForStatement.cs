using System.Text;
using SDSL.Expressions;

namespace SDSL.Statements;

public class ForStatement
    : BlockStatement
{
    private readonly VariableInfo _variableInfo;
    private readonly Expression _expression;
    
    public ForStatement(
        SourceLocation location,
        Statement[] statementBlock,
        VariableInfo variableInfo,
        Expression expression)
    : base(location, statementBlock)
    {
        _variableInfo = variableInfo;
        _expression = expression;
    }
    
    public override ReturnValue Invoke(Variable[] variables)
    {
        Variant collection;

        try
        {
            collection = _expression.Evaluate(variables);
        }
        catch (Exception ex)
        {
            throw new RuntimeException(Location, 
                $"Failed to evaluate collection.\n  --> {ex.Message}", ex);
        }

        VariantClass variableClass = _variableInfo.Class;

        variables[_variableInfo.Index] = new Variable(variableClass, default);
        
        ref Variable variable = ref variables[_variableInfo.Index];

        foreach (Variant value in GetEnumerable(collection))
        {
            if (!value.IsAssignableTo(variableClass))
            {
                throw new RuntimeException(Location,
                    $"Loop value of type {value.Class} is not assignable to type {variableClass}.");
            }
            
            variable.Value = value;
            
            for (int i = 0; i < StatementBlock.Length; i++)
            {
                ReturnValue returnValue = StatementBlock[i].Invoke(variables);

                switch (returnValue.ReturnValueType)
                {
                case ReturnValueType.Return:
                    return returnValue;
                case ReturnValueType.Break:
                    return ReturnValue.None;
                case ReturnValueType.Continue:
                    i = StatementBlock.Length; // skip to end
                    break;
                }
            }
        }
        
        return ReturnValue.None;
    }

    public override void Append(StringBuilder sb, int level)
    {
        sb.Append("for ");
        sb.Append(_variableInfo.Name);

        if (_variableInfo.Class != null)
        {
            sb.Append(": ");
            sb.Append(_variableInfo.Class);
        }

        sb.Append(" in ");
        sb.Append(_expression);
        sb.AppendLine(" {");

        AppendStatements(sb, level + 1);
        
        sb.Append(' ', level * LevelSize);
        sb.Append('}');
    }

    private IEnumerable<Variant> GetEnumerable(Variant value)
    {
        switch (value.VariantType)
        {
        case VariantType.String:
            return GetStringEnumerable(value.AsString());
        case VariantType.Object:
            if (value.AsVariantObject() is IEnumerable<Variant> enumerable)
            {
                return enumerable;
            }
            break;
        }
        
        throw new RuntimeException(Location,
            $"Class {value.Class} is not enumerable.");
    }

    private static IEnumerable<Variant> GetStringEnumerable(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            yield return s[i].ToString();
        }
    }
}