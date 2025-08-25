using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuierojugarService.Models.Entities;
using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;


public class BasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IConfiguration _configuration;

    public BasicAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock,
        IConfiguration configuration)
        : base(options, logger, encoder, clock)
    {
        _configuration = configuration;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey("Authorization"))
            return AuthenticateResult.Fail("Missing Authorization Header");

        string username = null;
        string password = null;

        try
        {
            var authHeader = AuthenticationHeaderValue.Parse(Request.Headers["Authorization"]);
            var credentialBytes = Convert.FromBase64String(authHeader.Parameter);
            var credentials = Encoding.UTF8.GetString(credentialBytes).Split(':');
            username = credentials[0];
            password = credentials[1];
        }
        catch
        {
            Log.Instance.EscribirEnLog("Error al parsear Authorization Header");
            return AuthenticateResult.Fail("Invalid Authorization Header");
        }

        var connectionString = _configuration.GetConnectionString("DbConnectionString");

        using (var connection = new SqlConnection(connectionString))
        {
            await connection.OpenAsync();

            //Log.Instance.EscribirEnLog($"Conectado a base de datos: '{connection.Database}'");

            using (var command = new SqlCommand("validarUsuario", connection))
            {
                command.CommandType = System.Data.CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@Usuario", username);
                command.Parameters.AddWithValue("@Password", password);

                var result = await command.ExecuteScalarAsync();

                if (result == null)
                {
                    Log.Instance.EscribirEnLog("SP validarUsuario devolvió null");
                    return AuthenticateResult.Fail("Invalid Username or Password");
                }


                var userId = result.ToString();

                var claims = new[]
                {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Name, username)
            };

                var identity = new ClaimsIdentity(claims, Scheme.Name);
                var principal = new ClaimsPrincipal(identity);
                var ticket = new AuthenticationTicket(principal, Scheme.Name);

                return AuthenticateResult.Success(ticket);
            }
        }
    }
}
