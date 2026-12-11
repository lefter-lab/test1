using System.Text.Json.Serialization;

namespace FoodyExamPrep2026.DTO;

internal class ApiResponseDTO
{
    [JsonPropertyName("msg")]
    public string? Msg { get; set; }

    [JsonPropertyName("foodId")]
    public string? FoodId { get; set; }
}