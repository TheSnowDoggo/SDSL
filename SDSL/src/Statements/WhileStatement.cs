using System.Text;
using SDSL.Expressions;

namespace SDSL.Statements;

public class WhileStatement
    : BlockStatement
{
    private readonly Expression _condition;
    
    public WhileStatement(
        SourceLocation location,
        Statement[] statementBlock,
        Expression condition)
    : base(location, statementBlock)
    {
        _condition = condition;
    }

    public override ReturnValue Invoke(Variable[] variables)
    {
        while (true)
        {
            bool result;

            try
            {
                result = _condition.Evaluate(variables).ToBool(true);
            }
            catch (Exception ex)
            {
                throw new RuntimeException(Location, 
                    $"Failed to evaluate while condition.\n  --> {ex.Message}", ex);
            }

            if (!result)
            {
                break;
            }
            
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
        sb.Append("while ");
        sb.Append(_condition);
        sb.AppendLine(" {");

        AppendStatements(sb, level + 1);
        
        sb.Append(' ', level * LevelSize);
        sb.Append('}');
    }
}