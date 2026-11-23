using Getinge_Translation_Planner.Model;

namespace Getinge_Translation_Planner.Services;


public class CurrentUserService(UserService users)  
{
    public User? CurrentUser { get; private set; } //Current user can be null

    public bool IsLoggedIn() //statement which checks if the current user exists
    {
    return CurrentUser != null;
    }

    public async Task<bool> TryLoginAsync(string name)
    {
        var found = await users.GetUserByNameAsync(name);
        if (found is null) return false;

        CurrentUser = found;
        return true;
    }

    public void Logout()
    {
        CurrentUser = null;
    }
}