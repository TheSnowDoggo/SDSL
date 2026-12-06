namespace SDSL;

[Flags]
public enum SandboxFlags
{
	None = 0,
	File = 1 << 0,
	All = (1 << 3) - 1,
}