using System.Net.Mail;

namespace LearningTracker.Domain;

public sealed class Learner
{
    public Learner(string name, string email)
    {
        Id = Guid.NewGuid();
        (Name, Email, NormalizedEmail) = Validate(name, email);
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public string Email { get; private set; }
    public string NormalizedEmail { get; private set; }

    public void Update(string name, string email)
    {
        (Name, Email, NormalizedEmail) = Validate(name, email);
    }

    private static (string Name, string Email, string NormalizedEmail) Validate(string name, string email)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A learner name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("An email address is required.", nameof(email));
        }

        var trimmedEmail = email.Trim();
        if (!MailAddress.TryCreate(trimmedEmail, out var address) ||
            !string.Equals(address.Address, trimmedEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A valid email address is required.", nameof(email));
        }

        return (name.Trim(), trimmedEmail, trimmedEmail.ToUpperInvariant());
    }
}
