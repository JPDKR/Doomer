using Doomer.Options;
using Doomer.Services;

namespace Doomer.Tests
{
    public class IWadServiceTests
    {
        private static readonly List<NamedIWad> Named = IWadService.Configured(new IWadsSettings
        {
            Doom2 = " D:\\DSDA\\DOOM2.WAD ",
            Tnt = "  ",
            Plutonia = "D:\\DSDA\\plutonia.wad"
        });

        [Fact]
        public void Configured_ListsTheFourGamesByTheirPathOrFileName()
        {
            Assert.Equal([
                new("DOOM", "doom.wad"),
                new("Doom II", "D:\\DSDA\\DOOM2.WAD"),
                new("TNT", "tnt.wad"),
                new("The Plutonia Experiment", "D:\\DSDA\\plutonia.wad")], Named);
            Assert.Equal("Doom II (D:\\DSDA\\DOOM2.WAD)", Named[1].ToString());
        }

        [Fact]
        public void ResolveAndDescribe_SwapANamedIWadForItsPath()
        {
            Assert.Equal("D:\\DSDA\\DOOM2.WAD", IWadService.Resolve("Doom II (D:\\DSDA\\DOOM2.WAD)", Named));
            Assert.Equal("tnt.wad", IWadService.Resolve("TNT (tnt.wad)", Named));
            Assert.Equal("wads/tnt.wad", IWadService.Resolve("wads/tnt.wad", Named));

            Assert.Equal("Doom II (D:\\DSDA\\DOOM2.WAD)", IWadService.Describe("d:/dsda/doom2.wad", Named));
            Assert.Equal("DOOM (doom.wad)", IWadService.Describe("DOOM.WAD", Named));
            Assert.Equal("D:\\DSDA\\tnt.wad", IWadService.Describe("D:\\DSDA\\tnt.wad", Named));
        }
    }
}
