using Microsoft.Extensions.Configuration;
using Saphira.Core.Settings;
using System.Reflection;

namespace Saphira.Core.Tests;

public class CommandSettingsTests
{
    private readonly CommandSettings _settings = new();

    [Test]
    public void ACommandWithoutItsOwnCooldownGetsTheDefault()
    {
        _settings.DefaultCooldown = TimeSpan.FromSeconds(20);

        Assert.Multiple(() =>
        {
            Assert.That(_settings.CooldownOf("leaderboard"), Is.EqualTo(TimeSpan.FromSeconds(20)));
            Assert.That(_settings.CooldownOf("tracks"), Is.EqualTo(TimeSpan.FromSeconds(30)));
        });
    }

    [Test]
    public void AnUnknownCommandGetsTheDefaults()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_settings.CooldownOf("ping"), Is.EqualTo(_settings.DefaultCooldown));
            Assert.That(_settings.For("ping").EntriesPerPage, Is.EqualTo(new CommandOptions().EntriesPerPage));
        });
    }

    [Test]
    public void CommandNamesIgnoreCase()
    {
        Assert.That(_settings.For("Leaderboard").EntriesPerPage, Is.EqualTo(40));
    }
}

public class SettingKeyTests
{
    private static IEnumerable<PropertyInfo> SettingProperties(Type type)
    {
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite))
        {
            yield return property;

            var settingsType = property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(Dictionary<,>)
                ? property.PropertyType.GetGenericArguments()[1]
                : property.PropertyType;

            if (settingsType.Namespace == typeof(CommandSettings).Namespace)
            {
                foreach (var nested in SettingProperties(settingsType))
                {
                    yield return nested;
                }
            }
        }
    }

    [Test]
    public void EverySettingHasALowercaseSnakeCaseKey()
    {
        Assert.Multiple(() =>
        {
            foreach (var property in SettingProperties(typeof(Configuration)))
            {
                var key = property.GetCustomAttribute<ConfigurationKeyNameAttribute>()?.Name;
                Assert.That(key, Does.Match("^[a-z]+(_[a-z]+)*$"), $"{property.DeclaringType!.Name}.{property.Name}");
            }
        });
    }
}
