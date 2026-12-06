using SDSL.Native;

namespace SDSL;

public partial class VariantClass
{
    public static NativeClass Class { get; } = NativeClass.CreateCustom("Type", ObjectClass.Class);

    public override VariantClass TypeClass => Class;
    
    [PropertyExport("String")]
    public Variant __name => Name;
}