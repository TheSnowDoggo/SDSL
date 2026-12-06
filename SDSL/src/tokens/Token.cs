using System.Text;

namespace SDSL;

public class Token
    : ISourceLocated
{
    private readonly SourceLocation _location;
    private readonly Variant _value;
    
    private TokenType _tokenType;
    
    public Token(
        SourceLocation location,
        TokenType tokenType,
        Variant value)
    {
        _location = location;
        _tokenType = tokenType;
        _value = value;
    }

    public SourceLocation Location => _location;
    public Variant Value => _value;

    public TokenType TokenType
    {
        get => _tokenType;
        set => _tokenType = value;
    }

    public override string ToString()
    {
        var sb = new StringBuilder();

        sb.Append(_tokenType);
        
        if (_value.VariantType != VariantType.Nil)
        {
            sb.Append('(');
            sb.Append(_value.ToStringVolatile());
            sb.Append(')');
        }
        
        return sb.ToString();
    }
}