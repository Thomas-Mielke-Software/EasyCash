// BelegnummernTests.cs -- laufende Belegnummern (Port aus buchendlg.cpp)

using System;
using System.Collections.Generic;
using Xunit;

namespace ECTEngine.Tests
{
    [Collection("EinstellungenCache")]   // statischer Einstellungs-Cache
    public class BelegnummernTests
    {
        private static void Einstellungen_(bool e, bool a, bool b, bool k)
        {
            Einstellungen.LadeAusBridge(new Dictionary<string, string>
            {
                ["[Allgemein]ErzeugeLaufendeBuchungsnummernFuerEinnahmen"] = e ? "1" : "0",
                ["[Allgemein]ErzeugeLaufendeBuchungsnummernFuerAusgaben"]  = a ? "1" : "0",
                ["[Allgemein]ErzeugeLaufendeBuchungsnummernFuerBank"]      = b ? "1" : "0",
                ["[Allgemein]ErzeugeLaufendeBuchungsnummernFuerKasse"]     = k ? "1" : "0",
            });
        }

        private static BuchungsDocument Doc() => new BuchungsDocument
        {
            Jahr = 2025,
            LaufendeBelegnrEinnahmen = 7,
            LaufendeBelegnrAusgaben = 42,
            LaufendeBelegnrBank = 3,
            LaufendeBelegnrKasse = 1234,
        };

        private static Buchung B(Buchungsart art, string beleg) =>
            new Buchung { Art = art, Belegnummer = beleg, Datum = new DateTime(2025, 1, 1) };

        [Fact]
        public void Vorschlag_FormatWieV3_NurMitEinstellung()
        {
            Einstellungen_(true, true, false, false);
            var doc = Doc();
            Assert.Equal("E0007", doc.BelegnummerVorschlag(Buchungsart.Einnahme));
            Assert.Equal("A0042", doc.BelegnummerVorschlag(Buchungsart.Ausgabe));

            Einstellungen_(false, false, false, false);
            Assert.Equal("", doc.BelegnummerVorschlag(Buchungsart.Einnahme));
            Assert.Equal("", doc.BelegnummerVorschlag(Buchungsart.Ausgabe));
        }

        [Fact]
        public void Vorschlag_FuenfstelligBleibtVollstaendig()
        {
            Einstellungen_(true, true, false, false);
            var doc = Doc();
            doc.LaufendeBelegnrAusgaben = 12345;
            Assert.Equal("A12345", doc.BelegnummerVorschlag(Buchungsart.Ausgabe));
        }

        [Fact]
        public void Kurzwahl_BundK_NurEinzelnesZeichenUndMitEinstellung()
        {
            Einstellungen_(false, false, true, true);
            var doc = Doc();
            Assert.Equal("B0003", doc.BelegnummerKurzwahl("b"));
            Assert.Equal("K1234", doc.BelegnummerKurzwahl("K"));
            Assert.Null(doc.BelegnummerKurzwahl("Bx"));
            Assert.Null(doc.BelegnummerKurzwahl("X"));
            Assert.Null(doc.BelegnummerKurzwahl(""));

            Einstellungen_(false, false, false, true);
            Assert.Null(doc.BelegnummerKurzwahl("B"));
        }

        [Fact]
        public void Vermerken_ZaehltNurBeiUnveraenderterNummer()
        {
            Einstellungen_(true, true, true, true);
            var doc = Doc();

            Assert.True(doc.VermerkeVergebeneBelegnummern(new[] { B(Buchungsart.Ausgabe, "A0042") }));
            Assert.Equal(43, doc.LaufendeBelegnrAusgaben);
            Assert.Equal(7, doc.LaufendeBelegnrEinnahmen);

            // überschrieben --> kein Weiterzählen
            Assert.False(doc.VermerkeVergebeneBelegnummern(new[] { B(Buchungsart.Ausgabe, "RE-2025-17") }));
            Assert.Equal(43, doc.LaufendeBelegnrAusgaben);
        }

        [Fact]
        public void Vermerken_EnurBeiEinnahmen_AnurBeiAusgaben()
        {
            Einstellungen_(true, true, false, false);
            var doc = Doc();
            doc.VermerkeVergebeneBelegnummern(new[] { B(Buchungsart.Ausgabe, "E0007") });
            Assert.Equal(7, doc.LaufendeBelegnrEinnahmen);
            doc.VermerkeVergebeneBelegnummern(new[] { B(Buchungsart.Einnahme, "A0042") });
            Assert.Equal(42, doc.LaufendeBelegnrAusgaben);
        }

        [Fact]
        public void Vermerken_BankUndKasseInBeidenRichtungen()
        {
            Einstellungen_(false, false, true, true);
            var doc = Doc();
            doc.VermerkeVergebeneBelegnummern(new[] { B(Buchungsart.Einnahme, "B0003") });
            doc.VermerkeVergebeneBelegnummern(new[] { B(Buchungsart.Ausgabe, "k1234") });
            Assert.Equal(4, doc.LaufendeBelegnrBank);
            Assert.Equal(1235, doc.LaufendeBelegnrKasse);
        }

        [Fact]
        public void Vermerken_OhneEinstellungKeinWeiterzaehlen()
        {
            Einstellungen_(false, false, false, false);
            var doc = Doc();
            Assert.False(doc.VermerkeVergebeneBelegnummern(new[]
            {
                B(Buchungsart.Ausgabe, "A0042"), B(Buchungsart.Einnahme, "B0003"),
            }));
            Assert.Equal(42, doc.LaufendeBelegnrAusgaben);
            Assert.Equal(3, doc.LaufendeBelegnrBank);
        }

        [Fact]
        public void Vermerken_GruppeZaehltJedenZaehlerNurEinmal()
        {
            Einstellungen_(true, true, false, false);
            var doc = Doc();
            // Basis + Zusatz-Zeilen mit Beleg-Template "$beleg/n"
            doc.VermerkeVergebeneBelegnummern(new[]
            {
                B(Buchungsart.Ausgabe, "A0042"),
                B(Buchungsart.Ausgabe, "A0042/1"),
                B(Buchungsart.Ausgabe, "A0042/2"),
            });
            Assert.Equal(43, doc.LaufendeBelegnrAusgaben);
        }

        [Theory]
        [InlineData("A0042", true)]
        [InlineData("A0042/1", true)]
        [InlineData("Rg. A0042", true)]
        [InlineData("a0042", true)]
        [InlineData("A00421", false)]
        [InlineData("XA0042", false)]
        [InlineData("A0041", false)]
        [InlineData("", false)]
        public void EnthaeltBelegnummer_Wortgrenzen(string beleg, bool erwartet)
        {
            Assert.Equal(erwartet, BuchungsDocument.EnthaeltBelegnummer(beleg, "A0042"));
        }
    }
}
