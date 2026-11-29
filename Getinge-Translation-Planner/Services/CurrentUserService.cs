using System.Security.Claims;
using Getinge_Translation_Planner.Model;
using Microsoft.AspNetCore.Components.Authorization;

namespace Getinge_Translation_Planner.Services;


public class CurrentUserService(UserService users, AuthenticationStateProvider auth)  
{
    private User? _cachedUser;
    public async Task<bool> IsLoggedInAsync()
    {
        var state = await auth.GetAuthenticationStateAsync();
        return state.User.Identity?.IsAuthenticated == true;
    }

    public async Task<User?> GetCurrentUserAsync()
    {
        if (_cachedUser is not null) return _cachedUser;

        var state = await auth.GetAuthenticationStateAsync();
        var idClaim = state.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idClaim, out var userId)) return null;

        _cachedUser = await users.GetUserByIdAsync(userId);
        return _cachedUser;
    }
}