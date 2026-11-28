using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public enum AuthProvider
{
    Guest,
    Email,
    Google,
    Apple
}

public sealed class UserAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "Guest Rider";
    public AuthProvider Provider { get; set; } = AuthProvider.Guest;
    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";
    public long CreatedAt { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public int HighScore { get; set; }
    public int TotalCoins { get; set; }
    public int TotalBananas { get; set; }
    public int WingsCount { get; set; }
    public int RecordStreak { get; set; }
    public string EquippedCostume { get; set; } = StoreCatalog.DefaultCostumeId;
    public List<string> UnlockedCostumes { get; set; } = new List<string> { StoreCatalog.DefaultCostumeId };
}

public sealed class AccountManager
{
    private const string AccountsFileName = "user://accounts_db.json";
    private const string ActiveSessionFileName = "user://active_session.json";

    private readonly Dictionary<string, UserAccount> _accounts = new Dictionary<string, UserAccount>(StringComparer.OrdinalIgnoreCase);
    private readonly string _accountsPath;
    private readonly string _sessionPath;

    public UserAccount CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser != null && CurrentUser.Provider != AuthProvider.Guest;

    public AccountManager()
    {
        _accountsPath = ProjectSettings.GlobalizePath(AccountsFileName);
        _sessionPath = ProjectSettings.GlobalizePath(ActiveSessionFileName);
        LoadAccounts();
        RestoreActiveSession();
        if (CurrentUser == null)
        {
            PlayAsGuest();
        }
    }

    public void PlayAsGuest()
    {
        CurrentUser = new UserAccount
        {
            Id = "guest_player",
            DisplayName = "Guest Rider",
            Provider = AuthProvider.Guest
        };
    }

    public bool Register(string email, string password, string displayName, out string error)
    {
        error = "";
        string trimmedEmail = email?.Trim() ?? "";
        string trimmedName = displayName?.Trim() ?? "";

        if (string.IsNullOrEmpty(trimmedEmail) || !trimmedEmail.Contains('@') || !trimmedEmail.Contains('.'))
        {
            error = "Invalid email format.";
            return false;
        }

        if (string.IsNullOrEmpty(password) || password.Length < 4)
        {
            error = "Password must be at least 4 characters.";
            return false;
        }

        if (string.IsNullOrEmpty(trimmedName))
        {
            trimmedName = trimmedEmail.Split('@')[0];
        }

        if (_accounts.ContainsKey(trimmedEmail))
        {
            error = "An account with this email already exists.";
            return false;
        }

        string salt = GenerateSalt();
        string hash = ComputeHash(password, salt);

        UserAccount account = new UserAccount
        {
            Id = Guid.NewGuid().ToString("N"),
            Email = trimmedEmail,
            DisplayName = trimmedName,
            Provider = AuthProvider.Email,
            PasswordHash = hash,
            PasswordSalt = salt
        };

        _accounts[trimmedEmail] = account;
        CurrentUser = account;
        SaveAccounts();
        SaveActiveSession();
        return true;
    }

    public bool Login(string email, string password, out string error)
    {
        error = "";
        string trimmedEmail = email?.Trim() ?? "";

        if (string.IsNullOrEmpty(trimmedEmail) || string.IsNullOrEmpty(password))
        {
            error = "Email and password are required.";
            return false;
        }

        if (!_accounts.TryGetValue(trimmedEmail, out UserAccount account))
        {
            error = "Account not found.";
            return false;
        }

        if (account.Provider != AuthProvider.Email)
        {
            error = $"Please sign in using {account.Provider}.";
            return false;
        }

        string checkHash = ComputeHash(password, account.PasswordSalt);
        if (!string.Equals(checkHash, account.PasswordHash, StringComparison.Ordinal))
        {
            error = "Incorrect password.";
            return false;
        }

        CurrentUser = account;
        SaveActiveSession();
        return true;
    }

    public bool LoginWithGoogle(string googleEmail, string displayName, out string error)
    {
        error = "";
        string trimmedEmail = googleEmail?.Trim() ?? "";
        if (string.IsNullOrEmpty(trimmedEmail))
        {
            trimmedEmail = "player@gmail.com";
        }

        string name = string.IsNullOrEmpty(displayName) ? trimmedEmail.Split('@')[0] : displayName.Trim();

        if (!_accounts.TryGetValue(trimmedEmail, out UserAccount account))
        {
            account = new UserAccount
            {
                Id = "google_" + Guid.NewGuid().ToString("N")[..12],
                Email = trimmedEmail,
                DisplayName = name,
                Provider = AuthProvider.Google
            };
            _accounts[trimmedEmail] = account;
            SaveAccounts();
        }

        CurrentUser = account;
        SaveActiveSession();
        return true;
    }

    public bool LoginWithApple(string appleId, string displayName, out string error)
    {
        error = "";
        string id = string.IsNullOrEmpty(appleId) ? "apple.user@icloud.com" : appleId.Trim();
        string name = string.IsNullOrEmpty(displayName) ? "Apple Rider" : displayName.Trim();

        if (!_accounts.TryGetValue(id, out UserAccount account))
        {
            account = new UserAccount
            {
                Id = "apple_" + Guid.NewGuid().ToString("N")[..12],
                Email = id,
                DisplayName = name,
                Provider = AuthProvider.Apple
            };
            _accounts[id] = account;
            SaveAccounts();
        }

        CurrentUser = account;
        SaveActiveSession();
        return true;
    }

    public void Logout()
    {
        ClearActiveSession();
        PlayAsGuest();
    }

    public void SyncFromSession(GameSession session)
    {
        if (CurrentUser == null)
        {
            return;
        }

        CurrentUser.HighScore = session.HighScore;
        CurrentUser.TotalCoins = session.TotalCoins;
        CurrentUser.TotalBananas = session.TotalBananasCollected;
        CurrentUser.WingsCount = session.WingsCount;
        CurrentUser.RecordStreak = session.RecordStreak;
        CurrentUser.EquippedCostume = session.EquippedCostumeId;
        CurrentUser.UnlockedCostumes = new List<string>(session.UnlockedCostumes);

        if (!string.IsNullOrEmpty(CurrentUser.Email) && _accounts.ContainsKey(CurrentUser.Email))
        {
            _accounts[CurrentUser.Email] = CurrentUser;
            SaveAccounts();
        }
    }

    public void ApplyToSession(GameSession session)
    {
        if (CurrentUser == null)
        {
            return;
        }

        session.SetSavedStats(
            CurrentUser.HighScore,
            CurrentUser.TotalCoins,
            CurrentUser.WingsCount,
            CurrentUser.RecordStreak,
            CurrentUser.UnlockedCostumes,
            CurrentUser.EquippedCostume,
            CurrentUser.TotalBananas
        );
    }

    private static string GenerateSalt()
    {
        byte[] bytes = new byte[16];
        using System.Security.Cryptography.RandomNumberGenerator rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }

    private static string ComputeHash(string password, string salt)
    {
        using SHA256 sha = SHA256.Create();
        byte[] combined = Encoding.UTF8.GetBytes(password + salt + "BabyMonkeySecureSalt2026");
        byte[] hash = sha.ComputeHash(combined);
        return Convert.ToBase64String(hash);
    }

    private void LoadAccounts()
    {
        if (!File.Exists(_accountsPath))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(_accountsPath);
            List<UserAccount> list = JsonSerializer.Deserialize<List<UserAccount>>(json);
            if (list != null)
            {
                _accounts.Clear();
                foreach (UserAccount acc in list)
                {
                    if (!string.IsNullOrEmpty(acc.Email))
                    {
                        _accounts[acc.Email] = acc;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            GameLog.Warn("AccountManager", $"Failed loading accounts: {ex.Message}");
        }
    }

    private void SaveAccounts()
    {
        try
        {
            List<UserAccount> list = new List<UserAccount>(_accounts.Values);
            string json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
            string dir = Path.GetDirectoryName(_accountsPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(_accountsPath, json);
        }
        catch (Exception ex)
        {
            GameLog.Error("AccountManager", $"Failed saving accounts: {ex.Message}");
        }
    }

    private void SaveActiveSession()
    {
        if (CurrentUser == null || CurrentUser.Provider == AuthProvider.Guest)
        {
            ClearActiveSession();
            return;
        }

        try
        {
            var data = new
            {
                email = CurrentUser.Email,
                provider = CurrentUser.Provider.ToString()
            };
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_sessionPath, json);
        }
        catch
        {
        }
    }

    private void RestoreActiveSession()
    {
        if (!File.Exists(_sessionPath))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(_sessionPath);
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("email", out JsonElement emailEl) && emailEl.ValueKind == JsonValueKind.String)
            {
                string email = emailEl.GetString();
                if (!string.IsNullOrEmpty(email) && _accounts.TryGetValue(email, out UserAccount acc))
                {
                    CurrentUser = acc;
                }
            }
        }
        catch
        {
        }
    }

    private void ClearActiveSession()
    {
        if (File.Exists(_sessionPath))
        {
            try
            {
                File.Delete(_sessionPath);
            }
            catch
            {
            }
        }
    }
}
