using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text;

namespace SemanticKernel.ContentDiscovery.Plugins;

/// <summary>
/// Minimal MVP directory helper. It looks up an author in the MVP directory and, if found,
/// extracts profile URL and common outbound links (YouTube, blog, GitHub, Twitter/X, LinkedIn).
/// This is best-effort HTML scraping and may need adjustments if the site markup changes.
/// </summary>
public sealed class MvpDirectoryPlugin
{
    private readonly HttpClient _http;
    private readonly ILogger<MvpDirectoryPlugin> _logger;
    private readonly BraveSearchPlugin _brave;
    private const string CommunityLeadersSearchUrl = "https://mavenapi-prod.azurewebsites.net/api/CommunityLeaders/search/";

    public MvpDirectoryPlugin(HttpClient http, ILogger<MvpDirectoryPlugin> logger, BraveSearchPlugin brave)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _brave = brave ?? throw new ArgumentNullException(nameof(brave));
    }

    [KernelFunction("mvp_lookup_author")]
    [Description("Looks up an MVP profile by name and returns profile URL and known external links. Return is JSON.")]
    public async Task<string> LookupAuthorAsync([Description("Full name to search")] string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty", nameof(name));

        try
        {
            // 1) Preferred: Use Community Leaders (Maven) API to retrieve userProfileIdentifier
            string? profileUrl = null; string? candidateName = null; string? userProfileIdentifier = null; bool foundViaApi = false;
            try
            {
                var apiResult = await QueryCommunityLeadersApiAsync(name);
                if (apiResult is not null && !string.IsNullOrWhiteSpace(apiResult.UserProfileIdentifier))
                {
                    candidateName = apiResult.DisplayName ?? name;
                    userProfileIdentifier = apiResult.UserProfileIdentifier;
                    profileUrl = $"https://mvp.microsoft.com/MVP/profile/{userProfileIdentifier}";
                    foundViaApi = true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Community Leaders API lookup failed, will try HTML/search fallbacks for {Name}", name);
            }

            // Attempt multiple search URL variants since site markup can change
            var searchUrls = new[]
            {
                $"https://mvp.microsoft.com/en-US/search?target=Profile&program=MVP&query={Uri.EscapeDataString(name)}",
                $"https://mvp.microsoft.com/en-US/search?query={Uri.EscapeDataString(name)}"
            };

            // 2) If API didn't resolve, try HTML search results page to find GUID-based profile URL
            if (string.IsNullOrEmpty(profileUrl))
            {
                foreach (var searchUrl in searchUrls)
                {
                    try
                    {
                        using var req = new HttpRequestMessage(HttpMethod.Get, searchUrl);
                        req.Headers.UserAgent.ParseAdd("ContentDiscovery/1.0");
                        using var resp = await _http.SendAsync(req);
                        var html = await resp.Content.ReadAsStringAsync();

                        // Prefer strong GUID-based match (relative)
                        var match = Regex.Match(html, @"/en-US/MVP/profile/[a-f0-9\-]{36}", RegexOptions.IgnoreCase);
                        if (!match.Success)
                        {
                            // Absolute URL fallback in page content
                            match = Regex.Match(html, @"https://mvp\.microsoft\.com/en-US/MVP/profile/[a-f0-9\-]{36}", RegexOptions.IgnoreCase);
                        }
                        if (match.Success)
                        {
                            var val = match.Value;
                            profileUrl = val.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? val : $"https://mvp.microsoft.com{val}";
                            break;
                        }
                    }
                    catch { /* try next */ }
                }
            }


            // 3) If still not found, use Brave web search to find the MVP profile URL
            if (string.IsNullOrEmpty(profileUrl))
            {
                try
                {
                    var q = $"{name} site:mvp.microsoft.com profile";
                    var braveJson = await _brave.WebSearchAsync(q, 5, "us", "moderate");
                    using var doc = JsonDocument.Parse(braveJson);
                    if (doc.RootElement.TryGetProperty("Results", out var res) && res.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var r in res.EnumerateArray())
                        {
                            var url = r.TryGetProperty("Url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                            if (string.IsNullOrEmpty(url)) continue;
                            if (url.Contains("mvp.microsoft.com", StringComparison.OrdinalIgnoreCase) && url.Contains("/profile/", StringComparison.OrdinalIgnoreCase))
                            {
                                profileUrl = url;
                                break;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Brave fallback failed for MVP lookup: {Name}", name);
                }
            }

            if (string.IsNullOrEmpty(profileUrl))
            {
                return JsonSerializer.Serialize(new { IsMvp = false, Query = name, SearchUrls = searchUrls, Links = Array.Empty<object>() }, new JsonSerializerOptions { WriteIndented = true });
            }

            // Fetch profile page and extract links
            using var preq = new HttpRequestMessage(HttpMethod.Get, profileUrl);
            preq.Headers.UserAgent.ParseAdd("ContentDiscovery/1.0");
            using var presp = await _http.SendAsync(preq);
            var profileHtml = await presp.Content.ReadAsStringAsync();

            // Verify the requested name appears on the profile page to reduce false positives
            // If the profile was found via the official API by identifier, trust it and skip strict name verification.
            if (!foundViaApi && !NameAppearsOnProfile(profileHtml, name) && (string.IsNullOrWhiteSpace(candidateName) || !NameAppearsOnProfile(profileHtml, candidateName)))
            {
                _logger.LogInformation("Name '{Name}' did not appear on profile page at {Url}", name, profileUrl);
                return JsonSerializer.Serialize(new { IsMvp = false, Query = name, CandidateProfileUrl = profileUrl, Links = Array.Empty<object>(), Reason = "Profile name mismatch" }, new JsonSerializerOptions { WriteIndented = true });
            }

            var links = ExtractLinks(profileHtml);
            var payload = new
            {
                IsMvp = true,
                Name = name,
                ProfileUrl = profileUrl,
                UserProfileIdentifier = userProfileIdentifier,
                CandidateName = candidateName,
                Links = links,
                Source = string.IsNullOrWhiteSpace(candidateName) ? "MVP Directory" : "Maven Community Leaders API"
            };
            return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MVP lookup failed for {Name}", name);
            return JsonSerializer.Serialize(new { IsMvp = (bool?)null, Name = name, Error = "Lookup failed" }, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    private sealed class CommunityLeaderResult
    {
        public string? UserProfileIdentifier { get; init; }
        public string? DisplayName { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
    }

    private async Task<CommunityLeaderResult?> QueryCommunityLeadersApiAsync(string name)
    {
        // Construct minimal payload as observed
        var payload = new
        {
            searchKey = name,
            academicInstitution = "",
            program = new[] { "MVP" },
            countryRegionList = Array.Empty<string>(),
            academicCountryRegionList = Array.Empty<string>(),
            industryFocusList = Array.Empty<string>(),
            languagesList = Array.Empty<string>(),
            milestonesList = Array.Empty<string>(),
            stateProvinceList = Array.Empty<string>(),
            technicalExpertiseList = Array.Empty<string>(),
            technologyFocusAreaGroupList = Array.Empty<string>(),
            technologyFocusAreaList = Array.Empty<string>(),
            pageIndex = 1,
            pageSize = 3
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, CommunityLeadersSearchUrl)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req.Headers.UserAgent.ParseAdd("ContentDiscovery/1.0");

        using var resp = await _http.SendAsync(req);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadAsStringAsync();

        // Extract userProfileIdentifier with resilient parsing
        var candidates = new List<CommunityLeaderResult>();
        using var doc = JsonDocument.Parse(json);
        CollectCandidates(doc.RootElement, candidates);
        if (candidates.Count == 0) return null;

        // Choose best by name match score
        var target = Normalize(name);
        CommunityLeaderResult? best = null; int bestScore = int.MinValue;
        foreach (var c in candidates)
        {
            var display = !string.IsNullOrWhiteSpace(c.DisplayName) ? c.DisplayName :
                (!string.IsNullOrWhiteSpace(c.FirstName) || !string.IsNullOrWhiteSpace(c.LastName) ? ($"{c.FirstName} {c.LastName}").Trim() : null);
            int score = 0;
            if (!string.IsNullOrWhiteSpace(display))
            {
                var cand = Normalize(display!);
                if (cand == target) score = 100;
                else
                {
                    // token overlap
                    var t1 = target.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
                    var t2 = cand.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
                    var overlap = t1.Intersect(t2).Count();
                    score = overlap * 10 - Math.Abs(t2.Count - t1.Count);
                }
            }
            if (score > bestScore)
            {
                bestScore = score; best = c;
            }
        }
        return best;
    }

    private static void CollectCandidates(JsonElement element, List<CommunityLeaderResult> acc)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            string? upi = null; string? display = null; string? first = null; string? last = null;
            foreach (var p in element.EnumerateObject())
            {
                var n = p.Name;
                if (upi is null && EqualsIgnoreCase(n, "userProfileIdentifier")) upi = p.Value.GetString();
                else if (display is null && (EqualsIgnoreCase(n, "displayName") || EqualsIgnoreCase(n, "fullName") || EqualsIgnoreCase(n, "name"))) display = p.Value.GetString();
                else if (first is null && EqualsIgnoreCase(n, "firstName")) first = p.Value.GetString();
                else if (last is null && EqualsIgnoreCase(n, "lastName")) last = p.Value.GetString();
            }
            if (!string.IsNullOrWhiteSpace(upi))
            {
                acc.Add(new CommunityLeaderResult { UserProfileIdentifier = upi, DisplayName = display, FirstName = first, LastName = last });
            }

            // Recurse into properties
            foreach (var p in element.EnumerateObject())
            {
                CollectCandidates(p.Value, acc);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in element.EnumerateArray()) CollectCandidates(e, acc);
        }
    }

    private static bool EqualsIgnoreCase(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static string Normalize(string s)
        => string.Join(' ', Regex.Split(s.Trim(), "\\s+").Select(x => x.ToLowerInvariant()));

    private static List<object> ExtractLinks(string html)
    {
        var list = new List<object>();
        foreach (Match m in Regex.Matches(html, @"href\s*=\s*""(?<url>https?://[^""]+)""", RegexOptions.IgnoreCase))
        {
            var url = m.Groups["url"].Value;
            if (string.IsNullOrWhiteSpace(url)) continue;
            var (platform, kind) = Classify(url);
            if (platform is null)
            {
                // Keep generic external sites as Website (exclude microsoft.com and mvp.microsoft.com)
                var lower = url.ToLowerInvariant();
                if (!lower.Contains("microsoft.com") && !lower.Contains("mvp.microsoft.com"))
                {
                    platform = "Website"; kind = "blog";
                }
                else
                {
                    continue;
                }
            }
            list.Add(new { Platform = platform, Url = url, Type = kind });
        }
        // de-dup by url
        return list.Cast<dynamic>().GroupBy(x => (string)x.Url, StringComparer.OrdinalIgnoreCase).Select(g => (object)g.First()).ToList();
    }

    private static (string? platform, string kind) Classify(string url)
    {
        var u = url.ToLowerInvariant();
        if (u.Contains("youtube.com") || u.Contains("youtu.be")) return ("YouTube", "video");
        if (u.Contains("medium.com") || u.Contains("dev.to") || u.Contains("wordpress.com") || u.Contains("blogspot.") || u.Contains("hashnode.com")) return ("Blog", "blog");
        if (u.Contains("github.com")) return ("GitHub", "code");
        if (u.Contains("twitter.com") || u.Contains("x.com")) return ("Twitter", "social");
        if (u.Contains("linkedin.com")) return ("LinkedIn", "social");
        // generic personal site heuristic (avoid msft/mvp domains)
        if (!u.Contains("microsoft.com") && !u.Contains("mvp.microsoft.com"))
        {
            return ("Website", "blog");
        }
        return (null, "");
    }

    private static bool NameAppearsOnProfile(string html, string name)
    {
        if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(name)) return false;

        var cleanedName = name.Trim();
        var tokens = Regex.Split(cleanedName, @"\s+")
            .Where(t => t.Length >= 2)
            .Select(t => t.ToLowerInvariant())
            .ToList();

        if (tokens.Count == 0) return false;

        var lower = html.ToLowerInvariant();

        // Enhanced name matching strategies

        // Strategy 1: Exact full name match (case insensitive)
        if (lower.Contains(cleanedName.ToLowerInvariant()))
        {
            return true;
        }

        // Strategy 2: First and last name exact match
        if (tokens.Count >= 2)
        {
            var firstName = tokens[0];
            var lastName = tokens[tokens.Count - 1];

            // Look for "FirstName LastName" or "LastName, FirstName" patterns
            var firstLastPattern = $"{firstName} {lastName}";
            var lastFirstPattern = $"{lastName}, {firstName}";
            var lastFirstPattern2 = $"{lastName} {firstName}";

            if (lower.Contains(firstLastPattern) ||
                lower.Contains(lastFirstPattern) ||
                lower.Contains(lastFirstPattern2))
            {
                return true;
            }
        }

        // Strategy 3: Fuzzy matching - require most tokens to appear
        if (tokens.Count >= 3)
        {
            // For 3+ word names, require at least 2 tokens to match
            int present = tokens.Count(t => lower.Contains(t));
            return present >= Math.Max(2, tokens.Count - 1);
        }
        else if (tokens.Count == 2)
        {
            // For 2-word names, require both tokens
            return tokens.All(t => lower.Contains(t));
        }
        else
        {
            // For single names, require exact match
            return tokens.All(t => lower.Contains(t));
        }
    }
}
