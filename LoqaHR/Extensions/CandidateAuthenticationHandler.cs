using LoqaHR.Services.Recruitment;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;

namespace LoqaHRAPI.Extensions;

/// <summary>
/// "Candidate" authentication scheme of the careers portal. Accepts ONLY candidate tokens
/// (own audience + typ=candidate, see CandidateTokenService); employee tokens are refused here and
/// candidate tokens are refused by the default employee "Bearer" scheme.
/// </summary>
public class CandidateAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Candidate";

    private readonly ICandidateTokenService _tokens;

    public CandidateAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
        ICandidateTokenService tokens) : base(options, logger, encoder)
    {
        _tokens = tokens;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = ReadBearer(Request);
        if (token == null) return Task.FromResult(AuthenticateResult.NoResult());
        var id = _tokens.Validate(token);
        if (id == null) return Task.FromResult(AuthenticateResult.Fail("Invalid candidate token"));
        var principal = CandidateTokenService.ToPrincipal(id, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }

    public static string? ReadBearer(HttpRequest request)
    {
        var h = request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(h) || !h.StartsWith("Bearer ", System.StringComparison.OrdinalIgnoreCase)) return null;
        var t = h["Bearer ".Length..].Trim();
        return t.Length == 0 ? null : t;
    }
}
