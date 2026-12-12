using Catalog.Application.Options;

namespace Catalog.UnitTests.Options;

public class SecurityOptionsValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("clave-corta")]
    public void Missing_or_short_signing_key_fails_without_showing_it(string key)
    {
        var result = new JwtOptionsValidator().Validate(null, new JwtOptions { SigningKey = key });

        Assert.True(result.Failed);
        Assert.Contains("Jwt:SigningKey", result.FailureMessage, StringComparison.Ordinal);
        if (key.Length > 0)
        {
            Assert.DoesNotContain(key, result.FailureMessage, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Signing_key_of_32_bytes_is_accepted()
    {
        var result = new JwtOptionsValidator().Validate(null, new JwtOptions { SigningKey = new string('k', 32) });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("", "clave-de-prueba", "Admin:UserName")]
    [InlineData("admin", "", "Admin:Password")]
    [InlineData("admin", "corta", "Admin:Password")]
    public void Invalid_admin_credentials_name_the_parameter(string userName, string password, string parameter)
    {
        var result = new AdminOptionsValidator().Validate(null, new AdminOptions { UserName = userName, Password = password });

        Assert.True(result.Failed);
        Assert.Contains(parameter, result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("http://localhost:5173")]
    [InlineData("https://spa.ejemplo.test")]
    public void Valid_spa_origin_is_accepted(string origin)
    {
        Assert.True(new SpaCorsOptionsValidator().Validate(null, new SpaCorsOptions { SpaOrigin = origin }).Succeeded);
    }

    [Theory]
    [InlineData("*")]
    [InlineData("localhost:5173")]
    [InlineData("http://localhost:5173/")]
    [InlineData("http://localhost:5173/app")]
    [InlineData("http://*.ejemplo.test")]
    [InlineData("ftp://ejemplo.test")]
    public void Invalid_spa_origin_fails(string origin)
    {
        var result = new SpaCorsOptionsValidator().Validate(null, new SpaCorsOptions { SpaOrigin = origin });

        Assert.True(result.Failed);
        Assert.Contains("Cors:SpaOrigin", result.FailureMessage, StringComparison.Ordinal);
    }
}
