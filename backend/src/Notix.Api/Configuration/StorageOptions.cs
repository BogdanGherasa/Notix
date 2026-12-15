using System.ComponentModel.DataAnnotations;

namespace Notix.Api.Configuration;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    [Required]
    public string Root { get; set; } = string.Empty;
}
