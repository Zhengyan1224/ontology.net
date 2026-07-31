namespace OntologyPlatform.Services.Auth;

public class UserStore
{
    private readonly Dictionary<string, string> _users = new(StringComparer.OrdinalIgnoreCase)
    {
        { "admin", "admin123" }
    };

    public bool Validate(string username, string password)
    {
        return _users.TryGetValue(username, out var pw) && pw == password;
    }

    public bool ChangePassword(string username, string oldPassword, string newPassword)
    {
        if (!_users.TryGetValue(username, out var pw) || pw != oldPassword)
            return false;
        _users[username] = newPassword;
        return true;
    }
}
