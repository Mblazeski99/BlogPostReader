using System;

namespace BlogReader.DataModels
{
    public class HiddenAuthor : BaseEntity
    {
        public string SourceId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NormalizedName { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
    }
}
