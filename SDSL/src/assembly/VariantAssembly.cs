using SDSL.Native;

namespace SDSL;

public class VariantAssembly
{
	private readonly SandboxFlags _permittedFlags;
	
	public VariantAssembly(
		SandboxFlags permittedFlags)
	{
		_permittedFlags = permittedFlags;
	}

	public SandboxFlags PermittedFlags => _permittedFlags;
	
	public List<NativeClass> NativeClasses { get; } = [];
	public List<UserClass> UserClasses { get; } = [];

	public Dictionary<string, VariantClass> Classes { get; } = [];
	
	public UserFunction EntryPoint { get; set; }

	public Variant InvokeMain(params string[] args)
	{
		if (EntryPoint == null)
		{
			throw new RuntimeException("Cannot invoke entry point as none has been defined.");
		}
		
		if (EntryPoint.Signature.MaxArgs == 0)
		{
			return EntryPoint.StaticInvoke();
		}
		
		return EntryPoint.StaticInvoke(new PackedStringArray(args));
	}

	public VariantClass NativeGetClass(string className)
	{
		if (!Classes.TryGetValue(className,
			    out VariantClass variantClass))
		{
			throw new NativeFactoryException(
				$"Class with name '{className}' not found.");
		}

		return variantClass;
	}

	public VariantClass UserGetClass(
		SourceLocation location,
		string className)
	{
		if (!Classes.TryGetValue(className,
			out VariantClass variantClass))
		{
			throw new ParserException(location, $"Class with name '{className}' not found.");
		}

		if (!IsClassAuthorized(variantClass))
		{
			throw new ParserException(location, $"Tried to access unauthorized class {variantClass}.");
		}

		return variantClass;
	}

	private bool IsClassAuthorized(VariantClass variantClass)
	{
		SandboxFlags required = variantClass.RequiredFlags;

		return (_permittedFlags & required) == required;
	}
}