using Microsoft.AspNetCore.Identity;

namespace HostelManager.Services;

// Rejects weak passwords (matches email/username, repeated characters, sequential runs, or common words).
// Runs only when creating or changing a password; Google OAuth 2.0 sign-in never asks for a password.
public class StrongPasswordValidator : IPasswordValidator<IdentityUser>
{
    private static readonly string[] BlockedWords =
    {
        "password",
        "qwerty",
        "letmein",
        "welcome",
        "admin",
        "passw0rd"
    };

    public Task<IdentityResult> ValidateAsync(UserManager<IdentityUser> manager, IdentityUser user, string? password)
    {
        var errors = new List<IdentityError>();

        if (string.IsNullOrEmpty(password))
        {
            return Task.FromResult(IdentityResult.Success);
        }

        string lowerPassword = password.ToLowerInvariant();

        // 1. Do not allow the password to match or contain the email/username.
        if (!string.IsNullOrWhiteSpace(user.UserName) &&
            lowerPassword.Contains(user.UserName.Trim().ToLowerInvariant()))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordContainsUserName",
                Description = "Password cannot be the same as or contain your username."
            });
        }

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            string email = user.Email.Trim().ToLowerInvariant();
            string emailPrefix = email.Split('@')[0];

            if (lowerPassword.Contains(email) || (emailPrefix.Length >= 3 && lowerPassword.Contains(emailPrefix)))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordContainsEmail",
                    Description = "Password cannot be the same as or contain your email address."
                });
            }
        }

        // 2. Reject 3 or more repeated identical characters (e.g., 111, 0000, aaa).
        if (HasRepeatedCharacters(password, runLength: 3))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordRepeatedChars",
                Description = "Password cannot contain repeated numbers or characters (like 111 or aaa)."
            });
        }

        // 3. Reject 3 or more sequential numbers or letters (e.g., 123, 321, 1234, abc).
        if (HasSequentialRun(lowerPassword, runLength: 3))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordSequentialChars",
                Description = "Password cannot contain sequential numbers or letters (like 123, 321, or abc)."
            });
        }

        // 4. Reject very common weak words.
        foreach (string word in BlockedWords)
        {
            if (lowerPassword.Contains(word))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordCommonWord",
                    Description = "Password is too common. Avoid words like 'password', 'qwerty', or 'admin'."
                });
                break;
            }
        }

        return Task.FromResult(errors.Count == 0
            ? IdentityResult.Success
            : IdentityResult.Failed(errors.ToArray()));
    }

    private static bool HasRepeatedCharacters(string value, int runLength)
    {
        int count = 1;
        for (int i = 1; i < value.Length; i++)
        {
            if (value[i] == value[i - 1])
            {
                count++;
                if (count >= runLength)
                {
                    return true;
                }
            }
            else
            {
                count = 1;
            }
        }

        return false;
    }

    private static bool HasSequentialRun(string lowerValue, int runLength)
    {
        int ascending = 1;
        int descending = 1;

        for (int i = 1; i < lowerValue.Length; i++)
        {
            char prev = lowerValue[i - 1];
            char curr = lowerValue[i];

            if (char.IsLetterOrDigit(prev) && char.IsLetterOrDigit(curr))
            {
                if (curr - prev == 1)
                {
                    ascending++;
                    descending = 1;
                }
                else if (prev - curr == 1)
                {
                    descending++;
                    ascending = 1;
                }
                else
                {
                    ascending = 1;
                    descending = 1;
                }

                if (ascending >= runLength || descending >= runLength)
                {
                    return true;
                }
            }
            else
            {
                ascending = 1;
                descending = 1;
            }
        }

        return false;
    }
}
