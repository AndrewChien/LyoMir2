using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;

namespace AdminWeb;

public sealed class AdminAuthenticatedHttpClientHandler : DelegatingHandler
{
    private readonly AuthenticationStateProvider authenticationStateProvider;
    private readonly IOptionsMonitor<CookieAuthenticationOptions> cookieOptions;
    private readonly NavigationManager navigationManager;

    public AdminAuthenticatedHttpClientHandler(
        AuthenticationStateProvider authenticationStateProvider,
        IOptionsMonitor<CookieAuthenticationOptions> cookieOptions,
        NavigationManager navigationManager)
    {
        this.authenticationStateProvider = authenticationStateProvider ?? throw new ArgumentNullException(nameof(authenticationStateProvider));
        this.cookieOptions = cookieOptions ?? throw new ArgumentNullException(nameof(cookieOptions));
        this.navigationManager = navigationManager ?? throw new ArgumentNullException(nameof(navigationManager));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (IsSameOriginRequest(request))
        {
            var state = await authenticationStateProvider.GetAuthenticationStateAsync();
            if (state.User.Identity?.IsAuthenticated == true)
            {
                AttachAuthenticationCookie(request, state.User);
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private void AttachAuthenticationCookie(HttpRequestMessage request, System.Security.Claims.ClaimsPrincipal user)
    {
        var options = cookieOptions.Get(CookieAuthenticationDefaults.AuthenticationScheme);
        if (options.TicketDataFormat is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var ticket = new AuthenticationTicket(
            user,
            new AuthenticationProperties
            {
                IssuedUtc = now,
                ExpiresUtc = now.Add(options.ExpireTimeSpan),
                AllowRefresh = true
            },
            CookieAuthenticationDefaults.AuthenticationScheme);

        var cookieName = options.Cookie.Name ?? CookieAuthenticationDefaults.CookiePrefix + CookieAuthenticationDefaults.AuthenticationScheme;
        var cookieValue = options.TicketDataFormat.Protect(ticket);
        request.Headers.Remove("Cookie");
        request.Headers.TryAddWithoutValidation("Cookie", cookieName + "=" + cookieValue);
    }

    private bool IsSameOriginRequest(HttpRequestMessage request)
    {
        if (request.RequestUri is null)
        {
            return false;
        }

        var baseUri = new Uri(navigationManager.BaseUri);
        var targetUri = request.RequestUri.IsAbsoluteUri ? request.RequestUri : new Uri(baseUri, request.RequestUri);
        return string.Equals(baseUri.Scheme, targetUri.Scheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(baseUri.Host, targetUri.Host, StringComparison.OrdinalIgnoreCase)
            && baseUri.Port == targetUri.Port;
    }
}
