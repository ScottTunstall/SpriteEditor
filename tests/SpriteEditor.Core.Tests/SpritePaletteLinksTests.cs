using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

public sealed class SpritePaletteLinksTests
{
    private const string Hero = @"C:\Sprites\hero.png";
    private const string Enemy = @"C:\Sprites\enemy.png";
    private static readonly SpritePalette Warm = new(@"C:\Palettes\warm.gpl");
    private static readonly SpritePalette Cool = new(@"C:\Palettes\cool.pal");

    [Fact]
    public void Should_FindPalette_When_SpritePathDiffersOnlyByCase()
    {
        // arrange
        SpritePaletteLinks links = Create();

        // act
        bool changed = links.Set(Hero, Warm);

        // assert
        Assert.True(changed);
        Assert.Equal(Warm, links.Find(Hero.ToUpperInvariant()));
        Assert.Null(links.Find(Enemy));
    }

    [Fact]
    public void Should_KeepOnlyLatestPalette_When_AnotherIsApplied()
    {
        // arrange
        SpritePaletteLinks links = Create((Hero, Warm));

        // act
        links.Set(Hero, Cool);

        // assert
        Assert.Equal(Cool, links.Find(Hero));
        Assert.Single(links.Links);
    }

    [Fact]
    public void Should_ReportNoChange_When_SamePaletteIsAppliedAgain()
    {
        // arrange
        SpritePaletteLinks links = Create((Hero, Warm));

        // act
        bool changed = links.Set(Hero, Warm);

        // assert
        Assert.False(changed);
    }

    [Fact]
    public void Should_ReportChange_When_OnlyTheLoadChoiceDiffers()
    {
        // arrange
        SpritePaletteLinks links = Create((Hero, Warm));

        // act
        bool changed = links.Set(Hero, Warm with { Choice = PaletteLoadChoice.Never });

        // assert
        Assert.True(changed);
        Assert.Equal(PaletteLoadChoice.Never, links.Find(Hero)?.Choice);
    }

    [Fact]
    public void Should_ForgetPalette_When_SetToNull()
    {
        // arrange
        SpritePaletteLinks links = Create((Hero, Warm));

        // act
        bool changed = links.Set(Hero, null);

        // assert
        Assert.True(changed);
        Assert.Null(links.Find(Hero));
    }

    [Fact]
    public void Should_ForgetOtherSprites_When_KeepingOnlyListedOnes()
    {
        // arrange
        SpritePaletteLinks links = Create((Hero, Warm), (Enemy, Cool));

        // act
        bool changed = links.KeepOnly([Hero.ToUpperInvariant()]);

        // assert
        Assert.True(changed);
        Assert.Equal(Warm, links.Find(Hero));
        Assert.Null(links.Find(Enemy));
    }

    private static SpritePaletteLinks Create(params (string Sprite, SpritePalette Palette)[] links) =>
        new(links.Select(link => KeyValuePair.Create(link.Sprite, link.Palette)));
}
