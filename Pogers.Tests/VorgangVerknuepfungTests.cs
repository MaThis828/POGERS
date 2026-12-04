using Pogers.Core.Matching;

namespace Pogers.Tests
{
    public class VorgangVerknuepfungTests
    {
        private static readonly DateOnly Tag = new(2026, 7, 10);

        private static DateOnly D(string datum) => DateOnly.Parse(datum);

        private static AbstimmungsPosition Pos(int vorgangId, string titel, string datum = "2026-07-10", int wahlperiode = 21,
            string? ergebnis = null, int sitzungsnr = 90, string? drucksachen = null) =>
            new(vorgangId, wahlperiode, D(datum), sitzungsnr, titel, Abstimmungsergebnis.Lies(ergebnis),
                VorgangVerknuepfung.LiesDrucksachen(drucksachen));

        private static Abstimmungsergebnis Ergebnis(int ja, int nein, int enthaltung) => new(ja, nein, enthaltung);

        [Fact]
        public void Titelaehnlichkeit_ist_1_bei_gleichem_Titel()
        {
            Assert.Equal(1.0, VorgangVerknuepfung.Titelaehnlichkeit("Sportfördergesetz", "Sportfördergesetz"));
        }

        [Fact]
        public void Titelaehnlichkeit_ist_0_ohne_gemeinsame_Woerter()
        {
            Assert.Equal(0.0, VorgangVerknuepfung.Titelaehnlichkeit("Sportfördergesetz", "Krankenversicherung"));
        }

        [Fact]
        public void Titelaehnlichkeit_erkennt_den_kurzen_Titel_im_langen_wieder()
        {
            var wert = VorgangVerknuepfung.Titelaehnlichkeit(
                "Sportfördergesetz der Bundesregierung",
                "Entwurf eines Gesetzes zur Förderung des Sports - Sportfördergesetz");

            Assert.True(wert > 0.3, $"Aehnlichkeit war nur {wert:F2}");
        }

        [Fact]
        public void Titelaehnlichkeit_ignoriert_Gross_und_Kleinschreibung()
        {
            Assert.Equal(1.0, VorgangVerknuepfung.Titelaehnlichkeit("SPORTFÖRDERGESETZ", "sportfördergesetz"));
        }

        [Fact]
        public void Nimmt_die_einzige_Abstimmung_des_Tages_auch_bei_anderem_Titel()
        {
            Assert.Equal(337050,
                VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz", new[] { Pos(337050, "Ganz anderer Titel") }));
        }

        [Fact]
        public void Beachtet_nur_Positionen_desselben_Tages_und_der_Wahlperiode()
        {
            var positionen = new[]
            {
                Pos(1, "Sportfördergesetz", datum: "2026-07-09"),
                Pos(2, "Sportfördergesetz", wahlperiode: 20)
            };

            Assert.Null(VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz", positionen));
        }

        [Fact]
        public void Sitzung_am_Tag_kommt_aus_den_Positionen_dieses_Tages()
        {
            var positionen = new[] { Pos(1, "A", sitzungsnr: 90), Pos(2, "B", datum: "2026-07-09", sitzungsnr: 89) };

            Assert.Equal(90, VorgangVerknuepfung.SitzungAm(21, Tag, positionen));
        }

        [Fact]
        public void Sitzung_am_Tag_ist_unbekannt_ohne_Positionen_oder_bei_mehreren_Sitzungen()
        {
            Assert.Null(VorgangVerknuepfung.SitzungAm(21, Tag, new[] { Pos(1, "A", datum: "2026-07-09") }));
            Assert.Null(VorgangVerknuepfung.SitzungAm(21, Tag, new[] { Pos(1, "A", sitzungsnr: 90), Pos(2, "B", sitzungsnr: 91) }));
            Assert.Null(VorgangVerknuepfung.SitzungAm(21, Tag, new[] { Pos(1, "A", wahlperiode: 20) }));
        }

        [Fact]
        public void Mehrere_Positionen_desselben_Vorgangs_sind_ein_Kandidat()
        {
            var positionen = new[]
            {
                Pos(7, "Gesetz zur Reform des Nachrichtendienstrechts"),
                Pos(7, "Gesetz zur Reform des Nachrichtendienstrechts")
            };

            Assert.Equal(7, VorgangVerknuepfung.FindeVorgangId(21, Tag, "Zweiter Änderungsantrag der Grünen", positionen));
        }

        [Fact]
        public void Waehlt_bei_mehreren_den_aehnlichsten_Titel()
        {
            var positionen = new[]
            {
                Pos(1, "Entwurf eines Gesetzes zur Stabilisierung der Krankenversicherung"),
                Pos(2, "Entwurf eines Gesetzes zur Förderung des Sports - Sportfördergesetz"),
                Pos(3, "Antrag zur Änderung der Geschäftsordnung")
            };

            Assert.Equal(2, VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz der Bundesregierung", positionen));
        }

        [Fact]
        public void Verzichtet_wenn_kein_Titel_passt()
        {
            var positionen = new[]
            {
                Pos(1, "Entwurf eines Gesetzes zur Stabilisierung der Krankenversicherung"),
                Pos(2, "Antrag zur Änderung der Geschäftsordnung")
            };

            Assert.Null(VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz der Bundesregierung", positionen));
        }

        [Fact]
        public void Verzichtet_bei_gleichwertigen_Kandidaten()
        {
            var positionen = new[]
            {
                Pos(1, "Entschließungsantrag zum Gesetz zur Stabilisierung der Krankenversicherung"),
                Pos(2, "Entschließungsantrag zum Gesetz zur Stabilisierung der Krankenversicherung")
            };

            Assert.Null(VorgangVerknuepfung.FindeVorgangId(
                21, Tag, "Entschließungsantrag zum Gesetz zur Stabilisierung der Krankenversicherung", positionen));
        }

        [Fact]
        public void Liefert_null_ohne_Kandidaten()
        {
            Assert.Null(VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz", Array.Empty<AbstimmungsPosition>()));
        }

        [Theory]
        [InlineData("434:128:0", 434, 128, 0)]
        [InlineData("Artikel 11, 12, 13 Absatz 4, 434:128:0", 434, 128, 0)]
        [InlineData("539:56:1 (Annahme der Beschlussempfehlung auf Ablehnung)", 539, 56, 1)]
        public void Ergebnis_wird_aus_der_Bemerkung_der_DIP_gelesen(string bemerkung, int ja, int nein, int enthaltung)
        {
            Assert.Equal(Ergebnis(ja, nein, enthaltung), Abstimmungsergebnis.Lies(bemerkung));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Andrea Lindholz 425:132:53:3")]
        public void Ohne_Ergebnis_aus_drei_Zahlen_gibt_es_keins(string? bemerkung)
        {
            Assert.Null(Abstimmungsergebnis.Lies(bemerkung));
        }

        [Fact]
        public void Das_naechstliegende_Ergebnis_entscheidet_auch_ohne_passenden_Titel()
        {
            var titel = "Entschließungsantrag zum Gesetz zur Stabilisierung der Beitragssätze in der gesetzlichen Krankenversicherung";
            var positionen = new[]
            {
                Pos(337050, titel, ergebnis: "58:462:80"),
                Pos(337063, titel, ergebnis: "135:456:0"),
                Pos(337052, titel, ergebnis: "57:456:75"),
                Pos(334469, "Gesetz zur Stabilisierung der Beitragssätze", ergebnis: "318:284:4")
            };

            Assert.Equal(337052, VorgangVerknuepfung.FindeVorgangId(
                21, Tag, "10.07.2026: Dritter Entschließungsantrag der Linken zur GKV-Finanzreform", positionen, Ergebnis(57, 455, 75)));
        }

        [Fact]
        public void Der_Titel_schlaegt_ein_knapp_naeheres_Ergebnis()
        {
            var positionen = new[]
            {
                Pos(336979, "Gesetz zur Änderung des Erneuerbare-Energien-Gesetzes und weiterer Vorschriften", datum: "2026-11-13", ergebnis: "131:450:0"),
                Pos(341458, "Gerechtigkeit beim Unterhaltsvorschuss herstellen - Hälftige Anrechnung des Kindergeldes umsetzen", datum: "2026-11-13", ergebnis: "129:447:0")
            };

            Assert.Equal(336979, VorgangVerknuepfung.FindeVorgangId(
                21, D("2026-11-13"), "Reform des Erneuerbare-Energien-Gesetzes", positionen, Ergebnis(131, 447, 0)));
        }

        [Fact]
        public void Bei_gleichem_Titel_entscheidet_das_naechste_Ergebnis()
        {
            var titel = "Entschließungsantrag zum Gesetz zur Stabilisierung der Krankenversicherung";
            var positionen = new[] { Pos(1, titel, ergebnis: "58:462:80"), Pos(2, titel, ergebnis: "60:458:78") };

            Assert.Equal(2, VorgangVerknuepfung.FindeVorgangId(21, Tag, "Entschließungsantrag der Linken", positionen, Ergebnis(60, 457, 78)));
        }

        [Fact]
        public void Ein_weit_abweichendes_Ergebnis_schliesst_auch_den_einzigen_Kandidaten_aus()
        {
            var positionen = new[] { Pos(1, "Sportfördergesetz", ergebnis: "519:43:0") };

            Assert.Null(VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz", positionen, Ergebnis(43, 519, 0)));
        }

        [Fact]
        public void Bei_gleichem_Ergebnis_entscheidet_der_Titel()
        {
            var positionen = new[]
            {
                Pos(332609, "Gesetz zum Schließen einer Gerechtigkeitslücke in der Immobilienbesteuerung", datum: "2026-10-16", ergebnis: "131:446:0"),
                Pos(336482, "Gesetz zum Schließen einer Gerechtigkeitslücke bei der Besteuerung von Immobilienveräußerungen", datum: "2026-10-16", ergebnis: "131:446:0"),
                Pos(334536, "Gesetz zum Schließen einer Gerechtigkeitslücke bei der Besteuerung von Kryptowerten", datum: "2026-10-16", ergebnis: "132:445:0")
            };

            Assert.Equal(336482, VorgangVerknuepfung.FindeVorgangId(
                21, D("2026-10-16"), "Gesetzentwurf zur Besteuerung von Immobilienverkäufen", positionen, Ergebnis(130, 445, 0)));
        }

        [Fact]
        public void Nach_dem_Ergebnis_reicht_ein_knapper_Titelvorsprung()
        {
            var positionen = new[]
            {
                Pos(336553, "Gerechtigkeitslücke im Steuersystem schließen - Verschonungsbedarfsprüfung ab 26 Millionen Euro in der Erbschaft- und Schenkungsteuer abschaffen", ergebnis: "445:132:1"),
                Pos(336558, "Organisierte Steuerhinterziehung wie Cum-Cum, Cum-Ex und Umsatzsteuerkarusselle auf Bundesebene stärker bekämpfen", ergebnis: "445:132:1"),
                Pos(332026, "Gerechtigkeitslücke im Steuersystem schließen - 300-Wohneinheiten-Regelung in der Erbschaftsteuer abschaffen", ergebnis: "445:132:1"),
                Pos(336552, "Gerechtigkeitslücke im Steuersystem schließen - Share Deals reformieren", ergebnis: "443:132:3")
            };

            Assert.Equal(336558, VorgangVerknuepfung.FindeVorgangId(
                21, Tag, "Ablehnung eines Antrags zur Bekämpfung von Cum-Cum und Cum-Ex", positionen, Ergebnis(444, 132, 0)));
        }

        [Fact]
        public void Titelaehnlichkeit_erkennt_Woerter_mit_gleichem_Stamm()
        {
            Assert.Equal(1.0, VorgangVerknuepfung.Titelaehnlichkeit("Immobilienverkäufen", "Besteuerung von Immobilienveräußerungen"));
        }

        [Theory]
        [InlineData("21/90", 90)]
        [InlineData("20/90", null)]
        [InlineData("1067", null)]
        [InlineData(null, null)]
        public void Sitzungsnummer_nur_aus_Plenarprotokollen_der_Wahlperiode(string? dokumentnummer, int? erwartet)
        {
            Assert.Equal(erwartet, VorgangVerknuepfung.LiesSitzungsnummer(dokumentnummer, 21));
        }
        [Fact]
        public void Liest_Drucksachen_aus_den_Links_der_Erklaerung()
        {
            var html = "<a href=\"https://dserver.bundestag.de/btd/21/078/2107869.pdf\">Entwurf</a> und " +
                       "<a href=\"https://dserver.bundestag.de/btd/21/086/2108626.pdf\">Empfehlung</a>, " +
                       "<a href=\"https://dserver.bundestag.de/btp/21/21046.pdf\">Protokoll</a>";

            Assert.Equal(new[] { "21/7869", "21/8626" }, VorgangVerknuepfung.LiesDrucksachen(html).Order());
        }

        [Theory]
        [InlineData("21/3873, 21/8475", new[] { "21/3873", "21/8475" })]
        [InlineData("21/04745", new[] { "21/4745" })]
        [InlineData(null, new string[0])]
        public void Liest_Drucksachen_aus_der_Dokumentnummer_der_DIP(string? dokumentnummer, string[] erwartet)
        {
            Assert.Equal(erwartet, VorgangVerknuepfung.LiesDrucksachen(dokumentnummer).Order());
        }

        [Fact]
        public void Die_Drucksache_entscheidet_bei_gleichem_Ergebnis_und_fremdem_Titel()
        {
            var positionen = new[]
            {
                Pos(332609, "Gesetz zum Schließen einer Gerechtigkeitslücke in der Immobilienbesteuerung", ergebnis: "131:446:0", drucksachen: "21/4745"),
                Pos(336482, "Gesetz zum Schließen einer Gerechtigkeitslücke bei der Besteuerung von Immobilienveräußerungen", ergebnis: "131:446:0", drucksachen: "21/6637")
            };

            Assert.Equal(336482, VorgangVerknuepfung.FindeVorgangId(21, Tag,
                "Zweiter Gesetzentwurf: Steuerfreiheit beim Verkauf vermieteter Immobilien nach zehn Jahren abschaffen",
                positionen, Ergebnis(131, 446, 0), VorgangVerknuepfung.LiesDrucksachen("21/6637")));
        }

        [Fact]
        public void Passen_mehrere_Vorgaenge_zur_Drucksache_entscheidet_der_Rest_unter_ihnen()
        {
            var positionen = new[]
            {
                Pos(1, "Sportfördergesetz", drucksachen: "21/100"),
                Pos(2, "Krankenversicherung", drucksachen: "21/100"),
                Pos(3, "Sportfördergesetz und mehr", drucksachen: "21/200")
            };

            Assert.Equal(1, VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz", positionen,
                drucksachen: VorgangVerknuepfung.LiesDrucksachen("21/100")));
        }

        [Fact]
        public void Nach_Mitternacht_findet_die_Drucksache_den_Vorgang_vom_Vortag()
        {
            var positionen = new[] { Pos(338357, "Drittes Gesetz zur Änderung des Brennstoffemissionshandelsgesetzes", datum: "2026-10-15", sitzungsnr: 104, drucksachen: "21/7869, 21/8626") };

            Assert.Equal(338357, VorgangVerknuepfung.FindeVorgangId(21, D("2026-10-16"), "Änderung des Brennstoffemissionshandelsgesetzes",
                positionen, drucksachen: VorgangVerknuepfung.LiesDrucksachen("21/8626")));
            Assert.Equal(104, VorgangVerknuepfung.SitzungAm(21, D("2026-10-16"), positionen, vorgangId: 338357));
        }

        [Fact]
        public void Ohne_Drucksache_zaehlt_der_Vortag_nicht()
        {
            var positionen = new[] { Pos(1, "Sportfördergesetz", datum: "2026-07-09", sitzungsnr: 89, drucksachen: "21/100") };

            Assert.Null(VorgangVerknuepfung.FindeVorgangId(21, Tag, "Sportfördergesetz", positionen));
            Assert.Null(VorgangVerknuepfung.SitzungAm(21, Tag, positionen));
            Assert.Null(VorgangVerknuepfung.SitzungAm(21, Tag, positionen, vorgangId: 2));
        }
    }
}
