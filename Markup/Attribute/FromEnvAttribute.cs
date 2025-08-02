namespace Markup.Attribute;

[AttributeUsage(AttributeTargets.Parameter)]
public class FromEnvAttribute(string varName, string? description = null) : System.Attribute
{
    public string VarName
    {
        get;
    } = varName;

    public string Description
    {
        get;
    } = description ?? varName;
}