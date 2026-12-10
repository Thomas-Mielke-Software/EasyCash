// KontoSpaltenHeuristikTests.cs -- Breite der Konto-Spalte im Journal nach Datum

using System.Linq;
using Xunit;

namespace ECTEngine.Tests
{
    public class KontoSpaltenHeuristikTests
    {
        // Platz 500, Konto braucht 150 (< 40 % = 200), Mindestbreite 60.
        private const double Platz = 500, Bedarf = 150, Min = 60;

        [Fact]
        public void Nie_IstImmerNull()
        {
            Assert.Equal(0.0, KontoSpaltenHeuristik.Breite(false, Platz, Bedarf, Min, new double[0]));
        }

        [Fact]
        public void Immer_VolleBreiteGedeckeltAufAnteil()
        {
            Assert.Equal(150.0, KontoSpaltenHeuristik.Breite(true, Platz, Bedarf, Min, new[] { 490.0 }));
            // Bedarf 300 > 40 % von 500
            Assert.Equal(200.0, KontoSpaltenHeuristik.Breite(true, Platz, 300, Min, new double[0]));
            // sehr wenig Platz: wenigstens die Mindestbreite
            Assert.Equal(Min, KontoSpaltenHeuristik.Breite(true, 50, Bedarf, Min, new double[0]));
        }

        [Fact]
        public void OhneKontonamen_KeineSpalte_AuchBeiImmer()
        {
            Assert.Equal(0.0, KontoSpaltenHeuristik.Breite(true, Platz, 0, Min, new double[0]));
            Assert.Equal(0.0, KontoSpaltenHeuristik.Breite(null, Platz, 0, Min, new double[0]));
        }

        [Fact]
        public void Auto_KurzeBeschreibungen_VolleBreite()
        {
            var breiten = Enumerable.Repeat(200.0, 100);
            Assert.Equal(150.0, KontoSpaltenHeuristik.Breite(null, Platz, Bedarf, Min, breiten));
        }

        [Fact]
        public void Auto_WenigeLangeBeschreibungen_InnerhalbToleranz()
        {
            // 5 von 100 wuerden umbrechen (= 5 %), das ist noch erlaubt.
            var breiten = Enumerable.Repeat(200.0, 95).Concat(Enumerable.Repeat(480.0, 5));
            Assert.Equal(150.0, KontoSpaltenHeuristik.Breite(null, Platz, Bedarf, Min, breiten));
        }

        [Fact]
        public void Auto_ZuVieleUmbrueche_SpalteWirdSchmaler()
        {
            // 10 von 100 haben 400: volle Breite 150 liesse nur 350 -->
            // Spalte schrumpft auf 500 - 400 = 100 (>= Mindestbreite).
            var breiten = Enumerable.Repeat(200.0, 90).Concat(Enumerable.Repeat(400.0, 10));
            Assert.Equal(100.0, KontoSpaltenHeuristik.Breite(null, Platz, Bedarf, Min, breiten));
        }

        [Fact]
        public void Auto_ZuVieleUmbrueche_UnterMindestbreite_KeineSpalte()
        {
            var breiten = Enumerable.Repeat(200.0, 80).Concat(Enumerable.Repeat(470.0, 20));
            Assert.Equal(0.0, KontoSpaltenHeuristik.Breite(null, Platz, Bedarf, Min, breiten));
        }

        [Fact]
        public void Auto_UeberlangeBeschreibungenZaehlenMit()
        {
            // 30 % sind laenger als der ganze Platz. Sie zaehlen mit (sonst
            // waere die Regel nicht monoton, siehe Klassenkommentar): die
            // Spalte kommt erst, wenn auch sie daneben passen.
            var breiten = Enumerable.Repeat(200.0, 70).Concat(Enumerable.Repeat(900.0, 30)).ToList();
            Assert.Equal(0.0, KontoSpaltenHeuristik.Breite(null, Platz, Bedarf, Min, breiten));
            Assert.Equal(150.0, KontoSpaltenHeuristik.Breite(null, 1100, Bedarf, Min, breiten));
        }

        [Fact]
        public void Auto_MonotonMitGenauEinemUmschaltpunkt()
        {
            // Gemischte Laengen, darunter viele, die bei mittleren Breiten
            // gerade so (nicht) passen -- genau der Fall, der in der ersten
            // Fassung beim Ziehen am Fensterrand flackerte.
            var breiten = Enumerable.Range(0, 200)
                .Select(i => 100.0 + (i * 37 % 900)).ToList();
            double schwelle = KontoSpaltenHeuristik.Umschaltpunkt(Bedarf, Min, breiten);

            double vorher = 0.0;
            int wechsel = 0;
            for (double p = 0; p <= 3000; p += 0.5)
            {
                double b = KontoSpaltenHeuristik.Breite(null, p, Bedarf, Min, breiten);
                Assert.True(b >= vorher, $"Breite sinkt bei Platz {p}: {vorher} --> {b}");
                if ((b > 0) != (vorher > 0)) wechsel++;
                Assert.Equal(p >= schwelle, b > 0);
                vorher = b;
            }
            Assert.Equal(1, wechsel);
        }

        [Fact]
        public void Umschaltpunkt_OhneKontonamenNie()
        {
            Assert.True(double.IsPositiveInfinity(
                KontoSpaltenHeuristik.Umschaltpunkt(0, Min, new[] { 100.0 })));
        }

        [Fact]
        public void Auto_ZuWenigPlatzFuerMindestbreite_KeineSpalte()
        {
            // 40 % von 100 = 40 < Mindestbreite 60
            Assert.Equal(0.0, KontoSpaltenHeuristik.Breite(null, 100, Bedarf, Min, new[] { 10.0 }));
        }
    }
}
