namespace SDSL.Expressions;

public class ValueExpression
    : Expression
{
    private readonly Variant _value;
    
    public ValueExpression(
        Variant value)
    {
        _value = value;
    }

    public static readonly ValueExpression Nil = new ValueExpression(Variant.Nil);
    
    public override Variant Evaluate(Variable[] variables)
    {
        return _value;
    }

    public override bool IsConstantExpression()
    {
        // old: Prevents overloaded functions from being executed in a const context. _value.VariantType != VariantType.Object;
        // new: idk why was not just true
        return true;
    }

    public override string ToString()
    {
        return _value.ToString();
    }
}