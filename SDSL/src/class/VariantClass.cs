using System.Collections.Frozen;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using SDSL.Native;

namespace SDSL;

public abstract partial class VariantClass
	: VariantObject
{
	public const string Any = "Any";

	private readonly string _name;
	private readonly VariantType _variantType;

	protected VariantClass(
		string name,
		VariantType variantType)
	{
		_name = name;
		_variantType = variantType;
	}

	public string Name => _name;

	public VariantType VariantType => _variantType;

	public VariantClass BaseClass { get; set; }

	public FrozenSet<VariantClass> InheritanceTree { get; set; } = FrozenSet<VariantClass>.Empty;

	public HashSet<string> MemberNames { get; } = [];
	
	public FrozenDictionary<string, Function> FunctionMap { get; set; } = FrozenDictionary<string, Function>.Empty;
	public FrozenDictionary<string, Property> PropertyMap { get; set; } = FrozenDictionary<string, Property>.Empty;
	public FrozenDictionary<string, Constant> ConstantMap { get; set; } = FrozenDictionary<string, Constant>.Empty;

	public SandboxFlags RequiredFlags { get; init; } = SandboxFlags.None;
	
	public abstract VariantAssembly Assembly { get; }
	
	public abstract Function Constructor { get; }
	
	public abstract bool IsNative { get; }
	
	public abstract IReadOnlyList<Function> LocalFunctions { get; }
	public abstract IReadOnlyList<Property> LocalProperties { get; }
	public abstract IReadOnlyList<Constant> LocalConstants { get; }
	
	public static Variant GetDefaultValue(
		VariantClass variantClass)
	{
		if (variantClass == null)
			return Variant.Nil;
		
		return variantClass.VariantType switch
		{
			VariantType.Nil      => Variant.Nil,
			VariantType.Bool     => false,
			VariantType.Number   => 0,
			VariantType.DateTime => default(DateTime),
			VariantType.TimeSpan => TimeSpan.Zero,
			VariantType.String   => string.Empty,
			VariantType.Object   => Variant.Nil,
			_ => throw new InvalidOperationException($"Class had invalid Variant type {variantClass.VariantType}."),
		};
	}

	public bool IsAssignableTo(
		[AllowNull] VariantClass variantClass)
	{
		// Null represents untyped/Any
		// The base class set contains the class itself
		return variantClass == null
		       || InheritanceTree.Contains(variantClass)
		       || VariantType == VariantType.Nil && variantClass.VariantType == VariantType.Object;
	}
	
	public override string ToString()
	{
		return Name;
	}
}