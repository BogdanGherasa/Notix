using System.ComponentModel.DataAnnotations;

namespace Notix.Api.Configuration;

public sealed class LogsOptions
{
    public const string SectionName = "Logs";

    [Required]
    public string Root { get; set; } = string.Empty;
}
