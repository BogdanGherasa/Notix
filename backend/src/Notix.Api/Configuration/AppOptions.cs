using System.ComponentModel.DataAnnotations;

namespace Notix.Api.Configuration;

public sealed class AppOptions
{
    public const string SectionName = "App";

    [Required, Url]
    public string BaseUrl { get; set; } = string.Empty;
}
