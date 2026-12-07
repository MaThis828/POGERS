using Pogers.Core.Matching;

namespace Pogers.Tests
{
    public class FraktionKurzformTests
    {
        [Theory]
        [InlineData("CDU/CSU", "cdu")]
        [InlineData("SPD", "spd")]
        [InlineData("AfD", "afd")]
        [InlineData("BÜNDNIS 90/DIE GRÜNEN", "gruene")]
        [InlineData("DIE LINKE", "linke")]
        [InlineData("DIE LINKE.", "linke")]
        [InlineData("fraktionslos", "fraktionslos")]
        public void Bekannte_Fraktionen_haben_eine_kurze_Form(string name, string kurzform)
        {
            Assert.Equal(kurzform, FraktionKurzform.Von(name));
        }

        [Fact]
        public void Unbekannte_Fraktionen_werden_lesbar_fuer_die_Url()
        {
            Assert.Equal("die-linke-gruppe", FraktionKurzform.Von("Die Linke (Gruppe)"));
            Assert.Equal("suedschleswigscher-waehlerverband", FraktionKurzform.Von("Südschleswigscher Wählerverband"));
        }

        [Theory]
        [InlineData("gruene")]
        [InlineData("GRUENE")]
        [InlineData("BÜNDNIS 90/DIE GRÜNEN")]
        [InlineData("bündnis 90/die grünen")]
        public void Passt_auf_Name_und_Kurzform(string eingabe)
        {
            Assert.True(FraktionKurzform.Passt("BÜNDNIS 90/DIE GRÜNEN", eingabe));
        }

        [Fact]
        public void Passt_nicht_auf_andere_Fraktionen()
        {
            Assert.False(FraktionKurzform.Passt("SPD", "cdu"));
        }
    }
}
