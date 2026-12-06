using SDSL.Native;

namespace SDSL;

public partial class Function
{
    public static NativeClass Class { get; } = NativeClass.CreateCustom("Function", ObjectClass.Class);

    public override VariantClass TypeClass => Class;
    
    [PropertyExport("String")]
    public Variant name => _name;
	
    [PropertyExport("Bool")]
    public Variant is_static => _isStatic;
}