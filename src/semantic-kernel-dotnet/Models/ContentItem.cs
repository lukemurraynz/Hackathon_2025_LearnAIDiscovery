using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Models;

public class ContentItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = string.Empty;

    [JsonPropertyName("productType")]
    public string ProductType { get; set; } = string.Empty;

    [JsonPropertyName("author")]
    public string Author { get; set; } = string.Empty;

    [JsonPropertyName("publishDate")]
    public DateTime? PublishDate { get; set; }

    [JsonPropertyName("contentLevel")]
    public int ContentLevel { get; set; } = 100;

    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;

    [JsonPropertyName("accessibilityFeatures")]
    public List<string> AccessibilityFeatures { get; set; } = new();

    [JsonPropertyName("availableLanguages")]
    public List<string> AvailableLanguages { get; set; } = new();

    [JsonPropertyName("popularityScore")]
    public double PopularityScore { get; set; }

    [JsonPropertyName("learnTaxonomy")]
    public string LearnTaxonomy { get; set; } = string.Empty;
}