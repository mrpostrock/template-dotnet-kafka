using System.ComponentModel.DataAnnotations;

namespace AwsSqs.Client.Config;

public class AwsSqsConfiguration
{
    public const string SectionName = nameof(AwsSqsConfiguration);
    
    [Required(AllowEmptyStrings = false)]
     public string? QueueUrl { get; set; }
}