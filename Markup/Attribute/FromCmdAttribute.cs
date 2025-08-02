namespace Markup.Attribute;

[AttributeUsage(AttributeTargets.Parameter)]
public class FromCmdAttribute(string optionName,string? description = null) : System.Attribute
{
    public string OptionName
    {
        get;
    } = optionName;

    public string Description
    {
        get;
    } = description ?? optionName;
}