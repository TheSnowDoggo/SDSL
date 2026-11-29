namespace SDSL;

public partial class Function
{
    public static NativeClass Class { get; } = NativeClass.InheritObject("Function");

    public override VariantClass ObjectClass => Class;
    
    [PropertyExport("String")]
    public Variant name => _name;
	
    [PropertyExport("Bool")]
    public Variant is_static => _isStatic;
}