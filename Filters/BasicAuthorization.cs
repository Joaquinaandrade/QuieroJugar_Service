using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using QuierojugarService.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using static QuierojugarService.Filters.BasicAuthorization;

namespace QuierojugarService.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class BasicAuthAttribute : TypeFilterAttribute
    {
        public BasicAuthAttribute(string realm = @"My Realm") : base(typeof(BasicAuthFilter))
        {
            Arguments = new object[] { realm }; 
        }
    }

    public class BasicAuthorization
    {
        public class BasicAuthFilter : IAuthorizationFilter
        {
            private readonly string _realm;

            public BasicAuthFilter(string realm)
            {
                _realm = realm;
                if (string.IsNullOrWhiteSpace(_realm))
                {
                    throw new ArgumentNullException(nameof(realm), @"Please provide a non-empty realm value.");
                }
            }

            public void OnAuthorization(AuthorizationFilterContext context)
            {
                try
                {
                    string authHeader = context.HttpContext.Request.Headers["Authorization"];
                    if (authHeader != null)
                    {
                        var authHeaderValue = AuthenticationHeaderValue.Parse(authHeader);
                        if (authHeaderValue.Scheme.Equals(AuthenticationSchemes.Basic.ToString(), StringComparison.OrdinalIgnoreCase))
                        {
                            var credentials = Encoding.UTF8
                                                .GetString(Convert.FromBase64String(authHeaderValue.Parameter ?? string.Empty))
                                                .Split(':', 2);
                            if (credentials.Length == 2)
                            {
                                if (IsAuthorized(context, credentials[0], credentials[1]))
                                {
                                    Log.Instance.EscribirEnLog("Login correcto.");

                                    return;
                                }
                            }
                        }
                    }

                    ReturnUnauthorizedResult(context);
                }
                catch (FormatException)
                {
                    Log.Instance.EscribirEnLog("Error en OnAuthorization."+ context);
                    ReturnUnauthorizedResult(context);
                }
            }

            public bool IsAuthorized(AuthorizationFilterContext context, string username, string password)
            {
                try
                {
                    //if (username == "modula" && password == "Time$ol1972")
                    if (username == "admin" && password == "test_01")
                    {
                        Log.Instance.EscribirEnLog("Login, IsAuthorized devuelve true.");
                        return true;
                    }
                    Log.Instance.EscribirEnLog("Login, IsAuthorized devuelve false.");
                    return false;
                }
                catch (Exception ex)
                {
                    Log.Instance.EscribirEnLog("Error en IsAuthorized." + ex);
                    return false;
                }
            }

            private void ReturnUnauthorizedResult(AuthorizationFilterContext context)
            {
                // Return 401 and a basic authentication challenge (causes browser to show login dialog)
                context.HttpContext.Response.Headers["WWW-Authenticate"] = $"Basic realm=\"{_realm}\"";
                context.Result = new UnauthorizedResult();
            }
        }
    }
}
