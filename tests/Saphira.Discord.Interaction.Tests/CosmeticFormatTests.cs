using Saphira.Discord.Interaction.Formatting;
using Saphira.Saphi.Core.Entity.Cosmetic;
using Saphira.Saphi.Core.Entity.Reference;

namespace Saphira.Discord.Interaction.Tests;

public class CosmeticFormatTests
{
    private static readonly Dictionary<int, Unlockable> Unlockables = new()
    {
        [21] = new Unlockable { Id = 21, Name = "Champion Paintjob", Description = "Reach *Champion* on every track" },
        [22] = new Unlockable { Id = 22, Name = "Saphi Blue", Description = null }
    };

    [Test]
    public void TheUnlockShowsTheConditionTheNameOrASecret()
    {
        Assert.Multiple(() =>
        {
            Assert.That(CosmeticFormat.Unlock(new Skin(), Unlockables), Is.EqualTo("🔓 Free to use"));
            Assert.That(CosmeticFormat.Unlock(new Skin { UnlockableId = 21 }, Unlockables), Is.EqualTo(@"🔒 Reach \*Champion\* on every track"));
            Assert.That(CosmeticFormat.Unlock(new Skin { UnlockableId = 22 }, Unlockables), Is.EqualTo("🔒 Saphi Blue"));
            Assert.That(CosmeticFormat.Unlock(new Skin { UnlockableId = 99 }, Unlockables), Is.EqualTo("🔒 Secret unlock"));
        });
    }

    [Test]
    public void TheDescriptionHasTheAuthorDetailUnlockAndId()
    {
        var description = CosmeticFormat.Describe(new Paintjob { Id = 17, Author = "Gar_ma", UnlockableId = 22 }, "Paintjob", "Fits the **Kart**", Unlockables);

        Assert.That(description, Is.EqualTo(@"by **Gar\_ma**" + "\nFits the **Kart**\n🔒 Saphi Blue\n-# Paintjob #17"));
    }

    [Test]
    public void AMissingAuthorAndDetailAreLeftOut()
    {
        var description = CosmeticFormat.Describe(new Wheels { Id = 2 }, "Wheels", null, Unlockables);

        Assert.That(description.Split('\n'), Is.EqualTo(new[] { "*unknown author*", "🔓 Free to use", "-# Wheels #2" }));
    }

    [Test]
    public void TheEffectNamesEveryLayerThatHasOne()
    {
        var effect = new WheelEffect
        {
            Surface = new WheelEffectLayer { Type = "color_cycle" },
            Marks = new WheelEffectLayer { Type = WheelEffectLayer.NoEffect },
            Impact = new WheelEffectLayer { Type = "sparks" }
        };

        Assert.Multiple(() =>
        {
            Assert.That(CosmeticFormat.Effect(effect), Is.EqualTo("✨ Color cycle · Sparks"));
            Assert.That(CosmeticFormat.Effect(new WheelEffect { Marks = new WheelEffectLayer() }), Is.Null);
            Assert.That(CosmeticFormat.Effect(null), Is.Null);
        });
    }

    [Test]
    public void TheEffectLinesNameTheLayerAndItsEffect()
    {
        var effect = new WheelEffect
        {
            Surface = new WheelEffectLayer { Type = "roll" },
            Marks = new WheelEffectLayer { Type = WheelEffectLayer.NoEffect },
            Impact = new WheelEffectLayer { Type = "color_cycle" }
        };

        Assert.Multiple(() =>
        {
            Assert.That(CosmeticFormat.EffectLines(effect), Is.EqualTo(new[] { "**Surface**: Roll", "**Impact**: Color cycle" }));
            Assert.That(CosmeticFormat.EffectLines(null), Is.Empty);
        });
    }
}
