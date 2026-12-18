using Marketplace.Api.Security;
using Xunit;

namespace Marketplace.Tests;

/// <summary>Хеширование паролей: пароль не хранится открыто и проверяется корректно.</summary>
public class PasswordHasherTests
{
    // Хеши из Database/02_seed.sql
    private const string AdminHash = "PBKDF2$100000$81mhWHX4VeZxAWXg+0a7RQ==$2eu3XHYiHgoh3U4bbA/7ViIGlxdaNWCJiBNNl5nw8b8=";
    private const string UserHash = "PBKDF2$100000$WDH/h6EEMABWEkZ0d2ftmQ==$oWMXqHBAz++UzM0/1ofdiwUlA/GeEdcNxfQnshee76o=";

    [Fact]
    public void Hash_ThenVerify_WithSamePassword_ReturnsTrue()
    {
        var hash = PasswordHasher.Hash("secret123");
        Assert.True(PasswordHasher.Verify("secret123", hash));
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
    {
        var hash = PasswordHasher.Hash("secret123");
        Assert.False(PasswordHasher.Verify("secret124", hash));
    }

    [Fact]
    public void Hash_DoesNotContainPlainPassword()
    {
        var hash = PasswordHasher.Hash("secret123");
        Assert.DoesNotContain("secret123", hash);
    }

    [Fact]
    public void Hash_SamePasswordTwice_GivesDifferentHashes_BecauseOfSalt()
    {
        Assert.NotEqual(PasswordHasher.Hash("secret123"), PasswordHasher.Hash("secret123"));
    }

    [Fact]
    public void Hash_HasExpectedFormat()
    {
        var parts = PasswordHasher.Hash("secret123").Split('$');
        Assert.Equal(4, parts.Length);
        Assert.Equal("PBKDF2", parts[0]);
        Assert.Equal("100000", parts[1]);
    }

    [Theory]
    [InlineData("admin123", AdminHash)]
    [InlineData("user123", UserHash)]
    public void SeedHashes_MatchDemoPasswords(string password, string storedHash)
    {
        Assert.True(PasswordHasher.Verify(password, storedHash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("MD5$1$abc$def")]
    [InlineData("PBKDF2$100000$###$###")]
    public void Verify_WithMalformedStoredValue_ReturnsFalse(string stored)
    {
        Assert.False(PasswordHasher.Verify("admin123", stored));
    }
}
