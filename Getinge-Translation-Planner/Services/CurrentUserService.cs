using Getinge_Translation_Planner.Model;

namespace Getinge_Translation_Planner.Services;


public class CurrentUserService(UserService users)
{
    public User? CurrentUser { get; private set; }

    public bool IsLoggedIn()
    {
    return CurrentUser != null;
    }

    public async Task LoginAsync(string name)
    {
        var found = await users.GetUserByNameAsync(name);
        if (found == null) throw new KeyNotFoundException($"user '{name}' does not exist");

        CurrentUser = found;
    }

    public void Logout()
    {
        CurrentUser = null;
    }
}