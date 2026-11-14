using Getinge_Translation_Planner.Model;

namespace Getinge_Translation_Planner.Services;


public class CurrentUserService(UserService users)  
{
    public User? CurrentUser { get; private set; } //Current user can be null

    public bool IsLoggedIn() //statement which checks if the current user exists
    {
    return CurrentUser != null;
    }

    public async Task LoginAsync(string name) //Login function. Set current user 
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