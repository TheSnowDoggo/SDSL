namespace SDSL.Statements;

public abstract class Statement
    : ISourceLocated
{
    private readonly SourceLocation _location;

    protected Statement(SourceLocation location)
    {
        _location = location;
    }
    
    public SourceLocation Location => _location;
    
    public abstract ReturnValue Invoke(Variable[] variables);
}