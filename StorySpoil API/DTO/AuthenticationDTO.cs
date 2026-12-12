
using System.Text.Json.Serialization;

namespace StorySpoil_API.DTO
{
    internal class AuthenticationDTO
    {
        [JsonPropertyName("accessToken")]
        public string? AccessToken { get; set; }
    }
}
