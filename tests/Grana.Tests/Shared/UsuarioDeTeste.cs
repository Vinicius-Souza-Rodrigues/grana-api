using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Tests.Shared;

public static class UsuarioDeTeste
{
    public static readonly Guid Id = Guid.Parse("8c3f1a6d-9b2e-4d7a-b1c5-4e8a2f6d9c3b");

    public static T Logar<T>(T controller, Guid idUsuario) where T : ControllerBase
    {
        var identidade = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, idUsuario.ToString())], "Bearer");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identidade) }
        };

        return controller;
    }

    public static T Logar<T>(T controller) where T : ControllerBase => Logar(controller, Id);
}
