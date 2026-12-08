using System.Text;
using SDSL.Expressions;

namespace SDSL.Statements;

public class IfStatement
    : BlockStatement
{
    private readonly Expression _condition;
    private readonly BlockStatement _elseBlock;
    
    public IfStatement(
        SourceLocation location,
        Statement[] statementBlock,
        Expression condition,
        BlockStatement elseBlock)
    : base(location, statementBlock)
    {
        _condition = condition;
        _elseBlock = elseBlock;
    }
    
    public override ReturnValue Invoke(Variable[] variables)
    {
        bool result;

        try
        {
            result = _condition.Evaluate(variables).ToBool(true);
        }
        catch (Exception ex)
        {
            throw new RuntimeException(Location, 
                $"Failed to evaluate if condition.\n  --> {ex.Message}", ex);
        }
        
        // Condition was true, run block
        if (result)
        {
            return base.Invoke(variables);
        }

        // Condition was false, run else block
        if (_elseBlock != null)
        {
            return _elseBlock.Invoke(variables);
        }
        
        // There is no else block, end
        return ReturnValue.None;
    }

    public override void Append(StringBuilder sb, int level)
    {
        sb.Append("if ");
        sb.Append(_condition);
        sb.AppendLine(" {");

        AppendStatements(sb, level + 1);
        
        sb.Append(' ', level * LevelSize);
        sb.Append('}');

        if (_elseBlock != null)
        {
            sb.Append(" else ");
            _elseBlock.Append(sb, level);
        }
    }
}