using System.ComponentModel.DataAnnotations;

namespace Kafka.Client.Configuration;

public class KafkaAuthenticationOptions
{
    public const string SectionName = nameof(KafkaAuthenticationOptions);
    
    [Required(AllowEmptyStrings = false)]
    public string Password { get; set; }
    
    [Required(AllowEmptyStrings = false)]
    public string UserName { get; set; }
}