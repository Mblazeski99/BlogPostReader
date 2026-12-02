using System.ComponentModel;

namespace BlogReader.DataModels.Enums
{
    public enum ContentType
    {
        [Description("Full content")]
        FullContent = 0,

        [Description("Link to content")]
        LinkToContent = 1
    }
}
