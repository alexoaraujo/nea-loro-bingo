using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace NeaLotoBingo.Api.Seguranca;

/// <summary>
/// Adapta as permissões emitidas pelo Auth0 (claim "permissions") aos papéis
/// legados usados pelas políticas existentes. A precedência evita classificar
/// um administrador também como operador, auditor ou jogador.
/// </summary>
public sealed class Auth0PermissoesClaimsTransformation : IClaimsTransformation
{
    private const string ClaimPermissao = "permissions";
    private readonly string _claimPapel;

    public Auth0PermissoesClaimsTransformation(IConfiguration configuracao)
    {
        _claimPapel = configuracao["NEA_OIDC_ROLE_CLAIM_TYPE"] ?? "role";
    }

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identidade ||
            !identidade.IsAuthenticated ||
            identidade.Claims.Any(claim => claim.Type == _claimPapel))
        {
            return Task.FromResult(principal);
        }

        var permissoes = principal.FindAll(ClaimPermissao)
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.Ordinal);

        string? papel = permissoes.Contains("manage:settings")
            ? "administrador"
            : permissoes.Contains("draw:balls")
                ? "operador"
                : permissoes.Contains("read:audit")
                    ? "auditor"
                    : permissoes.Contains("mark:cards")
                        ? "jogador"
                        : null;

        if (papel is not null)
            identidade.AddClaim(new Claim(_claimPapel, papel));

        return Task.FromResult(principal);
    }
}
