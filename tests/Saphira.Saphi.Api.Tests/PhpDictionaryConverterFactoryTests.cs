using Saphira.Saphi.Api.Json;
using System.Text.Json;

namespace Saphira.Saphi.Api.Tests;

public class PhpDictionaryConverterFactoryTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new PhpDictionaryConverterFactory() } };

    private class Holder
    {
        public Dictionary<string, int?>? Points { get; set; }

        public Dictionary<string, Dictionary<string, int>>? Medals { get; set; }
    }

    [Test]
    public void AnObjectIsReadAsAMap()
    {
        var holder = JsonSerializer.Deserialize<Holder>("""{"Points":{"1":10,"2":null}}""", Options)!;

        Assert.That(holder.Points, Is.EqualTo(new Dictionary<string, int?> { ["1"] = 10, ["2"] = null }));
    }

    [Test]
    public void AnEmptyArrayIsReadAsAnEmptyMap()
    {
        var holder = JsonSerializer.Deserialize<Holder>("""{"Points":[]}""", Options)!;

        Assert.That(holder.Points, Is.Empty);
    }

    [Test]
    public void NestedMapsMayBeEmptyArraysToo()
    {
        var holder = JsonSerializer.Deserialize<Holder>("""{"Medals":{"1":[],"2":{"gold":1}}}""", Options)!;

        Assert.Multiple(() =>
        {
            Assert.That(holder.Medals!["1"], Is.Empty);
            Assert.That(holder.Medals["2"]["gold"], Is.EqualTo(1));
        });
    }

    [Test]
    public void ANonEmptyArrayIsRejected()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Holder>("""{"Points":[1,2]}""", Options));
    }

    [Test]
    public void AScalarIsRejected()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Holder>("""{"Points":5}""", Options));
    }

    [Test]
    public void AMapIsWrittenAsAnObject()
    {
        var json = JsonSerializer.Serialize(new Dictionary<string, int> { ["a"] = 1 }, Options);

        Assert.That(json, Is.EqualTo("""{"a":1}"""));
    }

    [TestCase(typeof(Dictionary<string, int>), true)]
    [TestCase(typeof(Dictionary<int, int>), false)]
    [TestCase(typeof(List<string>), false)]
    public void OnlyMapsWithStringKeysAreHandled(Type type, bool expected)
    {
        Assert.That(new PhpDictionaryConverterFactory().CanConvert(type), Is.EqualTo(expected));
    }
}
